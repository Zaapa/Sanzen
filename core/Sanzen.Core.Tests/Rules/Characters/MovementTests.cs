using System.Numerics;
using Sanzen.Core.Rules.Characters;

namespace Sanzen.Core.Tests.Rules.Characters;

// T-004: il movimento in 8 direzioni, alla velocità del parametro, relativo alla camera isometrica.
public class MovementTests
{
    private const float Speed = 5f;
    private const float Tolerance = 1e-4f;
    private static readonly float IsoYaw = MathF.PI / 4f;
    private static readonly float Diagonal = MathF.Sqrt(0.5f);

    [Fact]
    public void Velocity_WithoutInput_IsZero()
    {
        Assert.Equal(Vector2.Zero, Movement.Velocity(Vector2.Zero, IsoYaw, Speed));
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
        var velocity = Movement.Velocity(new Vector2(x, y), IsoYaw, Speed);

        Assert.Equal(Speed, velocity.Length(), Tolerance);
    }

    [Fact]
    public void Velocity_WithAPartialStick_StillHasTheParameterSpeed()
    {
        var velocity = Movement.Velocity(new Vector2(0.3f, 0f), IsoYaw, Speed);

        Assert.Equal(Speed, velocity.Length(), Tolerance);
    }

    [Fact]
    public void Velocity_WithCameraYawZero_UpOnScreenIsWorldMinusZ()
    {
        var velocity = Movement.Velocity(new Vector2(0f, -1f), 0f, Speed);

        AssertClose(new Vector2(0f, -Speed), velocity);
    }

    [Fact]
    public void Velocity_WithTheIsometricCamera_UpOnScreenGoesAwayFromTheCamera()
    {
        // Camera di ARCHITETTURA §7.3: yaw 45°, guarda verso -X -Z.
        var velocity = Movement.Velocity(new Vector2(0f, -1f), IsoYaw, Speed);

        AssertClose(new Vector2(-Diagonal, -Diagonal) * Speed, velocity);
    }

    [Fact]
    public void Velocity_WithTheIsometricCamera_RightOnScreenIsTheCameraRight()
    {
        var velocity = Movement.Velocity(new Vector2(1f, 0f), IsoYaw, Speed);

        AssertClose(new Vector2(Diagonal, -Diagonal) * Speed, velocity);
    }

    [Fact]
    public void ScreenToWorld_KeepsTheLengthOfTheInput()
    {
        var world = Movement.ScreenToWorld(new Vector2(0.3f, 0.4f), IsoYaw);

        Assert.Equal(0.5f, world.Length(), Tolerance);
    }

    private static void AssertClose(Vector2 expected, Vector2 actual)
    {
        Assert.Equal(expected.X, actual.X, Tolerance);
        Assert.Equal(expected.Y, actual.Y, Tolerance);
    }
}
