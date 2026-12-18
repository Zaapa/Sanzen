using Sanzen.Core.Common;
using Sanzen.Core.Update;

namespace Sanzen.Core.Tests.Update;

// ARCHITETTURA §12.2 (M-2, G-7): tre interi da 0 a 9999 senza zeri in testa, confrontati come numeri.
public class GameVersionNumberTests
{
    [Theory]
    [InlineData("0.1.0", 0, 1, 0)]
    [InlineData("0.10.0", 0, 10, 0)]
    [InlineData("1.0.7", 1, 0, 7)]
    [InlineData("9999.9999.9999", 9999, 9999, 9999)]
    public void TryParse_TheForm_GivesTheParts(string text, int major, int minor, int patch)
    {
        Assert.True(GameVersionNumber.TryParse(text, out var version));

        Assert.Equal((major, minor, patch), (version.Major, version.Minor, version.Patch));
        Assert.Equal(text, version.ToString());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("1.2")]
    [InlineData("1.2.3.4")]
    [InlineData("v1.2.3")]
    [InlineData(" 1.2.3")]
    [InlineData("1.2.3 ")]
    [InlineData("1.2.3\n")]
    [InlineData("01.2.3")]
    [InlineData("1.02.3")]
    [InlineData("1.2.00")]
    [InlineData("1.2.3-beta")]
    [InlineData("10000.0.0")]
    [InlineData("1..3")]
    [InlineData(".1.2")]
    [InlineData("+1.2.3")]
    [InlineData("-1.2.3")]
    [InlineData("١.2.3")]
    [InlineData("1.2.3/../../x")]
    [InlineData("99999999999.0.0")]
    public void TryParse_AnythingElse_IsRefused(string? text)
    {
        Assert.False(GameVersionNumber.TryParse(text, out _));
    }

    [Theory]
    [InlineData("0.10.0", "0.9.0")]
    [InlineData("1.0.0", "0.9999.9999")]
    [InlineData("0.2.0", "0.1.9")]
    [InlineData("0.1.10", "0.1.2")]
    public void Compare_IsPartByPartAsNumbers(string higher, string lower)
    {
        var high = Parse(higher);
        var low = Parse(lower);

        Assert.True(high > low);
        Assert.True(low < high);
        Assert.True(high.CompareTo(low) > 0);
        Assert.NotEqual(high, low);
    }

    [Fact]
    public void SameText_IsTheSameVersion()
    {
        Assert.Equal(Parse("0.2.0"), Parse("0.2.0"));
        Assert.Equal(0, Parse("0.2.0").CompareTo(Parse("0.2.0")));
    }

    [Fact]
    public void ReleaseTag_IsVPlusTheVersion()
    {
        Assert.Equal("v0.10.0", Parse("0.10.0").ReleaseTag);
    }

    [Fact]
    public void CurrentGameVersion_HasTheForm()
    {
        Assert.True(GameVersionNumber.TryParse(GameVersion.Current, out _), GameVersion.Current);
    }

    private static GameVersionNumber Parse(string text)
    {
        Assert.True(GameVersionNumber.TryParse(text, out var version), text);
        return version;
    }
}
