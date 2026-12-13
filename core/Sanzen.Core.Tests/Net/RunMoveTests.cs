using Sanzen.Core.Net.Protocol;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Net;

/// <summary>
/// SNZ-111, ARCHITETTURA §6.1: l'ospite accetta chi corre come dice la regola, e respinge chi va più in fretta, chi corre
/// all'indietro e chi corre mentre colpisce.
/// </summary>
public sealed class RunMoveTests
{
    private const float Walk = 5f;
    private const float Run = 8f;
    private static readonly MoveLimits Limits = TestMovement.At(Run) with { WalkSpeed = Walk };

    // Verso −Z a imbardata zero: di quanti gradi ci si scosta, a sinistra. Anche con un messaggio su tre perso.
    [Theory]
    [InlineData(0f, Run, 33, 0)]
    [InlineData(45f, Run, 33, 0)]
    [InlineData(90f, Run, 33, 0)]
    [InlineData(-100f, Run, 33, 0)]
    [InlineData(0f, Run, 100, 0)]
    [InlineData(135f, Walk, 33, 0)]
    [InlineData(180f, Walk, 33, 0)]
    [InlineData(180f, Walk, 100, 0)]
    [InlineData(0f, 10.5f, 33, 1)]
    [InlineData(90f, 10.5f, 33, 1)]
    [InlineData(135f, Run, 33, 1)]
    [InlineData(180f, Run, 33, 1)]
    [InlineData(180f, Run, 100, 1)]
    public void Submit_JudgesTheSpeedByTheWay(float degrees, float speed, int everyMsec, int expected)
    {
        var client = new Client();

        client.Go(3f, degrees, speed, everyMsec);

        Assert.Equal(expected, Math.Min(1, client.Rejected));
    }

    // Il client gira lo sguardo di colpo e il corpo lo segue in un quinto di secondo: per quel poco corre «all'indietro».
    [Fact]
    public void Submit_ARunnerWhoTurnsAround_IsNotRejected()
    {
        var client = new Client();
        for (var turn = 0; turn < 10; turn++)
        {
            client.Go(0.4f, 0f, Run);
            for (var step = 0; step < 6; step++)
            {
                client.Step(180f - (30f * step), Run, 30f);
            }
        }

        Assert.Equal(0, client.Rejected);
    }

    // Chi segue la regola rallenta in un quinto di secondo quando colpisce, e poi riprende; anche colpendo a ripetizione.
    [Theory]
    [InlineData(0.5f)]
    [InlineData(0.8f)]
    [InlineData(2f)]
    public void Strike_AnHonestRunner_IsNotRejected(float every)
    {
        var client = new Client();
        client.Go(1f, 0f, Run);
        for (var blow = 0; blow < 8; blow++)
        {
            client.Authority.Strike();
            for (var time = 0f; time < every; time += 0.033f)
            {
                var slowing = MathF.Max(Walk, Run - (15f * time));
                client.Step(0f, time < 0.5f ? slowing : MathF.Min(Run, Walk + (15f * (time - 0.5f))));
            }
        }

        Assert.Equal(0, client.Rejected);
    }

    [Fact]
    public void Strike_AgainAndAgain_WhoKeepsRunning_IsRejected()
    {
        var client = new Client();
        client.Go(1f, 0f, Run);
        Assert.Equal(0, client.Rejected);
        for (var blow = 0; blow < 4; blow++)
        {
            client.Authority.Strike();
            client.Go(0.5f, 0f, Run);
        }

        Assert.True(client.Rejected > 0, "chi colpisce senza smettere di correre passa");
    }

    // Finito il colpo, un buco di rete che comincia dentro e finisce fuori conta solo per la parte di dentro.
    [Fact]
    public void Strike_AGapAcrossItsEnd_CountsOnlyWhatIsInside()
    {
        var client = new Client();
        client.Go(1f, 0f, Run);
        client.Authority.Strike();
        client.Go(0.4f, 0f, Walk);
        client.Step(0f, Run, everyMsec: 600);

        Assert.Equal(0, client.Rejected);
    }

    /// <summary>Un client sul piano: il corpo guarda sempre verso −Z, e gli stati arrivano puntuali.</summary>
    private sealed class Client
    {
        private long _stamp = 1000;
        private (float X, float Z) _at;
        private float _yaw;

        public Client() => Authority.Submit(0, new BodyState(_stamp, 0f, 0f, 0f, 0f), _stamp);

        public MoveAuthority Authority { get; } = new(default, Limits);

        public int Rejected { get; private set; }

        public void Go(float seconds, float degrees, float speed, int everyMsec = 33)
        {
            for (var time = 0; time < seconds * 1000f; time += everyMsec)
            {
                Step(degrees, speed, 0f, everyMsec);
            }
        }

        public void Step(float degrees, float speed, float turnDegrees = 0f, int everyMsec = 33)
        {
            var (sin, cos) = MathF.SinCos(_yaw + float.DegreesToRadians(degrees));
            _yaw += float.DegreesToRadians(turnDegrees);
            _stamp += everyMsec;
            _at = (_at.X - (sin * speed * everyMsec / 1000f), _at.Z - (cos * speed * everyMsec / 1000f));
            if (Authority.Submit(Authority.Epoch, new BodyState(_stamp, _at.X, 0f, _at.Z, _yaw), _stamp) == MoveVerdict.Rejected)
            {
                Rejected++;
                _at = (Authority.LastGood.X, Authority.LastGood.Z);
            }
        }
    }
}
