using System.Numerics;
using Sanzen.Core.Common;
using Sanzen.Core.Net.Protocol;
using Sanzen.Core.Rules.Characters;
using Sanzen.Core.Tests.Support;
using Xunit.Abstractions;

namespace Sanzen.Core.Tests.Net;

/// <summary>SNZ-113, ARCHITETTURA §6.1: l'ospite accetta chi scatta come dice la regola, respinge chi ne fa troppi o troppo lunghi, e dice una volta sola quando ne comincia uno.</summary>
public sealed class DashMoveTests(ITestOutputHelper output)
{
    private const float Run = 8f;
    private static readonly MovementParameters Parameters = TestMovement.Walking(5f);
    private static readonly MoveLimits Limits = TestMovement.At(Run) with { WalkSpeed = 5f };

    // Dash, scivolate, colpi, muri e sguardi a caso, con messaggi persi e ritardi che cambiano: niente è respinto, e di un dash
    // arrivato si dice una volta sola.
    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(40, 30, 0.02f)]
    [InlineData(150, 100, 0.1f)]
    [InlineData(300, 200, 0.2f)]
    [InlineData(300, 0, 0.5f)]
    public void Submit_AnHonestDasher_IsNeverRejected(int delay, int jitter, float lost)
    {
        var random = new Random(113);
        var (rejected, dashes, seen, worst) = (0, 0, 0, string.Empty);
        for (var game = 0; game < 40; game++)
        {
            var player = new SlidingPlayer(Parameters);
            var host = new MoveAuthority(player.State, Limits);
            var (next, arrived, was) = (0.0, 0L, false);
            for (var step = 0; step < 1800; step++)
            {
                if (random.Next(15) == 0)
                {
                    player.PressDash();
                }

                if (random.Next(40) == 0)
                {
                    player.PressCrouch();
                }

                player.HoldsCrouch &= random.Next(30) != 0;
                player.HoldsRun = random.Next(60) == 0 ? !player.HoldsRun : player.HoldsRun || random.Next(40) == 0;
                player.Input = random.Next(30) == 0 ? new Vector2(random.Next(3) - 1, random.Next(3) - 1) : player.Input;
                player.Look = random.Next(50) == 0 ? random.NextSingle() * MathF.Tau : player.Look;
                player.Fits = random.Next(80) == 0 ? !player.Fits : player.Fits || random.Next(30) == 0;
                player.Free = random.Next(80) == 0 ? random.NextSingle() : random.Next(20) == 0 ? 1f : player.Free;
                player.Step();
                dashes += player.IsDashing && !was ? 1 : 0;
                was = player.IsDashing;
                if (player.State.Stamp < next)
                {
                    continue;
                }

                next = player.State.Stamp + 33;
                if (step > 0 && random.NextSingle() < lost) // il primo stato fa da partenza
                {
                    continue;
                }

                arrived = Math.Max(arrived, player.State.Stamp + delay + random.Next(jitter + 1));
                var before = host.LastGood;
                if (host.Submit(host.Epoch, player.State, arrived) == MoveVerdict.Rejected)
                {
                    rejected++;
                    worst = worst.Length == 0 ? $"partita {game}, passo {step}: {player.State}, dopo {before}" : worst;
                    player.PutBack(host.LastGood);
                }

                seen += host.Started is { DodgeSeconds: > 0f } ? 1 : 0;
            }
        }

        output.WriteLine($"{dashes} dash, visti {seen}, {rejected} rifiuti");
        Assert.True(dashes > 600, $"solo {dashes} dash");
        // Con metà dei messaggi persi ogni tanto si perde un dash intero: quattro metri che l'ospite non ha visto fare, e torna indietro.
        Assert.True(rejected <= (lost < 0.5f ? 0 : dashes / 100), $"{rejected} rifiuti, il primo in {worst}");
        Assert.InRange(seen, (int)(dashes * 0.95f), dashes);
    }

    // Troppo lungo, senza frenare, di nuovo prima dell'attesa.
    [Theory]
    [InlineData(1.35f, 0.3f, 1)]
    [InlineData(1f, 0.3f, 0)]
    public void Submit_ADashTooLong_IsRejected(float share, float seconds, int expected)
    {
        var client = new Client();
        client.Go(1f, Run, ImpulseKind.None, false);
        client.Dash(seconds, share);
        client.Go(0.2f, 2.4f, ImpulseKind.None, false);
        Assert.Equal(expected, Math.Min(1, client.Rejected));
    }

    [Fact]
    public void Submit_ADashThatDoesNotBrake_OrDoesNotEnd_IsRejected()
    {
        var client = new Client();
        client.Go(1f, Run, ImpulseKind.None, false);
        client.Go(0.3f, 24f, ImpulseKind.Dash, false);
        Assert.True(client.Rejected > 0);

        client = new Client();
        client.Go(1f, Run, ImpulseKind.None, false);
        client.Dash(0.3f);
        Assert.Equal(0, client.Rejected);
        client.Go(0.2f, 2.4f, ImpulseKind.Dash, false);
        Assert.True(client.Rejected > 0);
    }

    [Theory]
    [InlineData(0.5f, 1)]
    [InlineData(0.9f, 1)]
    [InlineData(1.02f, 0)]
    public void Submit_AnotherDashTooSoon_IsRejected(float rest, int expected)
    {
        var client = new Client();
        client.Go(1f, Run, ImpulseKind.None, false);
        client.Dash(0.3f);
        client.Go(rest, 2.5f, ImpulseKind.None, false);
        Assert.Equal(0, client.Rejected);
        client.Dash(0.1f);
        Assert.Equal(expected, Math.Min(1, client.Rejected));
    }

    // Passando per un altro slancio l'attesa del dash non si aggira.
    [Fact]
    public void Submit_ASlideBetweenTwoDashes_DoesNotHelp()
    {
        var client = new Client();
        client.Go(1f, Run, ImpulseKind.None, false);
        client.Go(0.1f, Run, ImpulseKind.Slide, true);
        client.Dash(0.3f);
        Assert.Equal(0, client.Rejected);
        client.Go(0.1f, 2f, ImpulseKind.Slide, true);
        Assert.Equal(1, Math.Min(1, client.Rejected));
    }

    // Durante un colpo non si corre, ma si scatta; e dopo il dash l'ospite aspetta che il fiato torni.
    [Fact]
    public void Submit_DuringAStrikeItIsAccepted_AndAfterItOneWalks()
    {
        var client = new Client(Limits with { WalkSpeed = 2f });
        client.Go(1f, Run, ImpulseKind.None, false);
        client.Authority.Strike();
        client.Dash(0.3f);
        client.Go(0.3f, 2f, ImpulseKind.None, false);
        Assert.Equal(0, client.Rejected);

        client = new Client(Limits with { WalkSpeed = 2f });
        client.Go(1f, Run, ImpulseKind.None, false);
        client.Dash(0.3f);
        client.Go(0.4f, Run, ImpulseKind.None, false);
        Assert.Equal(1, Math.Min(1, client.Rejected));
    }

    // La schivata comincia al primo stato del dash e non ricomincia: né ripetendolo, né dichiarandolo fermi.
    [Fact]
    public void Started_IsOncePerDash_AndNotWhenRejected()
    {
        var client = new Client();
        client.Go(1f, Run, ImpulseKind.None, false);
        Assert.Equal(0, client.Started);
        client.Dash(0.3f);
        Assert.Equal(1, client.Started);
        client.Go(0.5f, 0f, ImpulseKind.None, false);
        client.Go(0.033f, 0f, ImpulseKind.Dash, false);
        Assert.Equal(1, client.Rejected);
        Assert.Equal(1, client.Started);
    }

    // Comunque si menta, purché l'ospite accetti, coi dash in dieci secondi non si va molto più lontano di chi mente correndo e basta.
    [Theory]
    [InlineData(33)]
    [InlineData(100)]
    public void Submit_DashingAsMuchAsTheHostAllows_GainsLittle(int every)
    {
        var ran = 0f;
        foreach (var dashes in new[] { false, true })
        {
            var client = new Client();
            client.Go(0.1f, Run, ImpulseKind.None, false);
            var from = client.Authority.LastGood.Z;
            for (var time = 0f; time < 10f; time += every / 1000f)
            {
                var isDash = dashes && time % (1.3f + (2f * every / 1000f)) < 0.3f - (every / 2000f);
                client.Farthest(every, isDash ? ImpulseKind.Dash : ImpulseKind.None, false);
            }

            var way = from - client.Authority.LastGood.Z;
            output.WriteLine($"ogni {every} ms, {(dashes ? "scattando" : "correndo")}: {way:0.0} m in 10 s");
            Assert.True(!dashes || way < ran * 1.03f, $"scattando {way} m, correndo {ran}");
            ran = way;
        }
    }

    private sealed class Client(MoveLimits? limits = null)
    {
        private readonly List<BodyState> _accepted = [];
        private long _stamp = 1000;

        public MoveAuthority Authority { get; } = new(new BodyState(0, 0, 0, 0, 0), limits ?? Limits);

        public int Rejected { get; private set; }

        public int Started { get; private set; }

        public Footing? Footing { get; set; }

        public float Yaw { get; set; }

        public bool CanMove { get; set; } = true;

        public void Go(float seconds, float speed, ImpulseKind impulse, bool isLow, int every = 33)
        {
            for (var time = 0; time < (int)(seconds * 1000f); time += every)
            {
                Step(speed * every / 1000f, impulse, isLow, every);
            }
        }

        // Come dice la regola, con la strada vera di ogni tratto, o di più.
        public void Dash(float seconds, float share = 1f)
        {
            for (var time = 0f; time + 0.033f < seconds + 0.001f; time += 0.033f)
            {
                Step(TestMovement.Dash.Distance(time, time + 0.033f) * Run * share, ImpulseKind.Dash, false, 33);
            }
        }

        public void Farthest(int every, ImpulseKind impulse, bool isLow)
        {
            // Si cerca per prova su un ospite che ha visto le stesse cose: il rifiuto ne cambia lo stato.
            var (good, bad) = (0f, 20f);
            for (var turn = 0; turn < 12; turn++)
            {
                var middle = (good + bad) / 2f;
                var other = new MoveAuthority(new BodyState(0, 0, 0, 0, 0), Limits);
                _accepted.ForEach(state => other.Submit(0, state, state.Stamp));
                var accepted = other.Submit(0, State(middle, impulse, isLow, _stamp + every), _stamp + every) == MoveVerdict.Accepted;
                (good, bad) = accepted ? (middle, bad) : (good, middle);
            }

            Step(good, impulse, isLow, every);
            Assert.Equal(0, Rejected);
        }

        private BodyState State(float way, ImpulseKind impulse, bool isLow, long stamp) => new(stamp, 0, 0, Authority.LastGood.Z - way, Yaw, isLow, impulse);

        private void Step(float way, ImpulseKind impulse, bool isLow, int every)
        {
            _stamp += every;
            var state = State(way, impulse, isLow, _stamp);
            if (Authority.Submit(Authority.Epoch, state, _stamp, CanMove, Footing) == MoveVerdict.Rejected)
            {
                Rejected++;
            }

            Started += Authority.Started is null ? 0 : 1;

            _accepted.Add(state);
        }
    }
}
