using System.Numerics;
using Sanzen.Core.Models;

namespace Sanzen.Core.Tests.Models;

/// <summary>
/// Come vola un pezzo di ciò che si rompe (SNZ-244): cade, rimbalza sul pavimento di dove stava l'oggetto perdendo forza, si ferma e
/// scivola fino a stare fermo; sparisce quando il suo tempo finisce. La polvere sale piano e rallenta nell'aria.
/// </summary>
public sealed class ShardFlightTests
{
    private const float Step = 0.01f;

    private static readonly ShardRules Rules = new(Gravity: 10f, Bounce: 0.5f, Friction: 4f, Drag: 0f, Settle: 0.5f);

    [Fact]
    public void InTheAir_ItFalls()
    {
        var shard = new Shard { At = new Vector3(0, 1, 0), Floor = 0, Left = 2 };

        Assert.True(ShardFlight.Step(ref shard, 0.1f, Rules));

        Assert.Equal(-1f, shard.Velocity.Y, 4);
        Assert.True(shard.At.Y < 1f);
        Assert.False(shard.OnFloor);
    }

    [Fact]
    public void OnTheFloor_ItBouncesWithLessForce_AndNeverGoesUnder()
    {
        var shard = new Shard { At = new Vector3(0, 0.01f, 0), Velocity = new Vector3(0, -4, 0), Floor = 0, Left = 2 };

        ShardFlight.Step(ref shard, Step, Rules);

        Assert.Equal(0f, shard.At.Y);
        Assert.True(shard.Velocity.Y > 1.9f && shard.Velocity.Y < 2.1f, $"rimbalza a {shard.Velocity.Y} m/s");
        Assert.False(shard.OnFloor);
    }

    [Fact]
    public void AfterSomeBounces_ItRests_AndSlidesToAStop()
    {
        var shard = new Shard { At = new Vector3(0, 1, 0), Velocity = new Vector3(2, 3, 0), Floor = 0, Left = 10 };
        var lowest = float.MaxValue;
        for (var time = 0f; time < 4f; time += Step)
        {
            ShardFlight.Step(ref shard, Step, Rules);
            lowest = MathF.Min(lowest, shard.At.Y);
        }

        Assert.True(shard.OnFloor);
        Assert.Equal(0f, lowest);
        Assert.Equal(0f, shard.At.Y);
        Assert.Equal(Vector3.Zero, shard.Velocity);
    }

    [Fact]
    public void WhenItsTimeEnds_ItIsGone()
    {
        var shard = new Shard { At = Vector3.One, Floor = 0, Left = 0.015f };

        Assert.True(ShardFlight.Step(ref shard, Step, Rules));
        Assert.False(ShardFlight.Step(ref shard, Step, Rules));
    }

    [Fact]
    public void Dust_Rises_AndTheAirSlowsIt()
    {
        var dust = new ShardRules(Gravity: -0.5f, Bounce: 0f, Friction: 0f, Drag: 3f, Settle: 0f);
        var shard = new Shard { At = new Vector3(0, 0.2f, 0), Velocity = new Vector3(1, 0, 0), Floor = 0, Left = 2 };
        for (var time = 0f; time < 1f; time += Step)
        {
            ShardFlight.Step(ref shard, Step, dust);
        }

        Assert.True(shard.At.Y > 0.2f, $"la polvere è a {shard.At.Y} m");
        Assert.True(shard.Velocity.X is > 0f and < 0.1f, $"dopo un secondo va ancora a {shard.Velocity.X} m/s");
    }
}
