using Sanzen.Core.Rules.Death;

namespace Sanzen.Core.Tests.Rules.Death;

/// <summary>SNZ-114: chi cade sotto il luogo di più della soglia dei parametri è nel vuoto.</summary>
public class VoidsTests
{
    [Theory]
    [InlineData(-30.1f, 30f, true)]
    [InlineData(-300f, 30f, true)]
    [InlineData(-30f, 30f, false)]
    [InlineData(-5f, 30f, false)]
    [InlineData(0f, 30f, false)]
    [InlineData(12f, 30f, false)]
    public void IsLost_OnlyBelowTheDepth(float y, float depth, bool expected) => Assert.Equal(expected, Voids.IsLost(y, depth));

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(float.NegativeInfinity)]
    public void IsLost_ANumberThatIsNotOne_IsNotAFall(float y) => Assert.False(Voids.IsLost(y, 30f));
}
