using Sanzen.Core.Common;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Data.Validation;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Data;

// T-015, ARCHITETTURA §8.1 e §11.2: un oggetto ha tipo, impilabile e valori; chi indossa un'arma è un
// campo della definizione (i tags delle classi), non un ramo del codice sulla classe.
public class ItemDefinitionTests
{
    [Fact]
    public void Load_ReadsKindStackSizeValuesAndClassTags()
    {
        var db = Load(
            """
            { "entries": [
              { "id": "iron_ore", "kind": "resource", "maxStack": 20 },
              { "id": "iron_sword", "kind": "weapon", "slot": "weapon", "width": 1, "height": 2, "damage": 6, "classTags": ["melee"], "model": "mod_spada_ferro" },
              { "id": "leather_armor", "kind": "armor", "slot": "chest", "width": 2, "height": 2, "damageReduction": 2 },
              { "id": "healing_potion", "kind": "potion", "maxStack": 10, "heal": 30 }
            ] }
            """,
            """{ "entries": [ { "id": "warrior", "tags": ["melee", "front"] }, { "id": "test_mage" } ] }""");

        var ore = db.Items.Get(new ItemId("iron_ore"));
        var sword = db.Items.Get(new ItemId("iron_sword"));
        var armor = db.Items.Get(new ItemId("leather_armor"));
        Assert.Equal((ItemKind.Resource, true, false, 20, new CellSize(1, 1)), (ore.Kind, ore.Stackable, ore.IsEquipment, ore.MaxStack, ore.Size));
        Assert.Equal((ItemKind.Weapon, false, 6, "melee", 1, new CellSize(1, 2)), (sword.Kind, sword.Stackable, sword.Damage, Assert.Single(sword.ClassTags), sword.MaxStack, sword.Size));
        Assert.Equal(new CellSize(2, 2), armor.Size);
        Assert.Equal((ItemKind.Armor, 2, 0), (armor.Kind, armor.DamageReduction, armor.ClassTags.Count));
        Assert.Equal(("mod_spada_ferro", null), (sword.Model, armor.Model));
        Assert.Equal((ItemKind.Potion, 30, 0), (db.Items.Get(new ItemId("healing_potion")).Kind, db.Items.Get(new ItemId("healing_potion")).Heal, sword.Heal));
        Assert.Equal(["melee", "front"], db.Classes.Get(new ClassId("warrior")).Tags);
        Assert.Empty(db.Classes.Get(new ClassId("test_mage")).Tags);
    }

    [Theory]
    [InlineData("""{ "id": "x_item" }""", "kind", ContentErrorCodes.MissingField)]
    [InlineData("""{ "id": "x_item", "kind": "sword" }""", "kind", ContentErrorCodes.InvalidValue)]
    [InlineData("""{ "id": "x_item", "kind": 0 }""", "kind", ContentErrorCodes.InvalidValue)]
    [InlineData("""{ "id": "x_item", "kind": "weapon", "slot": "weapon", "damage": -1 }""", "damage", ContentErrorCodes.OutOfRange)]
    [InlineData("""{ "id": "x_item", "kind": "potion", "damage": 3 }""", "damage", ContentErrorCodes.InvalidValue)]
    [InlineData("""{ "id": "x_item", "kind": "weapon", "slot": "weapon", "damageReduction": 3 }""", "damageReduction", ContentErrorCodes.InvalidValue)]
    [InlineData("""{ "id": "x_item", "kind": "potion", "heal": -1 }""", "heal", ContentErrorCodes.OutOfRange)]
    [InlineData("""{ "id": "x_item", "kind": "weapon", "slot": "weapon", "heal": 5 }""", "heal", ContentErrorCodes.InvalidValue)]
    [InlineData("""{ "id": "x_item", "kind": "resource", "effects": [ { "type": "heal", "amount": 5 } ] }""", "effects", ContentErrorCodes.InvalidValue)]
    [InlineData("""{ "id": "x_item", "kind": "potion", "effects": [ { "type": "heal", "amount": 0 } ] }""", "effects[0].amount", ContentErrorCodes.OutOfRange)]
    [InlineData("""{ "id": "x_item", "kind": "armor", "slot": "chest", "maxStack": 5 }""", "maxStack", ContentErrorCodes.InvalidValue)]
    [InlineData("""{ "id": "x_item", "kind": "resource", "maxStack": 0 }""", "maxStack", ContentErrorCodes.OutOfRange)]
    [InlineData("""{ "id": "x_item", "kind": "resource", "width": 0 }""", "width", ContentErrorCodes.OutOfRange)]
    [InlineData("""{ "id": "x_item", "kind": "resource", "height": -1 }""", "height", ContentErrorCodes.OutOfRange)]
    [InlineData("""{ "id": "x_item", "kind": "armor", "slot": "chest", "width": 5 }""", "width", ContentErrorCodes.OutOfRange)]
    [InlineData("""{ "id": "x_item", "kind": "armor", "slot": "chest", "height": 4 }""", "height", ContentErrorCodes.OutOfRange)]
    [InlineData("""{ "id": "x_item", "kind": "resource", "classTags": ["melee"] }""", "classTags", ContentErrorCodes.InvalidValue)]
    [InlineData("""{ "id": "x_item", "kind": "resource", "stackable": true }""", "stackable", ContentErrorCodes.UnknownField)]
    [InlineData("""{ "id": "x_item", "kind": "weapon", "slot": "weapon", "classTags": ["Melee"] }""", "classTags[0]", ContentErrorCodes.InvalidValue)]
    [InlineData("""{ "id": "x_item", "kind": "weapon", "slot": "weapon", "model": "" }""", "model", ContentErrorCodes.InvalidValue)]
    [InlineData("""{ "id": "x_item", "kind": "weapon" }""", "slot", ContentErrorCodes.MissingField)]
    [InlineData("""{ "id": "x_item", "kind": "armor" }""", "slot", ContentErrorCodes.MissingField)]
    [InlineData("""{ "id": "x_item", "kind": "armor", "slot": "belt" }""", "slot", ContentErrorCodes.InvalidValue)]
    [InlineData("""{ "id": "x_item", "kind": "potion", "slot": "head" }""", "slot", ContentErrorCodes.InvalidValue)]
    [InlineData("""{ "id": "x_item", "kind": "weapon", "slot": "head" }""", "slot", ContentErrorCodes.InvalidValue)]
    [InlineData("""{ "id": "x_item", "kind": "armor", "slot": "weapon" }""", "slot", ContentErrorCodes.InvalidValue)]
    [InlineData("""{ "id": "x_item", "kind": "resource", "wear": [ { "socket": "socket_busto", "model": "m" } ] }""", "wear", ContentErrorCodes.InvalidValue)]
    [InlineData("""{ "id": "x_item", "kind": "armor", "slot": "chest", "wear": [ { "socket": "busto", "model": "m" } ] }""", "wear[0].socket", ContentErrorCodes.InvalidValue)]
    [InlineData("""{ "id": "x_item", "kind": "armor", "slot": "chest", "wear": [ { "socket": "socket_busto", "model": "" } ] }""", "wear[0].model", ContentErrorCodes.InvalidValue)]
    [InlineData("""{ "id": "x_item", "kind": "resource", "brewColors": ["#5a8a3a"] }""", "brewColors", ContentErrorCodes.InvalidValue)]
    [InlineData("""{ "id": "x_item", "kind": "potion", "brewColors": ["#5a8a3a", "#5a8a3a", "#5a8a3a", "#5a8a3a"] }""", "brewColors", ContentErrorCodes.OutOfRange)]
    [InlineData("""{ "id": "x_item", "kind": "potion", "brewColors": ["#5a8a3a", "red"] }""", "brewColors[1]", ContentErrorCodes.InvalidValue)]
    [InlineData("""{ "id": "x_item", "kind": "potion", "brewColors": ["5a8a3a"] }""", "brewColors[0]", ContentErrorCodes.InvalidValue)]
    [InlineData("""{ "id": "x_item", "kind": "armor", "slot": "chest", "held": "x_look" }""", "held", ContentErrorCodes.InvalidValue)]
    [InlineData("""{ "id": "x_item", "kind": "weapon", "slot": "weapon", "held": "" }""", "held", ContentErrorCodes.InvalidValue)]
    [InlineData("""{ "id": "x_item", "kind": "resource", "modifiers": [ { "stat": "damage", "kind": "add", "value": 1 } ] }""", "modifiers", ContentErrorCodes.InvalidValue)]
    [InlineData("""{ "id": "x_item", "kind": "armor", "slot": "chest", "modifiers": [ null ] }""", "modifiers[0]", ContentErrorCodes.InvalidValue)]
    [InlineData("""{ "id": "x_item", "kind": "armor", "slot": "chest", "modifiers": [ { "stat": "speed", "kind": "add", "value": 1 } ] }""", "modifiers[0].stat", ContentErrorCodes.InvalidValue)]
    public void Load_WrongItem_IsAnErrorNamingTheField(string entry, string field, string code)
    {
        var errors = LoadErrors($$"""{ "entries": [ {{entry}} ] }""", """{ "entries": [] }""");

        var error = Assert.Single(errors);
        Assert.Equal(("oggetti.json", "x_item", field, code), (error.File, error.EntryId, error.Field, error.Code));
    }

    // SNZ-281, MINIGIOCO_ALCHIMISTA §6.2: i colori del calderone di una pozione, uno per stadio.
    [Fact]
    public void Load_ReadsTheBrewColorsOfAPotion()
    {
        using var data = new TestDataDirectory().WriteEmptyFiles(ContentCatalog.Standard)
            .Write("oggetti.json", """{ "entries": [ { "id": "x_potion", "kind": "potion", "brewColors": ["#5a8a3a", "#c8402e"] }, { "id": "x_plain", "kind": "potion" } ] }""");

        var result = ContentLoader.Load(data.Source);

        Assert.True(result.IsSuccess, string.Join("\n", result.Errors));
        Assert.Equal(["#5a8a3a", "#c8402e"], result.Value.Items.Get(new ItemId("x_potion")).BrewColors);
        Assert.Empty(result.Value.Items.Get(new ItemId("x_plain")).BrewColors);
    }

    [Fact]
    public void Load_ReadsTheSlotOfEveryPieceThatIsWorn()
    {
        var db = Load(
            """
            { "entries": [
              { "id": "test_helmet", "kind": "armor", "slot": "head", "damageReduction": 1, "wear": [ { "socket": "socket_cappello", "model": "mod_elmo" } ] },
              { "id": "test_shield", "kind": "armor", "slot": "offhand", "damageReduction": 3, "classTags": ["melee"] },
              { "id": "test_dagger", "kind": "weapon", "slot": "offhand", "damage": 2 },
              { "id": "test_ore", "kind": "resource" }
            ] }
            """,
            """{ "entries": [ { "id": "warrior", "tags": ["melee"] } ] }""");

        Assert.Equal(EquipmentSlot.Head, db.Items.Get(new ItemId("test_helmet")).Slot);
        Assert.Equal(EquipmentSlot.Offhand, db.Items.Get(new ItemId("test_shield")).Slot);
        Assert.Equal(EquipmentSlot.Offhand, db.Items.Get(new ItemId("test_dagger")).Slot);
        Assert.Null(db.Items.Get(new ItemId("test_ore")).Slot);
        Assert.Equal([new WornPieceDef("socket_cappello", "mod_elmo")], db.Items.Get(new ItemId("test_helmet")).Wear);
        Assert.Empty(db.Items.Get(new ItemId("test_shield")).Wear);
    }

    [Fact]
    public void RealData_EveryPieceSeenOnTheBody_HasItsModelAndASocketOfTheBaseBody()
    {
        var db = ContentLoader.Load(new DirectoryContentSource(RepositoryPaths.GameData)).Value;
        var models = Path.Combine(RepositoryPaths.Root, "gioco", "asset", "modelli");
        var body = File.ReadAllText(Path.Combine(models, "base.bbmodel"));
        var pieces = db.Items.All.SelectMany(item => item.Wear).ToList();

        Assert.NotEmpty(pieces);
        Assert.All(pieces, piece =>
        {
            Assert.True(File.Exists(Path.Combine(models, piece.Model + ".bbmodel")), $"manca il modello {piece.Model}");
            Assert.Contains($"\"name\": \"{piece.Socket}\"", body, StringComparison.Ordinal);
        });
    }

    [Fact]
    public void RealData_EveryPieceNamesItsSlot_AndEverySlotHasAPiece()
    {
        var db = ContentLoader.Load(new DirectoryContentSource(RepositoryPaths.GameData)).Value;

        Assert.All(db.Items.All.Where(item => item.IsEquipment), item => Assert.NotNull(item.Slot));
        Assert.Equal(Enum.GetValues<EquipmentSlot>(), db.Items.All.Where(item => item.Slot is not null).Select(item => item.Slot!.Value).Distinct().Order());
    }

    [Fact]
    public void Load_WrongClassTag_IsAnErrorNamingTheField()
    {
        var errors = LoadErrors("""{ "entries": [] }""", """{ "entries": [ { "id": "warrior", "tags": ["melee", "a b"] } ] }""");

        var error = Assert.Single(errors);
        Assert.Equal(("classi.json", "warrior", "tags[1]", ContentErrorCodes.InvalidValue), (error.File, error.EntryId, error.Field, error.Code));
    }

    [Fact]
    public void RealData_EveryClassTagOfAnItemIsCarriedBySomeClass()
    {
        var db = ContentLoader.Load(new DirectoryContentSource(RepositoryPaths.GameData)).Value;
        var classTags = db.Classes.All.SelectMany(definition => definition.Tags).ToHashSet(StringComparer.Ordinal);

        Assert.All(db.Items.All, item => Assert.All(item.ClassTags, tag => Assert.Contains(tag, classTags)));
    }

    private static Sanzen.Core.Data.Registries.ContentDb Load(string items, string classes)
    {
        using var data = new TestDataDirectory().WriteEmptyFiles(ContentCatalog.Standard)
            .Write("oggetti.json", items)
            .Write("classi.json", classes);
        var result = ContentLoader.Load(data.Source);
        Assert.True(result.IsSuccess, string.Join("\n", result.Errors));
        return result.Value;
    }

    private static List<ContentError> LoadErrors(string items, string classes)
    {
        using var data = new TestDataDirectory().WriteEmptyFiles(ContentCatalog.Standard)
            .Write("oggetti.json", items)
            .Write("classi.json", classes);
        var result = ContentLoader.Load(data.Source);
        Assert.False(result.IsSuccess);
        return [.. result.Errors.OfType<ContentError>()];
    }
}
