using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Data.Validation;
using Sanzen.Core.Tests.Support;
using static Sanzen.Core.Tests.Rules.Trade.TradeTestContent;

namespace Sanzen.Core.Tests.Rules.Trade;

// SNZ-31: mercanti, cataloghi, ciò che ognuno compra, soglie e premi stanno in mercanti.json; i prezzi in oggetti.json (E-3). Un dato
// che non torna ferma l'avvio col suo campo, come gli altri file.
public class MerchantDataTests
{
    [Fact]
    public void TheMerchantsOfTheFile_HaveTheirCatalogs_ThresholdsAndRewards()
    {
        var smith = Content.Merchants.Get(Smith);

        Assert.Equal(Coin, smith.Currency);
        Assert.Equal([Sword, Armor], smith.Stock);
        Assert.Equal([ItemKind.Weapon, ItemKind.Armor], smith.Buys.Kinds);
        Assert.Equal([Ore], smith.Buys.Items);
        Assert.Equal(50, smith.PayPercent);
        Assert.Equal(2, smith.ReputationPerItem);
        Assert.Equal([10, 30], smith.Ranks.Select(rank => rank.Reputation));
        Assert.Equal([10, 20], smith.Ranks.Select(rank => rank.PayPercent));
        Assert.Equal([Helmet], smith.Ranks[0].Stock);
        Assert.Equal(40, Content.Items.Get(Sword).Price);
        Assert.Equal(0, Content.Items.Get(Coin).Price);
    }

    [Fact]
    public void AMerchantWithOnlyItsId_StillLoads_AndTradesNothing()
    {
        var content = Load("""{ "entries": [ { "id": "test_peddler" } ] }""");

        var peddler = content.Merchants.Get(new MerchantId("test_peddler"));
        Assert.Null(peddler.Currency);
        Assert.Empty(peddler.Stock);
        Assert.Empty(peddler.Ranks);
    }

    [Theory]
    [InlineData("""{ "id": "test_m", "stock": ["test_sword"], "payPercent": 50 }""", "currency", ContentErrorCodes.MissingField)]
    [InlineData("""{ "id": "test_m", "currency": "test_gold", "stock": ["test_sword"] }""", "currency", ContentErrorCodes.UnknownReference)]
    [InlineData("""{ "id": "test_m", "currency": "test_coin", "stock": ["test_coin"] }""", "stock[0]", ContentErrorCodes.InvalidValue)]
    [InlineData("""{ "id": "test_m", "currency": "test_coin", "stock": ["test_sword", "test_sword"] }""", "stock[1]", ContentErrorCodes.InvalidValue)]
    [InlineData("""{ "id": "test_m", "currency": "test_coin", "stock": ["test_nothing"] }""", "stock[0]", ContentErrorCodes.UnknownReference)]
    [InlineData("""{ "id": "test_m", "currency": "test_coin", "payPercent": 50, "buys": { "items": ["test_coin"] } }""", "buys.items[0]", ContentErrorCodes.InvalidValue)]
    [InlineData("""{ "id": "test_m", "currency": "test_coin", "payPercent": 50, "buys": { "kinds": ["potion", "potion"] } }""", "buys.kinds", ContentErrorCodes.InvalidValue)]
    [InlineData("""{ "id": "test_m", "currency": "test_coin", "buys": { "items": ["test_ore"] } }""", "payPercent", ContentErrorCodes.OutOfRange)]
    [InlineData("""{ "id": "test_m", "currency": "test_coin", "payPercent": 101, "buys": { "items": ["test_ore"] } }""", "payPercent", ContentErrorCodes.OutOfRange)]
    [InlineData("""{ "id": "test_m", "currency": "test_coin", "reputationPerItem": -1 }""", "reputationPerItem", ContentErrorCodes.OutOfRange)]
    [InlineData("""{ "id": "test_m", "currency": "test_coin", "payPercent": 50, "buys": { "items": ["test_ore"] }, "ranks": [ { "reputation": 0, "payPercent": 10 } ] }""", "ranks[0].reputation", ContentErrorCodes.OutOfRange)]
    [InlineData("""{ "id": "test_m", "currency": "test_coin", "payPercent": 50, "buys": { "items": ["test_ore"] }, "ranks": [ { "reputation": 9, "payPercent": 10 }, { "reputation": 9, "payPercent": 10 } ] }""", "ranks[1].reputation", ContentErrorCodes.InvalidValue)]
    [InlineData("""{ "id": "test_m", "currency": "test_coin", "payPercent": 50, "buys": { "items": ["test_ore"] }, "ranks": [ { "reputation": 9 } ] }""", "ranks[0]", ContentErrorCodes.InvalidValue)]
    [InlineData("""{ "id": "test_m", "currency": "test_coin", "payPercent": 80, "buys": { "items": ["test_ore"] }, "ranks": [ { "reputation": 9, "payPercent": 30 } ] }""", "ranks[0].payPercent", ContentErrorCodes.OutOfRange)]
    [InlineData("""{ "id": "test_m", "currency": "test_coin", "stock": ["test_sword"], "ranks": [ { "reputation": 9, "stock": ["test_sword"] } ] }""", "ranks[0].stock[0]", ContentErrorCodes.InvalidValue)]
    public void AMerchantThatDoesNotAddUp_IsAnErrorOfItsField(string merchant, string field, string code)
    {
        var result = TryLoad($$"""{ "entries": [ {{merchant}} ] }""");

        Assert.False(result.IsSuccess);
        Assert.Contains(result.Errors, error => error is ContentError { File: "mercanti.json" } found && found.Field == field && found.Code == code);
    }

    [Fact]
    public void AnItemThatIsSoldOrBought_HasAPrice()
    {
        const string items = """
            { "entries": [
              { "id": "test_coin", "kind": "resource", "maxStack": 999 },
              { "id": "test_ore", "kind": "resource", "maxStack": 10 },
              { "id": "test_sword", "kind": "weapon", "slot": "weapon", "price": -1 }
            ] }
            """;

        var result = TryLoad("""{ "entries": [ { "id": "test_m", "currency": "test_coin", "payPercent": 50, "buys": { "items": ["test_ore"] } } ] }""", items);

        Assert.False(result.IsSuccess);
        Assert.Contains(result.Errors, error => error is ContentError { File: "mercanti.json", Field: "buys.items[0]", Code: ContentErrorCodes.InvalidValue });
        Assert.Contains(result.Errors, error => error is ContentError { File: "oggetti.json", Field: "price", Code: ContentErrorCodes.OutOfRange });
    }

    [Fact]
    public void TheRealMerchants_BuyAndSellWhatTheCardSays()
    {
        var content = ContentLoader.Load(new DirectoryContentSource(RepositoryPaths.GameData)).Value;
        var smith = content.Merchants.Get(new MerchantId("blacksmith"));
        var herbalist = content.Merchants.Get(new MerchantId("herbalist"));

        Assert.Equal([ItemKind.Weapon, ItemKind.Armor], smith.Buys.Kinds);
        Assert.Contains(new ItemId("iron_ore"), smith.Buys.Items);
        Assert.Equal([ItemKind.Potion], herbalist.Buys.Kinds);
        Assert.Contains(new ItemId("healing_herb"), herbalist.Buys.Items);
        Assert.All(smith.Stock, item => Assert.True(content.Items.Get(item).IsEquipment));
        Assert.Contains(herbalist.Stock, item => content.Items.Get(item).Heal > 0);
        Assert.All(herbalist.Stock, item => Assert.Equal(ItemKind.Potion, content.Items.Get(item).Kind));
        Assert.NotEmpty(smith.Ranks);
        Assert.NotEmpty(herbalist.Ranks);
    }
}
