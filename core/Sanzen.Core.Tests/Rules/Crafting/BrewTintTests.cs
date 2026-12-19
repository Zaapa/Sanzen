using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Rules.Crafting;

namespace Sanzen.Core.Tests.Rules.Crafting;

/// <summary>
/// SNZ-284: il liquido del calderone, le bolle, le gocce limpide e il liquido della boccetta sono dipinti coi quattro toni «tinta» (ELENCO,
/// SNZ-285), e il gioco li cambia col colore dello stadio come fa coi vestiti: il più chiaro diventa il colore, gli altri lo scuriscono come
/// sono più scuri del più chiaro.
/// </summary>
public class BrewTintTests
{
    [Fact]
    public void TheLightestTintTone_BecomesTheColor_AndTheOthersDarkenItAsMuchAsTheyAreDarker()
    {
        var tones = BrewTint.Of("#e85020").ToDictionary(pair => pair.Key, pair => pair.Value);

        Assert.Equal(DyeDef.ClothKeys, tones.Keys);
        Assert.Equal("#e85020", tones["#e8e8ec"]);
        // #d2 / #e8 = 0,905: 232 → 210, 80 → 72, 32 → 29; #a0 / #e8 = 0,690: 232 → 160, 80 → 55, 32 → 22.
        Assert.Equal("#d2481d", tones["#d2d2d8"]);
        Assert.Equal("#a03716", tones["#a0a0aa"]);
    }

    [Theory]
    [InlineData("#ffffff", "#a0a0aa", "#b0b0b0")]
    [InlineData("#000000", "#babac2", "#000000")]
    public void EveryTone_IsTheColorScaled(string color, string key, string tone)
    {
        Assert.Equal(tone, BrewTint.Of(color).Single(pair => pair.Key == key).Value);
    }
}
