using System.Numerics;
using Sanzen.Core.Rules.Characters;

namespace Sanzen.Core.Tests.Rules.Characters;

// T-004: verso dove guarda il personaggio.
// L'angolo è la rotazione attorno all'asse verticale, con lo sguardo a yaw 0 verso -Z (Godot).
public class FacingTests
{
    private const float Tolerance = 1e-4f;

    [Theory]
    [InlineData(0f, -1f, 0f)]
    [InlineData(-1f, 0f, 90f)]
    [InlineData(1f, 0f, -90f)]
    [InlineData(0f, 1f, 180f)]
    public void YawOf_ADirection_LooksAlongIt(float x, float z, float expectedDegrees)
    {
        var yaw = Facing.YawOf(new Vector2(x, z), current: 1f);

        AssertSameAngle(expectedDegrees * MathF.PI / 180f, yaw);
    }

    [Fact]
    public void YawOf_NoDirection_KeepsTheCurrentYaw()
    {
        Assert.Equal(1.25f, Facing.YawOf(Vector2.Zero, current: 1.25f));
    }

    private static void AssertSameAngle(float expected, float actual)
    {
        var difference = MathF.IEEERemainder(expected - actual, 2f * MathF.PI);
        Assert.Equal(0f, difference, Tolerance);
    }
}
