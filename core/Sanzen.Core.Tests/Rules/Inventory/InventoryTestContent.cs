using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Data.Parameters;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Rules.Inventory;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Rules.Inventory;

/// <summary>
/// Gli oggetti e le classi di prova dell'inventario, letti dal disco come nel gioco: due impilabili, due
/// armi per classi diverse, un'armatura per tutti. Quattro posti, pile da dieci, si dà entro 2,5 metri e si raccoglie entro 1,5.
/// </summary>
internal static class InventoryTestContent
{
    public static readonly ItemId Ore = new("test_ore");
    public static readonly ItemId Potion = new("test_potion");
    public static readonly ItemId Sword = new("test_sword");
    public static readonly ItemId Bow = new("test_bow");
    public static readonly ItemId Armor = new("test_armor");

    public static InventoryParameters Parameters { get; } = new(Slots: 4, MaxStack: 10, GiveDistance: 2.5, PickUpDistance: 1.5);

    public static ContentDb Content { get; } = Load();

    public static ClassDef Warrior => Content.Classes.Get(new ClassId("test_warrior"));

    public static ClassDef Archer => Content.Classes.Get(new ClassId("test_archer"));

    /// <summary>Le regole, con identità delle pile nuove prevedibili (1, 2, 3…).</summary>
    public static ItemRules NewRules()
    {
        var next = 0;
        return new ItemRules(Content.Items, Parameters, () => Id(++next));
    }

    public static Guid Id(int number) => new($"00000000-0000-0000-0000-{number:D12}");

    public static CharacterInventory NewInventory() => new(Parameters.Slots);

    private static ContentDb Load()
    {
        using var data = new TestDataDirectory().WriteEmptyFiles(ContentCatalog.Standard)
            .Write("oggetti.json", """
                { "entries": [
                  { "id": "test_ore", "kind": "resource", "stackable": true },
                  { "id": "test_potion", "kind": "potion", "stackable": true },
                  { "id": "test_sword", "kind": "weapon", "damage": 6, "classTags": ["melee"] },
                  { "id": "test_bow", "kind": "weapon", "damage": 5, "classTags": ["ranged"] },
                  { "id": "test_armor", "kind": "armor", "damageReduction": 2 }
                ] }
                """)
            .Write("classi.json", """
                { "entries": [
                  { "id": "test_warrior", "tags": ["melee"] },
                  { "id": "test_archer", "tags": ["ranged"] }
                ] }
                """);
        var result = ContentLoader.Load(data.Source);
        Assert.True(result.IsSuccess, string.Join("\n", result.Errors));
        return result.Value;
    }
}
