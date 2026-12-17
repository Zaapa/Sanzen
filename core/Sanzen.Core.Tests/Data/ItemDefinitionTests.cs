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
              { "id": "iron_sword", "kind": "weapon", "width": 1, "height": 2, "damage": 6, "classTags": ["melee"], "model": "mod_spada_ferro" },
              { "id": "leather_armor", "kind": "armor", "width": 2, "height": 2, "damageReduction": 2 },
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
    [InlineData("""{ "id": "x_item", "kind": "weapon", "damage": -1 }""", "damage", ContentErrorCodes.OutOfRange)]
    [InlineData("""{ "id": "x_item", "kind": "potion", "damage": 3 }""", "damage", ContentErrorCodes.InvalidValue)]
    [InlineData("""{ "id": "x_item", "kind": "weapon", "damageReduction": 3 }""", "damageReduction", ContentErrorCodes.InvalidValue)]
    [InlineData("""{ "id": "x_item", "kind": "potion", "heal": -1 }""", "heal", ContentErrorCodes.OutOfRange)]
    [InlineData("""{ "id": "x_item", "kind": "weapon", "heal": 5 }""", "heal", ContentErrorCodes.InvalidValue)]
    [InlineData("""{ "id": "x_item", "kind": "resource", "effects": [ { "type": "heal", "amount": 5 } ] }""", "effects", ContentErrorCodes.InvalidValue)]
    [InlineData("""{ "id": "x_item", "kind": "potion", "effects": [ { "type": "heal", "amount": 0 } ] }""", "effects[0].amount", ContentErrorCodes.OutOfRange)]
    [InlineData("""{ "id": "x_item", "kind": "armor", "maxStack": 5 }""", "maxStack", ContentErrorCodes.InvalidValue)]
    [InlineData("""{ "id": "x_item", "kind": "resource", "maxStack": 0 }""", "maxStack", ContentErrorCodes.OutOfRange)]
    [InlineData("""{ "id": "x_item", "kind": "resource", "width": 0 }""", "width", ContentErrorCodes.OutOfRange)]
    [InlineData("""{ "id": "x_item", "kind": "resource", "height": -1 }""", "height", ContentErrorCodes.OutOfRange)]
    [InlineData("""{ "id": "x_item", "kind": "armor", "width": 5 }""", "width", ContentErrorCodes.OutOfRange)]
    [InlineData("""{ "id": "x_item", "kind": "armor", "height": 4 }""", "height", ContentErrorCodes.OutOfRange)]
    [InlineData("""{ "id": "x_item", "kind": "resource", "classTags": ["melee"] }""", "classTags", ContentErrorCodes.InvalidValue)]
    [InlineData("""{ "id": "x_item", "kind": "resource", "stackable": true }""", "stackable", ContentErrorCodes.UnknownField)]
    [InlineData("""{ "id": "x_item", "kind": "weapon", "classTags": ["Melee"] }""", "classTags[0]", ContentErrorCodes.InvalidValue)]
    [InlineData("""{ "id": "x_item", "kind": "weapon", "model": "" }""", "model", ContentErrorCodes.InvalidValue)]
    public void Load_WrongItem_IsAnErrorNamingTheField(string entry, string field, string code)
    {
        var errors = LoadErrors($$"""{ "entries": [ {{entry}} ] }""", """{ "entries": [] }""");

        var error = Assert.Single(errors);
        Assert.Equal(("oggetti.json", "x_item", field, code), (error.File, error.EntryId, error.Field, error.Code));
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
