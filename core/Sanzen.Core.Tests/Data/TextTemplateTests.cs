using Sanzen.Core.Data.Localization;

namespace Sanzen.Core.Tests.Data;

/// <summary>
/// T-007: i marcatori di un testo tradotto (<c>{name}</c>, <c>{day}</c>…) si riempiono in un solo
/// passaggio: un valore scelto dalla persona (il nome di una partita, una cartella) compare così com'è,
/// anche se contiene a sua volta un marcatore.
/// </summary>
public class TextTemplateTests
{
    [Fact]
    public void Fill_ReplacesEachMarkerWithItsValue()
    {
        var text = TextTemplate.Fill("{name} · giorno {day}", new Dictionary<string, string> { ["name"] = "Valle", ["day"] = "3" });

        Assert.Equal("Valle · giorno 3", text);
    }

    [Fact]
    public void Fill_AValueThatLooksLikeAMarker_IsShownAsItIs()
    {
        var text = TextTemplate.Fill("{name} · giorno {day}", new Dictionary<string, string> { ["name"] = "{day} {name}", ["day"] = "3" });

        Assert.Equal("{day} {name} · giorno 3", text);
    }

    [Fact]
    public void Fill_APathWithAMarkerInside_IsShownAsItIs()
    {
        var text = TextTemplate.Fill(
            "File rotto: {file} ({reason})",
            new Dictionary<string, string> { ["file"] = "campaigns/r{reason}/campaign.json", ["reason"] = "Salvataggio non leggibile" });

        Assert.Equal("File rotto: campaigns/r{reason}/campaign.json (Salvataggio non leggibile)", text);
    }

    [Fact]
    public void Fill_AnUnknownMarkerOrALoneBrace_StaysInTheText()
    {
        var text = TextTemplate.Fill("{name} {other} { {", new Dictionary<string, string> { ["name"] = "Valle" });

        Assert.Equal("Valle {other} { {", text);
    }
}
