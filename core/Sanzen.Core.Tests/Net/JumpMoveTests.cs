using System.Numerics;
using Sanzen.Core.Common;
using Sanzen.Core.Net.Protocol;
using Sanzen.Core.Rules.Characters;
using Sanzen.Core.Tests.Support;
using Xunit.Abstractions;

namespace Sanzen.Core.Tests.Net;

/// <summary>
/// SNZ-118, ARCHITETTURA §6.1: l'ospite accetta chi salta come dice la regola, dovunque e con qualunque rete normale, e respinge
/// chi vola, resta sospeso, sale troppo o salta senza toccare terra.
/// </summary>
public sealed class JumpMoveTests(ITestOutputHelper output)
{
    private const float Run = 8f;
    private const float Loft = 4.5f;
    private const float Crate = 0.88f;
    private static readonly MovementParameters Parameters = TestMovement.Walking(5f);
    private static readonly MoveLimits Limits = TestMovement.At(Run) with { WalkSpeed = 5f };

    // Verso −Z, ogni 32 m: un prato con due casse, una scala, un soppalco, il bordo e di nuovo il prato.
    private static float Place(Vector2 at)
    {
        var along = ((-at.Y % 32f) + 32f) % 32f;
        return along switch
        {
            > 4f and < 5f or > 9f and < 9.9f => Crate,
            > 14f and < 20f => (along - 14f) * Loft / 6f,
            >= 20f and < 26f => Loft,
            _ => 0f,
        };
    }

    // Ciò che vede GroundProbe: una sfera larga quasi quanto il corpo, sotto i piedi.
    private static float FloorUnder(Vector3 at, Func<Vector2, float> floorAt)
    {
        var highest = float.NegativeInfinity;
        for (var turn = 0; turn < 9; turn++)
        {
            var (sin, cos) = MathF.SinCos(turn * MathF.Tau / 8f);
            var floor = floorAt(new Vector2(at.X, at.Z) + (new Vector2(sin, cos) * (turn == 8 ? 0f : 0.28f)));
            highest = floor <= at.Y + 0.2f ? MathF.Max(highest, floor) : highest;
        }

        return highest;
    }

    private static Footing Look(BodyState from, BodyState to, Func<Vector2, float> floorAt)
    {
        var (before, floor) = (FloorUnder(new(from.X, from.Y, from.Z), floorAt), FloorUnder(new(to.X, to.Y, to.Z), floorAt));
        return new Footing(to.Y - floor <= 0.2f, false, true, before, floor);
    }

    // Partite a caso (salti, anche di fila, scivolate, accovacciate, sguardi, colpi) con messaggi persi e ritardi che cambiano: niente è respinto. Solo perdendone
    // uno su due capita, di rado, che l'ospite non capisca da dove si è saltati.
    // Con gli scatti (SNZ-113), anche in volo, lo stesso.
    [Theory]
    [InlineData(0, 0, 0, false)]
    [InlineData(40, 30, 0.02f, false)]
    [InlineData(150, 100, 0.1f, false)]
    [InlineData(300, 200, 0.2f, false)]
    [InlineData(300, 0, 0.5f, false)]
    [InlineData(0, 0, 0, true)]
    [InlineData(40, 30, 0.02f, true)]
    [InlineData(150, 100, 0.1f, true)]
    [InlineData(300, 200, 0.2f, true)]
    public void Submit_AnHonestJumper_IsNeverRejected(int delay, int jitter, float lost, bool isDashing)
    {
        var random = new Random(118);
        var (rejected, jumps, states, flights, was, worst) = (0, 0, 0, 0, false, string.Empty);
        for (var game = 0; game < 120; game++)
        {
            var player = new JumpingPlayer(Parameters, Place) { Input = new(0f, -1f) };
            var host = new MoveAuthority(player.State, Limits);
            var (next, arrived) = (0.0, 0L);
            for (var step = 0; step < 1800; step++)
            {
                if (random.Next(game % 3 == 0 ? 4 : 40) == 0)
                {
                    player.PressJump();
                }

                if (random.Next(60) == 0)
                {
                    player.PressCrouch();
                }

                if (isDashing && random.Next(20) == 0)
                {
                    player.PressDash();
                }

                player.HoldsCrouch &= random.Next(20) != 0;
                player.HoldsRun = random.Next(90) == 0 ? !player.HoldsRun : player.HoldsRun || random.Next(40) == 0;
                player.Look = random.Next(70) == 0 ? random.NextSingle() * MathF.Tau : random.Next(60) == 0 ? 0f : player.Look;
                player.Input = random.Next(90) == 0 ? new(random.Next(3) - 1, random.Next(3) - 1) : random.Next(30) == 0 ? new(0f, -1f) : player.Input;
                player.Step();
                flights += player.IsDashing && player.IsJumping && !was ? 1 : 0;
                was = player.IsDashing;
                if (player.State.Stamp < next)
                {
                    continue;
                }

                next = player.State.Stamp + 33;
                if (step > 0 && random.NextSingle() < lost)
                {
                    continue;
                }

                arrived = Math.Max(arrived, player.State.Stamp + delay + random.Next(jitter + 1));
                states++;
                var last = host.LastGood;
                var footing = Look(last, player.State, Place);
                if (host.Submit(host.Epoch, player.State, arrived, footing: footing) == MoveVerdict.Rejected)
                {
                    rejected++;
                    worst = worst.Length == 0 ? $"partita {game}, passo {step}: {player.State}, {footing}, dopo {last}" : worst;
                    player.PutBack(new(host.LastGood.X, host.LastGood.Y, host.LastGood.Z));
                }
            }

            jumps += player.Jumps;
        }

        output.WriteLine($"{jumps} salti, {flights} scatti in volo, {states} stati, {rejected} rifiuti");
        Assert.True(jumps > (isDashing ? 2000 : 3000) && (!isDashing || flights > 500), $"solo {jumps} salti e {flights} scatti in volo");
        Assert.True(rejected <= (lost < 0.5f ? 0 : states / 10000), $"{rejected} rifiuti su {states}, il primo in {worst}");
    }

    private static MoveVerdict Follow(MoveAuthority host, Func<float, float> heightAt, Func<float, byte> jumpsAt, float seconds, out float highest, int every = 33)
    {
        highest = 0f;
        for (var time = 0; time <= seconds * 1000f; time += every)
        {
            var state = new BodyState(1000 + time, 0f, heightAt(time / 1000f), 0f, 0f, IsAirborne: true, Jumps: jumpsAt(time / 1000f));
            if (host.Submit(host.Epoch, state, state.Stamp, footing: Look(host.LastGood, state, _ => 0f)) == MoveVerdict.Rejected)
            {
                return MoveVerdict.Rejected;
            }

            highest = MathF.Max(highest, state.Y);
        }

        return MoveVerdict.Accepted;
    }

    private static float Arc(float time, float scale = 1f) => MathF.Max(0f, (MathF.Sqrt(2f * 15f * 1.1f * scale) * time) - (7.5f * time * time));

    private static MoveAuthority Standing() => new(new BodyState(0, 0, 0, 0, 0), Limits);

    // Il salto onesto passa a ogni ritmo di messaggi; più alto, volando, o restando in cima, no.
    [Theory]
    [InlineData(33)]
    [InlineData(100)]
    [InlineData(400)]
    public void Submit_OnlyTheArcOfTheRule_IsAccepted(int every)
    {
        Assert.Equal(MoveVerdict.Accepted, Follow(Standing(), time => Arc(time - 0.1f), time => (byte)(time > 0.1f ? 1 : 0), 1.5f, out _, every));

        (string Name, Func<float, float> HeightAt)[] lies =
        [
            ("più alto", time => Arc(time - 0.1f, 1.6f)),
            ("sempre più su", time => time * 2f),
            ("sospeso in cima", time => time < 0.48f ? Arc(time - 0.1f) : 1.1f),
            ("planando", time => time < 0.48f ? Arc(time - 0.1f) : MathF.Max(0.3f, 1.1f - ((time - 0.48f) * 0.4f))),
        ];
        foreach (var (name, heightAt) in lies)
        {
            var verdict = Follow(Standing(), heightAt, time => (byte)(time > 0.1f ? 1 : 0), 2.5f, out var highest, every);
            Assert.True(verdict == MoveVerdict.Rejected && highest < 1.5f, $"{name}, ogni {every} ms: {verdict}, fino a {highest} m");
        }
    }

    // Senza dire che si salta non si sale.
    [Fact]
    public void Submit_TheArcWithoutAJump_IsRejected() =>
        Assert.Equal(MoveVerdict.Rejected, Follow(Standing(), time => Arc(time - 0.1f), _ => 0, 1.5f, out _));

    // Un secondo salto in aria, o uno a ogni messaggio per restare su: ci vuole il tempo di toccare terra.
    [Theory]
    [InlineData(33)]
    [InlineData(66)]
    [InlineData(200)]
    public void Submit_JumpingAgainInTheAir_IsRejected(int every)
    {
        Assert.Equal(MoveVerdict.Rejected, Follow(Standing(), time => time < 0.48f ? Arc(time - 0.1f) : Arc(0.38f) + Arc(time - 0.48f), time => (byte)(time <= 0.1f ? 0 : time < 0.48f ? 1 : 2), 1.2f, out var highest, every));
        Assert.True(highest < 1.5f, $"fino a {highest}");
        Assert.Equal(MoveVerdict.Rejected, Follow(Standing(), time => MathF.Min(0.9f, time * 3f), time => (byte)(time * 1000f / every), 2f, out _, every));
    }

    // Chi ospita e non vede quel luogo non può dire da dove si salta.
    [Fact]
    public void Submit_WithoutAPlaceToLookAt_IsRejected()
    {
        var host = Standing();
        Assert.Equal(MoveVerdict.Accepted, host.Submit(0, new BodyState(1000, 0, 0, 0, 0), 1000));
        Assert.Equal(MoveVerdict.Rejected, host.Submit(0, new BodyState(1033, 0, 0.1f, 0, 0, Jumps: 1), 1033));
    }

    // Di corsa, voltandosi in aria o colpendo, si va avanti con la velocità che si aveva; a terra no.
    [Theory]
    [InlineData(true, MoveVerdict.Accepted)]
    [InlineData(false, MoveVerdict.Rejected)]
    public void Submit_InTheAir_NeitherTheLookNorABlowSlowsDown(bool jumps, MoveVerdict expected)
    {
        var host = Standing();
        var verdict = MoveVerdict.Accepted;
        for (var time = 0; time < 700 && verdict == MoveVerdict.Accepted; time += 33)
        {
            var state = new BodyState(1000 + time, 0f, jumps ? Arc(time / 1000f) : 0f, -Run * time / 1000f, time > 100 ? MathF.PI : 0f, IsAirborne: jumps, Jumps: (byte)(jumps && time > 0 ? 1 : 0));
            verdict = host.Submit(host.Epoch, state, state.Stamp, footing: Look(host.LastGood, state, _ => 0f));
            if (time == 99)
            {
                host.Strike();
            }
        }

        Assert.Equal(expected, verdict);
    }

    // Chi muore in aria cade; chi è già morto non salta, e l'ospite non lo respinge per sempre.
    [Fact]
    public void Submit_WhoIsDead_DoesNotJump()
    {
        var host = Standing();
        Assert.Equal(MoveVerdict.Accepted, host.Submit(0, new BodyState(1000, 0, 0, 0, 0), 1000, false, new Footing(true, false, true, 0f, 0f)));
        Assert.Equal(MoveVerdict.Rejected, host.Submit(0, new BodyState(1033, 0, 0.18f, 0, 0, Jumps: 1), 1033, false, new Footing(true, false, true, 0f, 0f)));
        Assert.Equal(MoveVerdict.Accepted, host.Submit(1, new BodyState(1066, 0, 0, 0, 0, Jumps: 1), 1066, false, new Footing(true, false, true, 0f, 0f)));
    }

    // Le armi riposte: con la posizione viaggia anche se l'arma è estratta, e a chi è morto l'ospite crede lo stesso.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void IsDrawn_TravelsWithThePosition(bool canMove)
    {
        var host = Standing();
        Assert.Equal(MoveVerdict.Accepted, host.Submit(0, new BodyState(1033, 0, 0, 0, 0, IsDrawn: true), 1033, canMove));
        Assert.True(host.LastGood.IsDrawn);

        var buffer = new InterpolationBuffer();
        buffer.Add(new BodyState(100, 0, 0, 0, 0));
        buffer.Add(new BodyState(200, 0, 0, 0, 0, IsDrawn: true));
        buffer.Add(new BodyState(300, 0, 0, 0, 0, IsDrawn: true));
        Assert.Equal((false, true), (buffer.Sample(150)!.Value.IsDrawn, buffer.Sample(250)!.Value.IsDrawn));
    }

    // SNZ-190: anche lo scudo alzato viaggia con la posizione, e lo vedono le pedine.
    [Fact]
    public void IsGuarding_TravelsWithThePosition()
    {
        var host = Standing();
        Assert.Equal(MoveVerdict.Accepted, host.Submit(0, new BodyState(1033, 0, 0, 0, 0, IsGuarding: true), 1033, true));
        Assert.True(host.LastGood.IsGuarding);

        var buffer = new InterpolationBuffer();
        buffer.Add(new BodyState(100, 0, 0, 0, 0));
        buffer.Add(new BodyState(200, 0, 0, 0, 0, IsGuarding: true));
        buffer.Add(new BodyState(300, 0, 0, 0, 0, IsGuarding: true));
        Assert.Equal((false, true), (buffer.Sample(150)!.Value.IsGuarding, buffer.Sample(250)!.Value.IsGuarding));
    }

    // SNZ-243: anche la pergamena della mappa in mano viaggia con la posizione, e la vedono le pedine.
    [Fact]
    public void IsReadingMap_TravelsWithThePosition()
    {
        var host = Standing();
        Assert.Equal(MoveVerdict.Accepted, host.Submit(0, new BodyState(1033, 0, 0, 0, 0, IsReadingMap: true), 1033, true));
        Assert.True(host.LastGood.IsReadingMap);

        var buffer = new InterpolationBuffer();
        buffer.Add(new BodyState(100, 0, 0, 0, 0));
        buffer.Add(new BodyState(200, 0, 0, 0, 0, IsReadingMap: true));
        buffer.Add(new BodyState(300, 0, 0, 0, 0, IsReadingMap: true));
        Assert.Equal((false, true), (buffer.Sample(150)!.Value.IsReadingMap, buffer.Sample(250)!.Value.IsReadingMap));
    }

    [Fact]
    public void Sample_TellsWhoIsInTheAir_FromTheStateBefore()
    {
        var buffer = new InterpolationBuffer();
        buffer.Add(new BodyState(100, 0, 0, 0, 0));
        buffer.Add(new BodyState(200, 0, 1, 0, 0, IsAirborne: true, Jumps: 3));
        buffer.Add(new BodyState(300, 0, 0, 0, 0, Jumps: 3));

        Assert.Equal((false, (byte)0), (buffer.Sample(150)!.Value.IsAirborne, buffer.Sample(150)!.Value.Jumps));
        Assert.Equal((true, (byte)3), (buffer.Sample(250)!.Value.IsAirborne, buffer.Sample(250)!.Value.Jumps));
        Assert.False(buffer.Sample(900)!.Value.IsAirborne);
    }
}
