using Sanzen.Core.Common;
using Sanzen.Core.Net.Protocol;
using Sanzen.Core.Rules.Characters;
using Sanzen.Core.Tests.Support;
using Xunit.Abstractions;

namespace Sanzen.Core.Tests.Net;

/// <summary>SNZ-119, ARCHITETTURA §6.1: l'ospite accetta chi scivola come dice la regola, e respinge chi ne fa troppe o troppo lunghe.</summary>
public sealed class SlideMoveTests(ITestOutputHelper output)
{
    private const float Run = 8f;
    private static readonly MovementParameters Parameters = TestMovement.Walking(5f);
    private static readonly MoveLimits Limits = TestMovement.At(Run) with { WalkSpeed = 5f };

    // Una partita di scivolate, accovacciate, fermate e sguardi a caso, mandata ogni 33 ms con messaggi persi e ritardi che
    // cambiano, in ordine: niente è respinto. E l'ospite vede ogni scivolata.
    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(40, 30, 0.02f)]
    [InlineData(150, 100, 0.1f)]
    [InlineData(300, 200, 0.2f)]
    [InlineData(300, 0, 0.5f)]
    public void Submit_AnHonestSlider_IsNeverRejected(int delay, int jitter, float lost)
    {
        var random = new Random(119);
        var (rejected, slides, worst) = (0, 0, string.Empty);
        for (var game = 0; game < 40; game++)
        {
            var player = new SlidingPlayer(Parameters);
            var host = new MoveAuthority(player.State, Limits);
            var (next, arrived, was) = (0.0, 0L, false);
            for (var step = 0; step < 1800; step++)
            {
                if (random.Next(20) == 0 && !player.IsSliding)
                {
                    player.PressCrouch();
                }

                player.HoldsCrouch &= random.Next(30) != 0;
                player.HoldsRun = random.Next(60) == 0 ? !player.HoldsRun : player.HoldsRun || random.Next(40) == 0;
                player.Look = random.Next(50) == 0 ? random.NextSingle() * MathF.Tau : player.Look;
                player.Fits = random.Next(80) == 0 ? !player.Fits : player.Fits || random.Next(30) == 0;
                player.Free = random.Next(80) == 0 ? random.NextSingle() : random.Next(20) == 0 ? 1f : player.Free;
                player.Step();
                slides += player.IsSliding && !was ? 1 : 0;
                was = player.IsSliding;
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
                if (host.Submit(host.Epoch, player.State, arrived) == MoveVerdict.Rejected)
                {
                    rejected++;
                    worst = worst.Length == 0 ? $"partita {game}, passo {step}: {player.State}" : worst;
                    player.Stop();
                }
            }
        }

        output.WriteLine($"{slides} scivolate, {rejected} rifiuti");
        Assert.True(slides > 400, $"solo {slides} scivolate");
        Assert.True(rejected == 0, $"{rejected} rifiuti, il primo in {worst}");
    }

    // Chi dice di scivolare senza frenare, o più a lungo, o di nuovo prima dell'attesa, torna indietro; e così chi in piedi dice di scivolare.
    [Theory]
    [InlineData(8.8f, 0.8f, 33, true)]
    [InlineData(8.8f, 0.8f, 100, true)]
    [InlineData(12f, 0.4f, 33, true)]
    [InlineData(2.4f, 1.2f, 33, true)]
    [InlineData(2.4f, 0.4f, 33, false)]
    public void Submit_ASlideAgainstTheRule_IsRejected(float speed, float seconds, int every, bool isLow)
    {
        var client = new Client();
        client.Go(1f, Run, ImpulseKind.None, false);
        Assert.Equal(0, client.Rejected);
        client.Go(seconds, speed, ImpulseKind.Slide, isLow, every);
        Assert.Equal(1, Math.Min(1, client.Rejected));
        Assert.Equal(ImpulseKind.None, client.Authority.LastGood.Impulse);
    }

    [Theory]
    [InlineData(0.1f, 1)]
    [InlineData(0.4f, 1)]
    [InlineData(0.5f, 0)]
    public void Submit_AnotherSlideTooSoon_IsRejected(float rest, int expected)
    {
        var client = new Client();
        client.Go(1f, Run, ImpulseKind.None, false);
        client.Slide(0.8f);
        client.Go(rest, 2.5f, ImpulseKind.None, false);
        Assert.Equal(0, client.Rejected);
        client.Slide(0.1f);
        Assert.Equal(expected, Math.Min(1, client.Rejected));
    }

    // Uno che al passo va piano: lì la differenza fra passo e scivolata supera il margine dell'ospite. Chi ha appena colpito
    // non corre, e dirsi in scivolata non gli dà la velocità che non ha.
    [Fact]
    public void Submit_ASlideDuringAStrike_IsRejected()
    {
        var client = new Client(Limits with { WalkSpeed = 2.5f });
        client.Go(1f, Run, ImpulseKind.None, false);
        client.Authority.Strike();
        client.Slide(0.5f);
        Assert.Equal(1, Math.Min(1, client.Rejected));
    }

    // Scivolando lo sguardo gira: andare dove non si guarda, lì, non è correre all'indietro.
    [Fact]
    public void Submit_ASlideLookingBack_IsAccepted()
    {
        var client = new Client(Limits with { WalkSpeed = 2.5f });
        client.Go(1f, Run, ImpulseKind.None, false);
        client.Yaw = MathF.PI;
        client.Slide(0.8f);
        Assert.Equal(0, client.Rejected);
    }

    // Il numero di uno slancio che non c'è non passa.
    [Fact]
    public void Submit_AnUnknownImpulse_IsRejected()
    {
        var client = new Client();
        client.Go(0.2f, Run, ImpulseKind.None, false);
        client.Go(0.03f, 1f, (ImpulseKind)77, true);
        Assert.Equal(1, client.Rejected);
    }

    // Comunque si menta, purché l'ospite accetti, in dieci secondi non si va più lontano di chi corre.
    [Theory]
    [InlineData(33)]
    [InlineData(100)]
    [InlineData(450)]
    public void Submit_SlidingAsMuchAsTheHostAllows_DoesNotBeatTheRun(int every)
    {
        var best = 0f;
        foreach (var slides in new[] { false, true })
        {
            var client = new Client();
            client.Go(0.1f, Run, ImpulseKind.None, false);
            var from = client.Authority.LastGood.Z;
            for (var time = 0f; time < 10f; time += every / 1000f)
            {
                // Ogni passo il più lungo che passa.
                var cycle = time % 1.35f;
                var isSlide = slides && cycle < 0.78f;
                client.Farthest(every, isSlide ? ImpulseKind.Slide : ImpulseKind.None, isSlide);
            }

            var way = from - client.Authority.LastGood.Z;
            output.WriteLine($"ogni {every} ms, {(slides ? "scivolando" : "correndo")}: {way:0.0} m in 10 s");
            Assert.True(!slides || way < best, $"scivolando {way} m, correndo {best}");
            best = way;
        }
    }

    // Una scivolata sotto un ostacolo, dove in piedi non ci si sta; e chi muore a metà resta dov'è.
    [Fact]
    public void Submit_UnderAnObstacle_AndDead()
    {
        var client = new Client();
        client.Go(1f, Run, ImpulseKind.None, false);
        client.Footing = new Footing(true, false, FitsStanding: false);
        client.Slide(0.4f);
        Assert.Equal(0, client.Rejected);
        client.CanMove = false;
        client.Go(0.3f, 0f, ImpulseKind.None, true);
        Assert.Equal(0, client.Rejected);
        Assert.Equal(ImpulseKind.None, client.Authority.LastGood.Impulse);
    }

    [Fact]
    public void Sample_TellsWhoSlides_FromTheStateBefore()
    {
        var buffer = new InterpolationBuffer();
        buffer.Add(new BodyState(100, 0, 0, 0, 0));
        buffer.Add(new BodyState(200, 1, 0, 0, 0, true, ImpulseKind.Slide));
        buffer.Add(new BodyState(300, 2, 0, 0, 0));

        Assert.Equal(ImpulseKind.None, buffer.Sample(150)!.Value.Impulse);
        Assert.Equal(ImpulseKind.Slide, buffer.Sample(250)!.Value.Impulse);
        Assert.Equal(ImpulseKind.None, buffer.Sample(900)!.Value.Impulse);
    }

    private sealed class Client(MoveLimits? limits = null)
    {
        private readonly List<BodyState> _accepted = [];
        private long _stamp = 1000;

        public MoveAuthority Authority { get; } = new(new BodyState(0, 0, 0, 0, 0), limits ?? Limits);

        public int Rejected { get; private set; }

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

        // Come dice la regola, con la strada vera di ogni tratto.
        public void Slide(float seconds)
        {
            for (var time = 0f; time + 0.033f < seconds + 0.001f; time += 0.033f)
            {
                Step(TestMovement.Slide.Distance(time, time + 0.033f) * Run, ImpulseKind.Slide, true, 33);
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

            _accepted.Add(state);
        }
    }
}
