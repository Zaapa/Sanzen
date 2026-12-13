using System.Numerics;
using Sanzen.Core.Rules.Characters;

namespace Sanzen.Core.Tests.Rules.Characters;

// T-004: il movimento in 8 direzioni, alla velocità del parametro, relativo alla camera.
public class MovementTests
{
    private const float Speed = 5f;
    private const float Tolerance = 1e-4f;
    private static readonly float CameraYaw = MathF.PI / 4f;
    private static readonly float Diagonal = MathF.Sqrt(0.5f);

    [Fact]
    public void Velocity_WithoutInput_IsZero()
    {
        Assert.Equal(Vector2.Zero, Movement.Velocity(Vector2.Zero, CameraYaw, Speed));
    }

    [Theory]
    [InlineData(0f, -1f)]
    [InlineData(1f, -1f)]
    [InlineData(1f, 0f)]
    [InlineData(1f, 1f)]
    [InlineData(0f, 1f)]
    [InlineData(-1f, 1f)]
    [InlineData(-1f, 0f)]
    [InlineData(-1f, -1f)]
    public void Velocity_InEachOfTheEightDirections_HasTheParameterSpeed(float x, float y)
    {
        var velocity = Movement.Velocity(new Vector2(x, y), CameraYaw, Speed);

        Assert.Equal(Speed, velocity.Length(), Tolerance);
    }

    [Fact]
    public void Velocity_WithAPartialStick_StillHasTheParameterSpeed()
    {
        var velocity = Movement.Velocity(new Vector2(0.3f, 0f), CameraYaw, Speed);

        Assert.Equal(Speed, velocity.Length(), Tolerance);
    }

    [Fact]
    public void Velocity_WithCameraYawZero_UpOnScreenIsWorldMinusZ()
    {
        var velocity = Movement.Velocity(new Vector2(0f, -1f), 0f, Speed);

        AssertClose(new Vector2(0f, -Speed), velocity);
    }

    [Fact]
    public void Velocity_WithTheCameraTurned_UpOnScreenGoesAwayFromTheCamera()
    {
        // La camera girata di 45° guarda verso -X -Z.
        var velocity = Movement.Velocity(new Vector2(0f, -1f), CameraYaw, Speed);

        AssertClose(new Vector2(-Diagonal, -Diagonal) * Speed, velocity);
    }

    [Fact]
    public void Velocity_WithTheCameraTurned_RightOnScreenIsTheCameraRight()
    {
        var velocity = Movement.Velocity(new Vector2(1f, 0f), CameraYaw, Speed);

        AssertClose(new Vector2(Diagonal, -Diagonal) * Speed, velocity);
    }

    [Fact]
    public void ScreenToWorld_KeepsTheLengthOfTheInput()
    {
        var world = Movement.ScreenToWorld(new Vector2(0.3f, 0.4f), CameraYaw);

        Assert.Equal(0.5f, world.Length(), Tolerance);
    }

    // SNZ-110: si cade sempre più in fretta, fino a un massimo; a terra no, e in su mai.
    [Fact]
    public void FallVelocity_GrowsWithGravityUpToTheLimit_AndNeverGoesUp()
    {
        var parameters = new MovementParameters(Speed, Gravity: 15f, MaxFallSpeed: 20f, MaxSlopeDegrees: 45f);

        Assert.Equal(0f, Movement.FallVelocity(-8f, onGround: true, parameters, 0.1f));
        Assert.Equal(-1.5f, Movement.FallVelocity(0f, onGround: false, parameters, 0.1f), Tolerance);
        Assert.Equal(-1.5f, Movement.FallVelocity(6f, onGround: false, parameters, 0.1f), Tolerance);
        Assert.Equal(-20f, Movement.FallVelocity(-19.5f, onGround: false, parameters, 0.1f), Tolerance);
    }

    // Scendendo la pendenza massima il pavimento si trova ancora, a ogni velocità.
    [Theory]
    [InlineData(5f)]
    [InlineData(16f)]
    public void GroundSnap_ReachesTheFloorOfTheSteepestSlope(float speed)
    {
        var parameters = new MovementParameters(speed, Gravity: 15f, MaxFallSpeed: 20f, MaxSlopeDegrees: 45f);

        Assert.InRange(Movement.GroundSnap(speed, parameters, 1f / 60), (speed / 60) + 0.05f, (speed / 60) + 0.2f);
    }

    private static void AssertClose(Vector2 expected, Vector2 actual)
    {
        Assert.Equal(expected.X, actual.X, Tolerance);
        Assert.Equal(expected.Y, actual.Y, Tolerance);
    }
}
