using Sanzen.Core.Net.Protocol;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Net;

/// <summary>
/// SNZ-110: l'ospite non respinge chi sale una scala, la scende o cade da un bordo, a nessuna velocità, e non lascia
/// salire, restare per aria o passare un solaio a chi bara. Il terreno lo vede l'ospite (<see cref="Footing"/>).
/// </summary>
public sealed class VerticalMoveTests
{
    private const int StepMsec = 33;
    private const float Step = StepMsec / 1000f;
    private const float Slope = 0.75f; // 3 m di salita su 4
    private static readonly Footing Ground = new(true, false);
    private static readonly Footing Air = new(false, false);

    private static MoveAuthority Standing(float speed = 5f, float y = 0f)
    {
        var authority = new MoveAuthority(new BodyState(0, 0, y, 0, 0), TestMovement.At(speed));
        Assert.Equal(MoveVerdict.Accepted, Send(authority, 0, 0, y, Ground));
        return authority;
    }

    // Lo stato del passo step, con l'orologio dell'ospite uguale a quello del client.
    private static MoveVerdict Send(MoveAuthority authority, int step, float x, float y, Footing? footing, bool canMove = true) =>
        authority.Submit(authority.Epoch, new BodyState(1000 + (step * StepMsec), x, y, 0, 0), 1000 + (step * StepMsec), canMove, footing);

    [Theory]
    [InlineData(5f)]
    [InlineData(8f)]
    [InlineData(16f)]
    public void AStaircase_UpAndDown_IsAccepted_AtEverySpeed(float speed)
    {
        var authority = Standing(speed);
        var across = speed * Step / MathF.Sqrt(1 + (Slope * Slope));
        var (x, y) = (0f, 0f);
        for (var step = 1; step <= 40; step++)
        {
            (x, y) = (x + across, y + ((step <= 20 ? 1 : -1) * across * Slope));
            Assert.Equal(MoveVerdict.Accepted, Send(authority, step, x, y, Ground));
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AFallFromALoft_IsAccepted_AliveOrDead(bool alive)
    {
        var authority = Standing(y: 12f);
        var (x, fallen, speed) = (0f, 0f, 0f);
        for (var step = 1; fallen < 12f; step++)
        {
            speed = MathF.Min(speed + (TestMovement.Gravity * Step), 20f);
            fallen = MathF.Min(fallen + (speed * Step), 12f);
            x += alive ? 5f * Step : 0f;
            Assert.Equal(MoveVerdict.Accepted, Send(authority, step, x, 12f - fallen, fallen < 12f ? Air : Ground, alive));
        }

        Assert.Equal(0f, authority.LastGood.Y);
    }

    [Fact]
    public void AFallWithManyLostMessages_IsAccepted()
    {
        var authority = Standing(y: 3f);

        // Mezzo secondo senza messaggi, ancora sul soppalco; poi già per aria; poi a terra.
        Assert.Equal(MoveVerdict.Accepted, Send(authority, 16, 2.6f, 3f, Air));
        Assert.Equal(MoveVerdict.Accepted, Send(authority, 34, 5.5f, 0.3f, Air));
        Assert.Equal(MoveVerdict.Accepted, Send(authority, 36, 5.8f, 0f, Ground));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void RisingOnTheSpot_IsRejected(bool seesTheGround)
    {
        // Piano piano, ben sotto la velocità di chi cammina, e anche se l'ospite non ha quel luogo.
        var authority = Standing();
        var verdicts = Enumerable.Range(1, 20).Select(step => Send(authority, step, 0, step * 0.05f, seesTheGround ? Air : null)).ToList();

        Assert.Contains(MoveVerdict.Rejected, verdicts);
        Assert.True(authority.LastGood.Y <= MoveAuthority.ClimbSlack);
    }

    [Fact]
    public void WalkingUpOnNothing_IsRejected_AndGoesBackToTheGround()
    {
        var authority = Standing();
        var verdict = MoveVerdict.Accepted;
        for (var step = 1; step <= 20 && verdict == MoveVerdict.Accepted; step++)
        {
            verdict = Send(authority, step, step * 0.12f, step * 0.09f, Air); // la pendenza di una scala, ma la scala non c'è
        }

        Assert.Equal(MoveVerdict.Rejected, verdict);
        Assert.Equal(0f, authority.LastGood.Y);
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(0.5f)]
    public void HangingInTheAir_IsRejected_AndGoesBackToTheGround(float sinkPerSecond)
    {
        var authority = Standing(y: 3f);
        var verdict = MoveVerdict.Accepted;
        var step = 0;
        while (verdict == MoveVerdict.Accepted && step < 60)
        {
            step++;
            verdict = Send(authority, step, step * 0.1f, 3f - (step * Step * sinkPerSecond), Air);
        }

        Assert.Equal(MoveVerdict.Rejected, verdict);
        Assert.InRange(step, 2, 15);
        Assert.Equal(new BodyState(1000, 0, 3, 0, 0), authority.LastGood);
    }

    [Fact]
    public void HangingInTheAir_BetweenOneCorrectionAndTheNext_DoesNotLast()
    {
        // Si fa respingere apposta, per ricominciare da capo il conto della caduta: si ritrova sempre a terra.
        var authority = Standing(y: 3f);
        for (var step = 1; step < 300; step++)
        {
            var good = authority.LastGood;
            Send(authority, step, step % 5 == 0 ? 1000 : good.X + 0.1f, good.Y, Air);
        }

        Assert.True(authority.LastGood.X < 1.5f, $"per aria fino a {authority.LastGood.X} m");
    }

    [Fact]
    public void GoingThroughAFloor_IsRejected()
    {
        var authority = Standing(y: 3f);

        Assert.Equal(MoveVerdict.Rejected, Send(authority, 1, 0, 2.6f, new Footing(true, true)));
        Assert.Equal(3f, authority.LastGood.Y);
    }

    [Fact]
    public void FallingFasterThanAFall_IsRejected()
    {
        var authority = Standing(y: 30f);

        Assert.Equal(MoveVerdict.Rejected, Send(authority, 1, 0, 20f, Air));
    }

    [Fact]
    public void WhoIsDead_DoesNotRise()
    {
        var authority = Standing();

        Assert.Equal(MoveVerdict.Rejected, Send(authority, 1, 0, 0.1f, Ground, canMove: false));
    }
}
