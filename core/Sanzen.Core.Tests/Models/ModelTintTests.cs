using Sanzen.Core.Models;

namespace Sanzen.Core.Tests.Models;

/// <summary>La tinta della specie: una mappa di colori esatti sui pixel di una texture (T-065).</summary>
public sealed class ModelTintTests
{
    private const string Clay = "#cb9989", Dark = "#bf9081", Green = "#789550";

    [Fact]
    public void Apply_ReplacesOnlyTheExactColors()
    {
        // Il secondo pixel è argilla con un solo punto di differenza nel blu.
        byte[] pixels = [0xcb, 0x99, 0x89, 255, 0xcb, 0x99, 0x8a, 255];

        Assert.True(Tint((Clay, Green)).Apply(pixels));

        Assert.Equal([0x78, 0x95, 0x50, 255, 0xcb, 0x99, 0x8a, 255], pixels);
    }

    [Fact]
    public void Apply_TwoColorsThatSwap_AreNotReplacedTwice()
    {
        byte[] pixels = [0xcb, 0x99, 0x89, 255, 0xbf, 0x90, 0x81, 255];

        Assert.True(Tint((Clay, Dark), (Dark, Clay)).Apply(pixels));

        Assert.Equal([0xbf, 0x90, 0x81, 255, 0xcb, 0x99, 0x89, 255], pixels);
    }

    [Fact]
    public void TransparentPixel_IsNotReplacedAndDoesNotCount()
    {
        byte[] pixels = [0xcb, 0x99, 0x89, 0];
        var tint = Tint((Clay, Green));

        Assert.Equal([Clay], tint.Missing([pixels]));
        Assert.False(tint.Apply(pixels));
        Assert.Equal([0xcb, 0x99, 0x89, 0], pixels);
    }

    [Fact]
    public void Missing_NamesTheColorsThatNoTextureHas()
    {
        var tint = Tint((Clay, Green), (Dark, Green), ("#000001", Green));

        Assert.Equal(["#000001"], tint.Missing([[0xcb, 0x99, 0x89, 255], [0xbf, 0x90, 0x81, 255]]));
    }

    [Theory]
    [InlineData("cb9989", Green, "cb9989")]
    [InlineData("#CB9989", Green, "#CB9989")]
    [InlineData(Clay, "verde", "verde")]
    public void Read_ColorThatIsNotHex_IsAnErrorThatNamesIt(string from, string to, string named)
    {
        var read = ModelTint.Read("goblin.tscn", [KeyValuePair.Create(from, to)]);

        var error = Assert.Single(read.Errors);
        Assert.Contains($"«{named}»", error.ToString(), StringComparison.Ordinal);
        Assert.StartsWith("goblin.tscn: ", error.ToString(), StringComparison.Ordinal);
    }

    private static ModelTint Tint(params (string From, string To)[] colors) =>
        ModelTint.Read("prova.tscn", colors.Select(color => KeyValuePair.Create(color.From, color.To))).Value;
}
