using System.Numerics;
using Sanzen.Core.Levels;

namespace Sanzen.Core.Tests.Levels;

/// <summary>
/// SNZ-377 (la persona, 18/12: «non facciamo moonwalking»): fra due postazioni del lavoro a mano il corpo cammina davvero. Si gira verso
/// la strada, la percorre alla velocità di chi cammina rivolto dove va, e arrivato si gira verso il pezzo; mai una scivolata a corpo fermo.
/// </summary>
public class StationWalkTests
{
    private const float Speed = 5f;
    private const float Turn = 2f * MathF.PI;
    private const double Frame = 1.0 / 60.0;

    // Una strada a L: 3 m verso +X, poi 2 m verso +Z.
    private static readonly Vector3[] Bend = [new(0f, 0f, 0f), new(3f, 0f, 0f), new(3f, 0f, 2f)];

    [Fact]
    public void WalkingTheBody_FacesWhereItGoes_AndNeverGoesFasterThanAWalk()
    {
        // Parte girato verso −Z, arriva girato verso +X.
        var walk = new StationWalk(Bend, 0f, -MathF.PI / 2f, Speed, Turn, 0.0);
        var moved = 0;
        var (last, _) = walk.At(0);
        for (var at = Frame; at <= walk.Seconds; at += Frame)
        {
            var (here, yaw) = walk.At(at);
            var step = here - last;
            last = here;
            var length = new Vector2(step.X, step.Z).Length();
            Assert.True(length <= (Speed * Frame) + 1e-4f, $"a {at:0.000} s un passo di {length:0.000} m");
            if (length < 1e-4f)
            {
                continue;
            }

            moved++;
            var facing = new Vector2(-MathF.Sin(yaw), -MathF.Cos(yaw));
            var going = new Vector2(step.X, step.Z) / length;
            // Dritto verso dove va; attorno allo spigolo della L al più a metà del giro (45°).
            Assert.True(Vector2.Dot(facing, going) >= MathF.Cos(MathF.PI / 4f) - 1e-3f, $"a {at:0.000} s guarda ({facing.X:0.00}; {facing.Y:0.00}) e va ({going.X:0.00}; {going.Y:0.00})");
        }

        Assert.True(moved > 10);
        Assert.Equal(5f, walk.Length, 3);
    }

    [Fact]
    public void FirstItTurnsOnTheSpot_ThenWalks_ThenTurnsToThePiece_WithoutJumps()
    {
        // Parte girato verso +Z (giro π), e la strada va verso +X (giro −π/2).
        var walk = new StationWalk(Bend, MathF.PI, MathF.PI / 2f, Speed, Turn, 0.0);

        var (start, startYaw) = walk.At(0);
        Assert.Equal(Bend[0], start);
        Assert.Equal(MathF.PI, MathF.Abs(startYaw), 3);
        var turning = walk.At(0.05);
        Assert.Equal(Bend[0], turning.At);

        var (end, endYaw) = walk.At(walk.Seconds);
        Assert.Equal(Bend[^1], end);
        Assert.Equal(MathF.PI / 2f, endYaw, 3);
        Assert.True(walk.ArrivedSeconds < walk.Seconds);
        Assert.Equal(Bend[^1], walk.At(walk.ArrivedSeconds + 0.01).At);

        // Il giro non salta mai: fra due fotogrammi al più la svolta, o quella dello spigolo.
        var (_, before) = walk.At(0);
        for (var at = Frame; at <= walk.Seconds + Frame; at += Frame)
        {
            var (_, yaw) = walk.At(at);
            var turned = MathF.Abs(MathF.IEEERemainder(yaw - before, MathF.Tau));
            Assert.True(turned <= (MathF.PI / 2f / (2f * 0.4f / Speed) * (float)Frame) + 1e-3f, $"a {at:0.000} s un giro di {turned:0.000} rad");
            before = yaw;
        }
    }

    [Fact]
    public void AShortWalk_LastsAtLeastTheLeastSeconds_StillAtTheEnd()
    {
        Vector3[] near = [new(0f, 0f, 0f), new(0.5f, 0f, 0f)];
        var walk = new StationWalk(near, -MathF.PI / 2f, -MathF.PI / 2f, Speed, Turn, 1.0);

        Assert.Equal(1.0, walk.Seconds, 6);
        Assert.Equal(0.1, walk.ArrivedSeconds, 4);
        Assert.Equal(near[1], walk.At(0.5).At);
    }

    [Fact]
    public void WithNowhereToGo_ItOnlyTurns()
    {
        var walk = new StationWalk([new Vector3(1f, 0f, 1f)], 0f, MathF.PI / 2f, Speed, Turn, 0.0);

        Assert.Equal(0.25, walk.Seconds, 4);
        Assert.Equal((new Vector3(1f, 0f, 1f), 0f), walk.At(0));
        Assert.Equal(MathF.PI / 4f, walk.At(0.125).Yaw, 3);
        Assert.Equal(new Vector3(1f, 0f, 1f), walk.At(0.125).At);
    }

    [Fact]
    public void TheYaw_IsTheOneOfGodot()
    {
        Assert.Equal(0f, StationWalk.YawOf(new Vector3(0f, 0f, -1f)), 5);
        Assert.Equal(MathF.PI / 2f, StationWalk.YawOf(new Vector3(-1f, 0f, 0f)), 5);
        Assert.Equal(-MathF.PI / 2f, StationWalk.YawOf(new Vector3(1f, 0f, 0f)), 5);
    }
}
