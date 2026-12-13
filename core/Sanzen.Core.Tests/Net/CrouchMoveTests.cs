using Sanzen.Core.Net.Protocol;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Net;

/// <summary>SNZ-112, ARCHITETTURA §6.1: l'ospite e chi si accovaccia.</summary>
public sealed class CrouchMoveTests
{
    private const float Walk = 5f;
    private const float Run = 8f;
    private const float Crouch = 2.5f;
    private static readonly MoveLimits Limits = TestMovement.At(Run) with { WalkSpeed = Walk };

    [Theory]
    [InlineData(Crouch, 33, 0)]
    [InlineData(Crouch, 100, 0)]
    [InlineData(Walk, 33, 1)]
    [InlineData(Run, 33, 1)]
    [InlineData(Run, 100, 1)]
    public void Submit_WhoIsLow_GoesAtTheCrouchSpeed(float speed, int every, int expected)
    {
        var client = new Client();
        client.Go(1f, Crouch, true);
        client.Go(3f, speed, true, every);

        Assert.Equal(expected, Math.Min(1, client.Rejected));
    }

    // Come Pace: la velocità va dall'una all'altra a 15 m/s². In tutte le direzioni del passaggio, anche fitto, anche coi messaggi persi.
    [Theory]
    [InlineData(Run, 33, 1f)]
    [InlineData(Run, 100, 1f)]
    [InlineData(Run, 33, 0.2f)]
    [InlineData(Walk, 33, 0.1f)]
    [InlineData(Run, 200, 0.5f)]
    [InlineData(Run, 33, 0.033f)]
    public void Submit_GoingDownAndUp_IsNotRejected(float standing, int every, float stay)
    {
        var client = new Client();
        client.Step(0f, false);
        var speed = standing;
        for (var change = 0; change < 40; change++)
        {
            var isLow = change % 2 == 1;
            for (var time = 0f; time < stay; time += every / 1000f)
            {
                var sum = 0f;
                for (var msec = 0; msec < every; msec++)
                {
                    speed = isLow ? MathF.Max(Crouch, speed - 0.015f) : MathF.Min(standing, speed + 0.015f);
                    sum += speed;
                }

                client.Step(sum / every, isLow, every);
            }
        }

        Assert.Equal(0, client.Rejected);
    }

    [Fact]
    public void Submit_StandingWhereItDoesNotFit_IsRejected_AndGoesBackLow()
    {
        var client = new Client();
        client.Go(1f, Crouch, true, footing: new Footing(true, false, FitsStanding: false));
        Assert.Equal(0, client.Rejected);

        client.Step(Crouch, false, footing: new Footing(true, false, FitsStanding: false));
        Assert.Equal(1, client.Rejected);
        Assert.True(client.Authority.LastGood.IsLow);

        client.Step(Crouch, false, footing: new Footing(true, false));
        Assert.Equal(1, client.Rejected);
        Assert.False(client.Authority.LastGood.IsLow);
    }

    // Chi è morto in piedi sotto qualcosa non si può muovere: non lo si corregge all'infinito.
    [Fact]
    public void Submit_WhoIsDeadWhereItDoesNotFit_IsLeftThere()
    {
        var client = new Client();
        client.Go(1f, 0f, false, canMove: false, footing: new Footing(true, false, FitsStanding: false));

        Assert.Equal(0, client.Rejected);
    }

    [Fact]
    public void Sample_TellsWhoIsLow_FromTheStateBefore()
    {
        var buffer = new InterpolationBuffer();
        buffer.Add(new BodyState(100, 0, 0, 0, 0));
        buffer.Add(new BodyState(200, 1, 0, 0, 0, IsLow: true));
        buffer.Add(new BodyState(300, 2, 0, 0, 0, IsLow: true));

        Assert.False(buffer.Sample(150)!.Value.IsLow);
        Assert.True(buffer.Sample(250)!.Value.IsLow);
        Assert.True(buffer.Sample(900)!.Value.IsLow);
    }

    private sealed class Client
    {
        private long _stamp = 1000;

        public MoveAuthority Authority { get; } = new(new BodyState(0, 0, 0, 0, 0), Limits);

        public int Rejected { get; private set; }

        public void Go(float seconds, float speed, bool isLow, int every = 33, bool canMove = true, Footing? footing = null)
        {
            for (var time = 0f; time < seconds; time += every / 1000f)
            {
                Step(speed, isLow, every, canMove, footing);
            }
        }

        public void Step(float speed, bool isLow, int every = 33, bool canMove = true, Footing? footing = null)
        {
            _stamp += every;
            var z = Authority.LastGood.Z - (speed * every / 1000f);
            if (Authority.Submit(Authority.Epoch, new BodyState(_stamp, 0, 0, z, 0, isLow), _stamp, canMove, footing) == MoveVerdict.Rejected)
            {
                Rejected++;
            }
        }
    }
}
