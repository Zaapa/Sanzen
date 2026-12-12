using System.Numerics;
using Sanzen.Core.Rules.Characters;

namespace Sanzen.Core.Tests.Rules.Characters;

// T-067 (§7.6): dal punto sotto il mirino alla direzione del colpo, vista da chi colpisce. La camera sta di
// lato, quindi la sua direzione e quella del colpo non sono la stessa; sotto la distanza minima vale la camera.
public class AimTests
{
    private const float MinDistance = 1f;
    private const float Tolerance = 1e-4f;
    private static readonly AimDirection Camera = new(Yaw: 0.3f, Pitch: -0.2f);

    [Theory]
    [InlineData(0f, -5f, 0f)]
    [InlineData(-5f, 0f, 90f)]
    [InlineData(5f, 0f, -90f)]
    [InlineData(3f, -3f, -45f)]
    public void TheYaw_GoesFromTheCharacterToThePoint(float x, float z, float expectedDegrees)
    {
        var origin = new Vector3(2f, 0f, -7f);

        var aim = Aim.Towards(origin, origin + new Vector3(x, 0f, z), Camera, MinDistance);

        Assert.Equal(expectedDegrees * MathF.PI / 180f, aim.Yaw, Tolerance);
    }

    [Fact]
    public void TheHeightOfThePoint_ChangesThePitch_AndNotTheYaw()
    {
        var level = Aim.Towards(Vector3.Zero, new Vector3(0f, 0f, -4f), Camera, MinDistance);
        var above = Aim.Towards(Vector3.Zero, new Vector3(0f, 4f, -4f), Camera, MinDistance);
        var below = Aim.Towards(new Vector3(0f, 4f, 0f), new Vector3(0f, 0f, -4f), Camera, MinDistance);

        Assert.Equal(0f, level.Pitch, Tolerance);
        Assert.Equal(MathF.PI / 4f, above.Pitch, Tolerance);
        Assert.Equal(-MathF.PI / 4f, below.Pitch, Tolerance);
        Assert.Equal(level.Yaw, above.Yaw, Tolerance);
        Assert.Equal(level.Yaw, below.Yaw, Tolerance);
    }

    [Theory]
    [InlineData(0f, 0f, 0f)]
    [InlineData(0.99f, 0f, 0f)]
    [InlineData(0f, 30f, -0.5f)]
    public void APointNearerThanTheMinimum_OnTheGround_GivesTheDirectionOfTheCamera(float x, float y, float z)
    {
        Assert.Equal(Camera, Aim.Towards(Vector3.Zero, new Vector3(x, y, z), Camera, MinDistance));
    }

    [Fact]
    public void AtTheMinimumDistance_ThePointCounts()
    {
        var aim = Aim.Towards(Vector3.Zero, new Vector3(-1f, 0f, 0f), Camera, MinDistance);

        Assert.Equal(MathF.PI / 2f, aim.Yaw, Tolerance);
    }
}
