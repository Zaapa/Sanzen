using System.Numerics;
using Sanzen.Core.Rules.Characters;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Rules.Characters;

/// <summary>SNZ-243: la pergamena con la mappa del dungeon in mano: dove si estrae, quando si ripone, e che con lei si cammina più piano e basta.</summary>
public sealed class MapHoldTests
{
    private const float Frame = 1f / 60f;
    private static readonly MovementParameters Parameters = TestMovement.Walking(5f);
    private static readonly Vector2 Ahead = new(0f, -1f);

    [Fact]
    public void TheKey_TakesTheMapOutWhereThereIsOne_AndPutsItAwayAnywhere()
    {
        var hold = new MapHold();

        Assert.False(hold.Toggle(canOpen: false));
        Assert.False(hold.IsOpen);
        Assert.True(hold.Toggle(canOpen: true));
        Assert.True(hold.IsOpen);
        Assert.False(hold.AllowsActions);
        Assert.True(hold.Toggle(canOpen: false));
        Assert.False(hold.IsOpen);
        Assert.True(hold.AllowsActions);
    }

    [Fact]
    public void WhoCanNoLongerHoldIt_PutsItAway()
    {
        var hold = new MapHold();
        hold.Toggle(canOpen: true);

        Assert.False(hold.Keep(canHold: true));
        Assert.True(hold.IsOpen);
        Assert.True(hold.Keep(canHold: false));
        Assert.False(hold.IsOpen);
        Assert.False(hold.Keep(canHold: false));
    }

    [Fact]
    public void WithTheMap_OneWalksAtTheMapPace_EvenHoldingTheRunCommand_AndStartsThere()
    {
        var pace = new Pace();
        for (var step = 0; step < 60; step++)
        {
            Assert.Equal(Parameters.MapSpeed, pace.Step(Ahead, wantsToRun: true, Parameters, Frame, readsMap: true), 3);
            Assert.Equal(Gait.Map, pace.Gait);
        }

        // Ripostala, si torna al passo e alla corsa senza salti.
        var before = Parameters.MapSpeed;
        for (var step = 0; step < 30; step++)
        {
            var now = pace.Step(Ahead, wantsToRun: true, Parameters, Frame);
            Assert.InRange(now - before, 0f, 0.26f);
            before = now;
        }

        Assert.Equal(Parameters.RunSpeed, before);
        Assert.True(Parameters.MapSpeed < Parameters.MoveSpeed);
    }
}
