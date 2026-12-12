using System.Numerics;
using Sanzen.Core.Rules.Characters;
using Sanzen.Core.Rules.Combat;

namespace Sanzen.Core.Tests.Rules.Combat;

// T-018: l'attacco base colpisce nella direzione in cui guarda il personaggio; lo sguardo è quello di Facing.
public class MeleeArcTests
{
    [Theory]
    [InlineData(0f, -1f, true)]
    [InlineData(0.7f, -1f, true)]
    [InlineData(1.1f, -1f, false)]
    [InlineData(1f, 0f, false)]
    [InlineData(0f, 1f, false)]
    public void IsWithinArc_LooksWhereTheCharacterFaces(float x, float z, bool inside)
    {
        var origin = new Vector2(3, 4);
        var facingMinusZ = Facing.YawOf(new Vector2(0, -1), 0);

        Assert.Equal(inside, MeleeArc.IsWithinArc(origin, facingMinusZ, origin + new Vector2(x, z), 90));
    }

    [Fact]
    public void IsWithinArc_FollowsTheYawOfFacing()
    {
        var origin = Vector2.Zero;
        var facingPlusX = Facing.YawOf(new Vector2(1, 0), 0);

        Assert.True(MeleeArc.IsWithinArc(origin, facingPlusX, new Vector2(1, 0.2f), 60));
        Assert.False(MeleeArc.IsWithinArc(origin, facingPlusX, new Vector2(-1, 0), 60));
        Assert.True(MeleeArc.IsWithinArc(origin, facingPlusX, new Vector2(-1, 0), 360));
        Assert.True(MeleeArc.IsWithinArc(origin, facingPlusX, origin, 10));
    }
}
