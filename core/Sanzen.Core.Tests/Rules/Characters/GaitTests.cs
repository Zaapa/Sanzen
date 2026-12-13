using System.Numerics;
using Sanzen.Core.Rules.Characters;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Rules.Characters;

/// <summary>SNZ-111: quando si corre, e come si passa dal passo alla corsa.</summary>
public sealed class GaitTests
{
    private const float Frame = 1f / 60f;
    private static readonly MovementParameters Parameters = TestMovement.Walking(5f);
    private static readonly Vector2 Ahead = new(0f, -1f);

    // Le otto direzioni della tastiera, e la levetta un po' indietro: di lato si corre, all'indietro no.
    [Theory]
    [InlineData(0f, -1f, Gait.Run)]
    [InlineData(1f, -1f, Gait.Run)]
    [InlineData(-1f, -1f, Gait.Run)]
    [InlineData(1f, 0f, Gait.Run)]
    [InlineData(-1f, 0f, Gait.Run)]
    [InlineData(-0.5f, 0.05f, Gait.Run)]
    [InlineData(0.5f, 0.2f, Gait.Walk)]
    [InlineData(1f, 1f, Gait.Walk)]
    [InlineData(-1f, 1f, Gait.Walk)]
    [InlineData(0f, 1f, Gait.Walk)]
    [InlineData(0f, 0f, Gait.Walk)]
    public void GaitOf_HoldingTheCommand_RunsAheadAndAside_NotBackwards(float x, float y, Gait expected)
    {
        var input = new Vector2(x, y);

        Assert.Equal(expected, Movement.GaitOf(input, wantsToRun: true, isStriking: false, Parameters));
        Assert.Equal(Gait.Walk, Movement.GaitOf(input, wantsToRun: false, isStriking: false, Parameters));
        Assert.Equal(Gait.Walk, Movement.GaitOf(input, wantsToRun: true, isStriking: true, Parameters));
    }

    [Fact]
    public void Step_HoldingAndReleasing_GoesFromWalkToRunAndBackWithoutJumps()
    {
        var pace = new Pace();
        var before = pace.Step(Ahead, false, Parameters, Frame);
        Assert.Equal(5f, before);
        foreach (var (wantsToRun, end) in new[] { (true, 8f), (false, 5f) })
        {
            for (var step = 0; step < 15; step++)
            {
                var now = pace.Step(Ahead, wantsToRun, Parameters, Frame);
                Assert.InRange(MathF.Abs(now - before), 0f, 0.26f);
                Assert.True(wantsToRun ? now >= before : now <= before);
                before = now;
            }

            Assert.Equal(end, before); // un quarto di secondo basta, e ci arriva al bit
        }
    }

    [Fact]
    public void Step_StandingStill_TheCommandDoesNothing()
    {
        var pace = new Pace();
        for (var step = 0; step < 60; step++)
        {
            Assert.Equal(5f, pace.Step(Vector2.Zero, true, Parameters, Frame));
        }

        // Chi poi parte comincia dal passo, non già di corsa.
        Assert.InRange(pace.Step(Ahead, true, Parameters, Frame), 5f, 5.26f);
    }

    [Fact]
    public void Strike_StopsTheRunForAsLongAsTheBlowLasts()
    {
        var pace = new Pace();
        for (var step = 0; step < 60; step++)
        {
            pace.Step(Ahead, true, Parameters, Frame);
        }

        pace.Strike(Parameters);
        var speeds = Enumerable.Range(0, 60).Select(_ => pace.Step(Ahead, true, Parameters, Frame)).ToArray();

        Assert.All(speeds[13..30], speed => Assert.Equal(5f, speed));
        Assert.True(speeds[33] > 5f, "finito il colpo, col comando ancora premuto, non si torna a correre");
        Assert.Equal(8f, speeds[^1]);
    }
}
