using Sanzen.Core.Net.Protocol;

namespace Sanzen.Core.Tests.Net;

/// <summary>SNZ-404: il piano da cui un client chiede di estrarsi viaggia come nome, e l'ospite legge solo un nome.</summary>
public class ExtractionAskTests
{
    [Theory]
    [InlineData("primo_dungeon/piano_1")]
    [InlineData("primo_dungeon/piano_10")]
    [InlineData("a")]
    public void AName_IsRead(string place) => Assert.Equal(place, ExtractionAsk.Read(place));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(" primo_dungeon/piano_1")]
    [InlineData("primo_dungeon/piano_1\n")]
    [InlineData("primo\u0000dungeon")]
    public void NotAName_IsNotRead(string? place) => Assert.Null(ExtractionAsk.Read(place));

    [Fact]
    public void ALoneSurrogate_IsNotRead() => Assert.Null(ExtractionAsk.Read("piano" + (char)0xD800));

    [Fact]
    public void ANameTooLong_IsNotRead()
    {
        Assert.NotNull(ExtractionAsk.Read(new string('a', ExtractionAsk.MostLength)));
        Assert.Null(ExtractionAsk.Read(new string('a', ExtractionAsk.MostLength + 1)));
    }
}
