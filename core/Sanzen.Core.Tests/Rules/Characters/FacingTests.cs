using System.Numerics;
using Sanzen.Core.Rules.Characters;

namespace Sanzen.Core.Tests.Rules.Characters;

// T-004: il personaggio si gira verso il puntatore del mouse o verso la levetta destra.
// L'angolo è la rotazione attorno all'asse verticale, con lo sguardo a yaw 0 verso -Z (Godot).
public class FacingTests
{
    private const float Tolerance = 1e-4f;
    private static readonly float IsoYaw = MathF.PI / 4f;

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

    [Fact]
    public void TowardsPoint_LooksFromThePositionToThePointer()
    {
        var yaw = Facing.TowardsPoint(position: new Vector2(2f, 2f), target: new Vector2(2f, -3f), current: 1f);

        AssertSameAngle(0f, yaw);
    }

    [Fact]
    public void TowardsPoint_PointerOnTheCharacter_KeepsTheCurrentYaw()
    {
        Assert.Equal(0.5f, Facing.TowardsPoint(new Vector2(2f, 2f), new Vector2(2f, 2f), current: 0.5f));
    }

    [Fact]
    public void ForGamepad_LooksWhereTheRightStickPoints_RelativeToTheCamera()
    {
        // Levetta destra in alto: lontano dalla camera, cioè verso -X -Z, yaw 45°.
        var yaw = Facing.ForGamepad(aim: new Vector2(0f, -1f), move: new Vector2(1f, 0f), IsoYaw, current: 0f);

        AssertSameAngle(IsoYaw, yaw);
    }

    [Fact]
    public void ForGamepad_RightStickReleased_LooksWhereItMoves()
    {
        var yaw = Facing.ForGamepad(aim: Vector2.Zero, move: new Vector2(0f, -1f), IsoYaw, current: 0f);

        AssertSameAngle(IsoYaw, yaw);
    }

    [Fact]
    public void ForGamepad_BothSticksReleased_KeepsTheCurrentYaw()
    {
        Assert.Equal(2f, Facing.ForGamepad(Vector2.Zero, Vector2.Zero, IsoYaw, current: 2f));
    }

    private static void AssertSameAngle(float expected, float actual)
    {
        var difference = MathF.IEEERemainder(expected - actual, 2f * MathF.PI);
        Assert.Equal(0f, difference, Tolerance);
    }
}
