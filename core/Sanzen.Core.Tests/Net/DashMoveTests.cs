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

    // Farsi respingere apposta, e poi dire un'ora più avanti, non accorcia l'attesa: la conta anche l'orologio dell'ospite.
    [Theory]
    [InlineData(0)]
    [InlineData(250)]
    [InlineData(2000)]
    public void Started_AfterARejectionOnPurpose_StillWaitsForTheRest(long jump)
    {
        var host = new MoveAuthority(new BodyState(0, 0, 0, 0, 0), Limits);
        var (clock, dashes) = (10000L, 0);
        for (var now = 10000L; now < 40000L; now += 10)
        {
            host.Submit(host.Epoch, new BodyState(++clock, float.NaN, 0, 0, 0), now);
            clock += jump;
            host.Submit(host.Epoch, new BodyState(clock, 0, 0, host.LastGood.Z, 0), now);
            clock += MoveAuthority.ClockMarginMsec;
            host.Submit(host.Epoch, new BodyState(clock, 0, 0, host.LastGood.Z, 0, false, ImpulseKind.Dash), now);
            dashes += host.Started is null ? 0 : 1;
        }

        output.WriteLine($"spostando l'orologio di {jump} ms: {dashes} schivate in 30 s");
        Assert.InRange(dashes, 1, 31); // una al secondo: l'attesa
    }

    // E il passo dopo il dash, o durante un colpo, resta il passo.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Submit_AfterARejectionOnPurpose_OneStillWalks(bool strikes)
    {
        var limits = Limits with { WalkSpeed = 2f };
        var host = new MoveAuthority(new BodyState(0, 0, 0, 0, 0), limits);
        var (now, clock, z) = (10000L, 10000L, 0f);
        Assert.Equal(MoveVerdict.Accepted, host.Submit(0, new BodyState(clock, 0, 0, 0, 0, false, strikes ? ImpulseKind.None : ImpulseKind.Dash), now));
        if (strikes)
        {
            host.Strike();
        }

        host.Submit(0, new BodyState(clock + 1, float.NaN, 0, 0, 0), now);
        clock += 5000;
        var rejected = 0;
        for (var step = 0; step < 14; step++)
        {
            (now, clock, z) = (now + 33, clock + 33, z - (Run * 0.033f));
            rejected += host.Submit(1, new BodyState(clock, 0, 0, z, 0), now) == MoveVerdict.Rejected ? 1 : 0;
        }

        Assert.Equal(1, rejected);
    }

    // Chi è onesto e torna indietro per altro (qui a caso) poi scatta come prima, con ogni ritardo: la correzione gli arriva dopo, e
    // intanto manda stati che non contano.
    [Theory]
    [InlineData(5, 0, 0)]
    [InlineData(40, 30, 0.02f)]
    [InlineData(100, 200, 0.1f)]
    [InlineData(150, 240, 0.2f)]
    public void Submit_AnHonestDasherCorrectedNowAndThen_IsNotRejectedAgain(int delay, int jitter, float lost)
    {
        var random = new Random(1131);
        var (rejected, dashes, forced, worst) = (0, 0, 0, string.Empty);
        for (var game = 0; game < 60; game++)
        {
            var player = new SlidingPlayer(Parameters) { Input = new(0f, -1f), HoldsRun = true };
            var host = new MoveAuthority(player.State, Limits);
            var (next, arrived, was, epoch, correctedAt) = (0.0, 0L, false, 0, long.MaxValue);
            for (var step = 0; step < 1800; step++)
            {
                if (player.State.Stamp >= correctedAt)
                {
                    player.PutBack(host.LastGood);
                    (epoch, correctedAt) = (host.Epoch, long.MaxValue);
                }

                if (random.Next(10) == 0)
                {
                    player.PressDash();
                }

                player.Look = random.Next(50) == 0 ? random.NextSingle() * MathF.Tau : player.Look;
                player.Step();
                dashes += player.IsDashing && !was ? 1 : 0;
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
                var before = host.LastGood;
                var verdict = host.Submit(epoch, player.State, arrived);
                if (verdict == MoveVerdict.Rejected)
                {
                    rejected++;
                    worst = worst.Length == 0 ? $"partita {game}, passo {step}: {player.State}, dopo {before}" : worst;
                }
                else if (verdict == MoveVerdict.Accepted && random.Next(60) == 0)
                {
                    forced++;
                    verdict = host.Submit(epoch, player.State with { Stamp = player.State.Stamp + 1, X = float.NaN }, arrived);
                }

                correctedAt = verdict == MoveVerdict.Rejected ? arrived + delay + random.Next(jitter + 1) : correctedAt;
            }
        }

        output.WriteLine($"{dashes} dash, {forced} correzioni volute, {rejected} rifiuti, il primo in {worst}");
        Assert.True(dashes > 700 && forced > 200, $"solo {dashes} dash e {forced} correzioni");
        Assert.True(rejected == 0, $"{rejected} rifiuti, il primo in {worst}");
    }

    // Chi è salito su una cassa mentre ancora saliva ha finito di saltare: da lì si scatta e si esce dall'altro bordo.
    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    public void Submit_JustLandedOnACrate_ADashIsAccepted(int wait)
    {
        const float crate = 0.8f;
        var flyer = new Flyer();
        flyer.Jump(8, crate);
        for (var step = 0; step < wait; step++)
        {
            flyer.See(crate, 0.2f, crate, crate, ImpulseKind.None, false);
        }

        flyer.See(crate, 0.79f, crate, crate, ImpulseKind.Dash, false);
        for (var step = 1; step < 5; step++)
        {
            var fall = 7.5f * step * 0.033f * step * 0.033f;
            flyer.See(crate - fall, TestMovement.Dash.Distance(step * 0.033f, (step + 1) * 0.033f) * Run, step == 1 ? crate : 0f, 0f, ImpulseKind.Dash, true);
        }

        Assert.Equal(0, flyer.Rejected);
    }

    // Dopo uno scatto in volo ci si posa sul bordo di una cassa per un passo solo, che nessun messaggio dice, e da lì si salta: più in alto di
    // quanto si potrebbe dal pavimento, ma la cassa l'ospite l'ha vista sotto i piedi (SNZ-118). Se non c'era, no.
    [Theory]
    [InlineData(0.84f, 0)]
    [InlineData(0f, 1)]
    public void Submit_AfterOneStepOnTheEdgeOfACrate_AJumpIsAccepted(float crate, int expected)
    {
        var flyer = new Flyer();
        flyer.Jump(9);
        var height = flyer.Host.LastGood.Y;
        for (var step = 0; step < 9; step++)
        {
            flyer.See(height, TestMovement.Dash.Distance(step * 0.033f, (step + 1) * 0.033f) * Run, 0f, 0f, ImpulseKind.Dash, true, false);
        }

        for (var time = 0.033f; height - (7.5f * time * time) > 0.95f; time += 0.033f)
        {
            flyer.See(height - (7.5f * time * time), 0.2f, 0f, 0f, ImpulseKind.None, true, false);
        }

        Assert.Equal(0, flyer.Rejected);
        flyer.See(0.95f, 0.1f, 0f, crate, ImpulseKind.None, true, false);
        flyer.See(0.935f, 0.01f, crate, crate, ImpulseKind.None, false, false);
        flyer.See(0.923f, 0.2f, crate, 0f, ImpulseKind.None, false, false);
        flyer.Jumps++;
        for (var step = 1; step < 12; step++)
        {
            var time = step * 0.033f;
            flyer.See(0.923f + (MathF.Sqrt(2f * 15f * 1.1f) * time) - (7.5f * time * time), 0.2f, 0f, 0f, ImpulseKind.None, true, false);
        }

        Assert.Equal(expected, Math.Min(1, flyer.Rejected));
    }

    // Giù dal bordo di un gradino la quota sotto i piedi scende a ogni stato, e chi salta un attimo dopo è partito dal gradino, non da lì.
    [Fact]
    public void Submit_AJumpJustAfterALowEdge_StartsFromTheEdge()
    {
        var flyer = new Flyer(0.5f);
        flyer.See(0.44f, 0.16f, 0.5f, 0.44f, ImpulseKind.None, false, true);
        flyer.See(0.436f, 0.16f, 0.44f, 0.23f, ImpulseKind.None, false, false);
        flyer.See(0.415f, 0.16f, 0.23f, 0f, ImpulseKind.None, true, false);
        flyer.Jumps++;
        for (var step = 1; step < 20; step++)
        {
            var time = step * 0.033f;
            flyer.See(0.415f + (MathF.Sqrt(2f * 15f * 1.1f) * time) - (7.5f * time * time), 0.1f, 0f, 0f, ImpulseKind.None, true, false);
        }

        Assert.Equal(0, flyer.Rejected);
    }

    // Chi scatta in volo contro lo spigolo di un mobile ci striscia sopra: sale, ma ha il mobile subito sotto i piedi (SNZ-118).
    [Theory]
    [InlineData(true, 0)]
    [InlineData(false, 1)]
    public void Submit_AnAirDashThatScrapesOverAnEdge_IsAccepted(bool isOver, int expected)
    {
        var flyer = new Flyer();
        flyer.Jump(4);
        var height = flyer.Host.LastGood.Y;
        flyer.See(height, 0.5f, 0f, 0f, ImpulseKind.Dash, true, false);
        flyer.See(height, 0.5f, 0f, 0f, ImpulseKind.Dash, true, false);
        Assert.Equal(0, flyer.Rejected);
        flyer.See(height + 0.2f, 0.4f, 0f, isOver ? height + 0.13f : 0f, ImpulseKind.Dash, false, false);

        Assert.Equal(expected, flyer.Rejected);
    }

    // In volo: uno solo, alla stessa quota, finché dura; poi si cade, e non si salta.
    [Theory]
    [InlineData("come dice la regola", 0)]
    [InlineData("salendo ancora", 1)]
    [InlineData("restando lassù", 1)]
    [InlineData("scattando ancora", 1)]
    [InlineData("saltando ancora", 1)]
    [InlineData("salendo un poco a ogni stato", 1)]
    public void Submit_InTheAir_OneDashAtTheSameHeight(string what, int expected)
    {
        foreach (var start in new[] { 2, 6, 11, 16 })
        {
            foreach (var isFall in new[] { false, true })
            {
                var flyer = new Flyer(isFall ? 30f : 20f, isFall);
                if (isFall)
                {
                    flyer.Fall(start);
                }
                else
                {
                    flyer.Jump(start);
                }

                var (height, rise) = (flyer.Host.LastGood.Y, 0f);
                for (var step = 0; step < 9; step++)
                {
                    rise += what == "salendo ancora" ? 0.05f : what.StartsWith("salendo un", StringComparison.Ordinal) ? 0.02f : 0f;
                    flyer.See(height + rise, TestMovement.Dash.Distance(step * 0.033f, (step + 1) * 0.033f) * Run, 0f, 0f, ImpulseKind.Dash, true);
                }

                if (what == "saltando ancora")
                {
                    flyer.Jumps++;
                }

                for (var step = 1; step < 45; step++)
                {
                    var isAgain = what == "scattando ancora" && step > 31;
                    var fallen = what == "restando lassù" ? 0f : 7.5f * MathF.Pow(MathF.Max(0f, step * 0.033f), 2f);
                    flyer.See(height + rise - fallen, Run * 0.033f, 0f, 0f, isAgain ? ImpulseKind.Dash : ImpulseKind.None, true);
                }

                Assert.True(expected == Math.Min(1, flyer.Rejected), $"dopo {start} stati, cadendo {isFall}: {flyer.Rejected} rifiuti");
            }
        }
    }

    // Chi trucca prova a ogni stato a restare dov'è, scattando o no, e scende solo di quanto l'ospite pretende: in due secondi è giù lo stesso.
    [Theory]
    [InlineData(33)]
    [InlineData(100)]
    public void Submit_WhoTriesToStayUp_FallsAnyway(int every)
    {
        List<BodyState> seen = [new BodyState(1000, 0, 100f, 0, 0)];
        while (seen[^1].Stamp < 3000)
        {
            var last = seen[^1];
            var drop = 0f;
            BodyState? next = null;
            for (; next is null; drop += 0.02f)
            {
                foreach (var impulse in new[] { ImpulseKind.Dash, ImpulseKind.None })
                {
                    foreach (var jumps in new[] { last.Jumps, (byte)(last.Jumps + 1) })
                    {
                        var state = new BodyState(last.Stamp + every, 0, last.Y - drop, last.Z - 0.1f, 0, false, impulse, true, jumps);
                        next ??= last.Stamp == 1000 && impulse == ImpulseKind.Dash ? null : IsAccepted(state) ? state : null;
                    }
                }
            }

            seen.Add(next.Value);
        }

        var fell = 100f - seen[^1].Y;
        output.WriteLine($"ogni {every} ms: in 2 s è sceso di {fell:0.0} m, coi dash {seen.Count(state => state.Impulse == ImpulseKind.Dash)} stati");
        Assert.True(fell > 4f, $"in 2 s è sceso solo di {fell} m");

        bool IsAccepted(BodyState state)
        {
            var host = new MoveAuthority(new BodyState(0, 0, 100f, 0, 0), Limits);
            var isFirst = true;
            foreach (var one in seen.Append(state))
            {
                if (host.Submit(0, one, one.Stamp, true, isFirst ? new Footing(true, false, true, 100f, 100f) : new Footing(false, false, true, isFirst ? 100f : 0f, 0f)) != MoveVerdict.Accepted)
                {
                    return false;
                }

                isFirst = false;
            }

            return true;
        }
    }

    private sealed class Flyer(float floorBelow = 0f, bool isFall = false)
    {
        private float _z;
        private long _now = 1000;

        // Sotto c'è il vuoto: l'altezza è quella da dove si è saltati, o caduti.
        public MoveAuthority Host { get; } = Start(floorBelow);

        public byte Jumps { get; set; }

        public int Rejected { get; private set; }

        private static MoveAuthority Start(float height)
        {
            var host = new MoveAuthority(new BodyState(0, 0, height, 0, 0), Limits);
            host.Submit(0, new BodyState(1000, 0, height, 0, 0), 1000, true, new Footing(true, false, true, height, height));
            return host;
        }

        public void Jump(int states, float crate = float.PositiveInfinity)
        {
            Jumps++;
            for (var step = 1; step <= states; step++)
            {
                var time = step * 0.033f;
                var y = floorBelow + (MathF.Sqrt(2f * 15f * 1.1f) * time) - (7.5f * time * time);
                var isOver = y >= crate;
                See(isOver ? crate : y, 0.2f, isOver ? crate : step == 1 ? floorBelow : 0f, isOver ? crate : 0f, ImpulseKind.None, !isOver);
            }

            Assert.Equal(0, Rejected);
        }

        public void Fall(int states)
        {
            Assert.True(isFall);
            for (var step = 1; step <= states; step++)
            {
                See(floorBelow - (7.5f * step * step * 0.033f * 0.033f), 0.2f, 0f, 0f, ImpulseKind.None, true);
            }

            Assert.Equal(0, Rejected);
        }

        public void See(float y, float way, float floorBefore, float floor, ImpulseKind impulse, bool isAirborne, bool? isSupported = null)
        {
            (_now, _z) = (_now + 33, _z - way);
            var state = new BodyState(_now, 0, y, _z, 0, false, impulse, isAirborne, Jumps);
            if (Host.Submit(Host.Epoch, state, _now, true, new Footing(isSupported ?? y - floor <= 0.2f, false, true, floorBefore, floor)) == MoveVerdict.Rejected)
            {
                Rejected++;
                _z = Host.LastGood.Z;
            }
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
