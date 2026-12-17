using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Events;
using Sanzen.Core.Rules.Inventory;
using Sanzen.Core.Rules.Trade;
using Sanzen.Core.Tests.Rules.Inventory;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Rules.Trade;

/// <summary>
/// I mercanti e gli oggetti di prova della compravendita (SNZ-31), letti dal disco come nel gioco: un fabbro che compra il minerale, le
/// armi e le armature, e un erborista che compra l'erba e le pozioni; ognuno con le sue soglie di reputazione. Le monete sono
/// <c>test_coin</c>, l'inventario una griglia di quattro celle in una riga.
/// </summary>
internal static class TradeTestContent
{
    public static readonly MerchantId Smith = new("test_smith");
    public static readonly MerchantId Herbalist = new("test_herbalist");
    public static readonly ItemId Coin = new("test_coin");
    public static readonly ItemId Ore = new("test_ore");
    public static readonly ItemId Herb = new("test_herb");
    public static readonly ItemId Potion = new("test_potion");
    public static readonly ItemId BigPotion = new("test_big_potion");
    public static readonly ItemId Sword = new("test_sword");
    public static readonly ItemId Armor = new("test_armor");
    public static readonly ItemId Helmet = new("test_helmet");
    public static readonly ItemId Trinket = new("test_trinket");

    public static ContentDb Content { get; } = Load(MerchantsJson);

    public const string ItemsJson = """
        { "entries": [
          { "id": "test_coin", "kind": "resource", "maxStack": 999 },
          { "id": "test_ore", "kind": "resource", "maxStack": 10, "price": 4 },
          { "id": "test_herb", "kind": "resource", "maxStack": 10, "price": 3 },
          { "id": "test_potion", "kind": "potion", "maxStack": 10, "heal": 30, "price": 12 },
          { "id": "test_big_potion", "kind": "potion", "maxStack": 10, "heal": 60, "price": 30 },
          { "id": "test_sword", "kind": "weapon", "slot": "weapon", "damage": 6, "price": 40 },
          { "id": "test_armor", "kind": "armor", "slot": "chest", "damageReduction": 2, "price": 35 },
          { "id": "test_helmet", "kind": "armor", "slot": "head", "damageReduction": 3, "price": 45 },
          { "id": "test_trinket", "kind": "product", "maxStack": 10, "price": 9 }
        ] }
        """;

    public const string MerchantsJson = """
        { "entries": [
          { "id": "test_smith", "currency": "test_coin", "payPercent": 50, "reputationPerItem": 2,
            "buys": { "kinds": ["weapon", "armor"], "items": ["test_ore"] },
            "stock": ["test_sword", "test_armor"],
            "ranks": [
              { "reputation": 10, "payPercent": 10, "stock": ["test_helmet"] },
              { "reputation": 30, "payPercent": 20 }
            ] },
          { "id": "test_herbalist", "currency": "test_coin", "payPercent": 50, "reputationPerItem": 1,
            "buys": { "kinds": ["potion"], "items": ["test_herb"] },
            "stock": ["test_potion"],
            "ranks": [ { "reputation": 5, "stock": ["test_big_potion"] } ] }
        ] }
        """;

    /// <summary>I contenuti con questi oggetti e i mercanti <paramref name="merchants"/>; l'esito, anche con gli errori.</summary>
    public static Sanzen.Core.Common.Result<ContentDb> TryLoad(string merchants, string items = ItemsJson)
    {
        using var data = new TestDataDirectory().WriteEmptyFiles(ContentCatalog.Standard)
            .Write("oggetti.json", items)
            .Write("mercanti.json", merchants);
        return ContentLoader.Load(data.Source);
    }

    public static ContentDb Load(string merchants)
    {
        var result = TryLoad(merchants);
        Assert.True(result.IsSuccess, string.Join("\n", result.Errors));
        return result.Value;
    }

    /// <summary>Le regole dei posti, con la griglia di quattro celle e identità delle pile prevedibili da <paramref name="from"/> in su.</summary>
    public static ItemRules NewItemRules(int from = 50) => new(Content.Items, InventoryTestContent.Parameters, NewIds(from));

    /// <summary>La compravendita, che pubblica in <paramref name="published"/>.</summary>
    public static TradeRules NewTrade(List<IDomainEvent> published) =>
        new(Content.Merchants, Content.Items, NewItemRules(), NewIds(100), published.Add);

    public static CharacterInventory NewInventory() =>
        new(InventoryTestContent.Parameters.Width, InventoryTestContent.Parameters.Height, itemId => Content.Items.Get(itemId).Size);

    public static Func<Guid> NewIds(int from)
    {
        var next = from;
        return () => InventoryTestContent.Id(++next);
    }

    public static string Text(ItemPile pile) => $"{pile.ItemId.Value}×{pile.Quantity}";

    public static List<string> Describe(IItemContainer container) => [.. container.Slots.Select(pile => pile is null ? "-" : Text(pile))];
}
