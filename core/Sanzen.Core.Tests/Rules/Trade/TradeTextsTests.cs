using System.Reflection;
using Sanzen.Core.Data.Localization;
using Sanzen.Core.Rules.Trade;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Rules.Trade;

// SNZ-31: gli esiti della compravendita e l'avviso della soglia hanno il loro testo, in tutte e due le lingue; comprare senza monete
// sufficienti dice «Monete insufficienti».
public class TradeTextsTests
{
    private static readonly TranslationTable Table = TranslationTable.Parse(
        File.ReadAllText(Path.Combine(RepositoryPaths.Root, "gioco", "testi", "testi.csv"))).Value;

    public static TheoryData<string> Keys()
    {
        var keys = new TheoryData<string> { "trade.rank_reached" };
        foreach (var field in typeof(TradeErrorCodes).GetFields(BindingFlags.Public | BindingFlags.Static))
        {
            keys.Add($"error.{field.GetRawConstantValue()}");
        }

        return keys;
    }

    [Theory]
    [MemberData(nameof(Keys))]
    public void EveryTradeText_IsInBothLanguages(string key)
    {
        foreach (var language in Languages.Supported)
        {
            Assert.True(Table.Has(key, language), $"{key} ({language})");
        }
    }

    [Fact]
    public void BuyingWithoutEnoughCoins_SaysMoneteInsufficienti()
    {
        Assert.Equal("Monete insufficienti", Table.Translate($"error.{TradeErrorCodes.NotEnoughCoins}", "it"));
    }
}
