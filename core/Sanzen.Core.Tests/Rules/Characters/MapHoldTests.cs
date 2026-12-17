using System.Numerics;
using Sanzen.Core.Rules.Characters;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Rules.Characters;

/// <summary>SNZ-243: la pergamena con la mappa del dungeon in mano: dove si estrae, quando si ripone, e che con lei si cammina al passo di sempre, senza correre.</summary>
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

    // La persona, 17/12/2026: «no la velocità resta la stessa». Con la mappa in mano si cammina alla velocità di sempre, anche col comando della
    // corsa premuto; chi correva torna subito al passo.
    [Fact]
    public void WithTheMap_OneWalksAtTheUsualPace_EvenHoldingTheRunCommand()
    {
        var pace = new Pace();
        for (var step = 0; step < 30; step++)
        {
            pace.Step(Ahead, wantsToRun: true, Parameters, Frame);
        }

        Assert.Equal(Parameters.RunSpeed, pace.Speed);
        for (var step = 0; step < 60; step++)
        {
            Assert.Equal(Parameters.MoveSpeed, pace.Step(Ahead, wantsToRun: true, Parameters, Frame, readsMap: true), 3);
            Assert.Equal(Gait.Map, pace.Gait);
        }

        // Ripostala, si torna alla corsa senza salti.
        var before = Parameters.MoveSpeed;
        for (var step = 0; step < 30; step++)
        {
            var now = pace.Step(Ahead, wantsToRun: true, Parameters, Frame);
            Assert.InRange(now - before, 0f, 0.26f);
            before = now;
        }

        Assert.Equal(Parameters.RunSpeed, before);
    }
}
