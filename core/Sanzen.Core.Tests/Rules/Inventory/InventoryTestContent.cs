using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Data.Parameters;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Rules.Inventory;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Rules.Inventory;

/// <summary>
/// Gli oggetti e le classi di prova dell'inventario, letti dal disco come nel gioco: due impilabili da dieci, due
/// armi per classi diverse, un'armatura per tutti, tutti da una cella; e, per la griglia (SNZ-198), una lancia 1×2, un'ascia 2×1 e una
/// corazza 2×2; e un pezzo per ognuno degli altri posti dell'equipaggiamento (SNZ-209), da una cella, con lo scudo solo per chi combatte da vicino. Le due classi hanno l'arma della loro classe e l'armatura per tutti come equipaggiamento di base (SNZ-350). Le regole hanno una griglia di quattro celle in una riga; si dà entro 2,5 metri e si raccoglie entro 1,5; i gradi (SNZ-272) danno alle armi
/// +0, +1, +2, +4 di danno e alle armature +0, +1, +2, +3 di riduzione, come in MINIGIOCO_FABBRO §4.1.
/// </summary>
internal static class InventoryTestContent
{
    public static readonly ItemId Ore = new("test_ore");
    public static readonly ItemId Potion = new("test_potion");
    public static readonly ItemId Sword = new("test_sword");
    public static readonly ItemId Bow = new("test_bow");
    public static readonly ItemId Armor = new("test_armor");
    public static readonly ItemId Spear = new("test_spear");
    public static readonly ItemId Axe = new("test_axe");
    public static readonly ItemId Plate = new("test_plate");
    public static readonly ItemId Helmet = new("test_helmet");
    public static readonly ItemId Amulet = new("test_amulet");
    public static readonly ItemId Greaves = new("test_greaves");
    public static readonly ItemId Gloves = new("test_gloves");
    public static readonly ItemId Boots = new("test_boots");
    public static readonly ItemId Shield = new("test_shield");

    public static InventoryParameters Parameters { get; } = new(Width: 4, Height: 1, GiveDistance: 2.5, PickUpDistance: 1.5, Grades: new([0, 1, 2, 4], [0, 1, 2, 3], [1.0, 1.2, 1.4, 1.6], [1.0, 1.25, 1.5, 2.0]));

    /// <summary>Le celle della griglia delle regole.</summary>
    public static int Slots => Parameters.Width * Parameters.Height;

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

    public static CharacterInventory NewInventory() => WithCells([]);

    /// <summary>Un inventario con la griglia delle regole e le pile <paramref name="cells"/>, cella per cella.</summary>
    public static CharacterInventory WithCells(IEnumerable<ItemPile?> cells) => new(Parameters.Width, Parameters.Height, SizeOf, cells);

    /// <summary>Un inventario di <paramref name="width"/> × <paramref name="height"/> celle, vuoto.</summary>
    public static CharacterInventory Grid(int width, int height) => new(width, height, SizeOf);

    public static Sanzen.Core.Common.CellSize SizeOf(ItemId itemId) => Content.Items.Get(itemId).Size;

    private static ContentDb Load()
    {
        using var data = new TestDataDirectory().WriteEmptyFiles(ContentCatalog.Standard)
            .Write("oggetti.json", """
                { "entries": [
                  { "id": "test_ore", "kind": "resource", "maxStack": 10 },
                  { "id": "test_potion", "kind": "potion", "maxStack": 10 },
                  { "id": "test_sword", "kind": "weapon", "slot": "weapon", "damage": 6, "classTags": ["melee"] },
                  { "id": "test_bow", "kind": "weapon", "slot": "weapon", "damage": 5, "classTags": ["ranged"] },
                  { "id": "test_armor", "kind": "armor", "slot": "chest", "damageReduction": 2 },
                  { "id": "test_spear", "kind": "weapon", "slot": "weapon", "damage": 4, "width": 1, "height": 2 },
                  { "id": "test_axe", "kind": "weapon", "slot": "weapon", "damage": 5, "width": 2, "height": 1 },
                  { "id": "test_plate", "kind": "armor", "slot": "chest", "damageReduction": 4, "width": 2, "height": 2 },
                  { "id": "test_helmet", "kind": "armor", "slot": "head", "damageReduction": 1 },
                  { "id": "test_amulet", "kind": "armor", "slot": "neck", "damageReduction": 1 },
                  { "id": "test_greaves", "kind": "armor", "slot": "legs", "damageReduction": 1 },
                  { "id": "test_gloves", "kind": "armor", "slot": "hands", "damageReduction": 1 },
                  { "id": "test_boots", "kind": "armor", "slot": "feet", "damageReduction": 1 },
                  { "id": "test_shield", "kind": "armor", "slot": "offhand", "damageReduction": 3, "classTags": ["melee"] }
                ] }
                """)
            .Write("classi.json", """
                { "entries": [
                  { "id": "test_warrior", "tags": ["melee"], "baseWeapon": "test_sword", "baseArmor": "test_armor" },
                  { "id": "test_archer", "tags": ["ranged"], "baseWeapon": "test_bow", "baseArmor": "test_armor" }
                ] }
                """);
        var result = ContentLoader.Load(data.Source);
        Assert.True(result.IsSuccess, string.Join("\n", result.Errors));
        return result.Value;
    }
}
