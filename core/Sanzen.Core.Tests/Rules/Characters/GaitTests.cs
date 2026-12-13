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

    // Di lato contro un muro: dove si va lo decide il muro. Verso −Z a sguardo zero; gradi positivi a sinistra.
    [Theory]
    [InlineData(0f, 0f, 8f)]
    [InlineData(0f, 99f, 8f)]
    [InlineData(0f, -99f, 8f)]
    [InlineData(0f, 135f, 5f)]
    [InlineData(0f, -165f, 5f)]
    [InlineData(70f, 170f, 8f)]
    [InlineData(70f, -100f, 5f)]
    [InlineData(-70f, -220f, 5f)]
    public void Moved_SlidingBackwardsAlongAWall_Walks(float look, float way, float expected)
    {
        var pace = new Pace();
        var (yaw, gone) = (look * MathF.PI / 180f, way * MathF.PI / 180f);
        var speed = 0f;
        for (var step = 0; step < 60; step++)
        {
            speed = pace.Step(new Vector2(-1f, 0f), true, Parameters, Frame);
            pace.Moved(new Vector2(-MathF.Sin(gone), -MathF.Cos(gone)) * (speed * Frame), yaw, Parameters);
        }

        Assert.Equal(expected, speed);

        // Finito il muro si riprende; e chi è fermo contro un muro non va da nessuna parte.
        pace.Moved(Vector2.Zero, yaw, Parameters);
        Assert.True(pace.Step(new Vector2(-1f, 0f), true, Parameters, Frame) > expected - 0.001f);
        Assert.Equal(Gait.Run, pace.Gait);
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
