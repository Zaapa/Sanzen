using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Data.Validation;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Data;

/// <summary>
/// L'equipaggiamento di base della classe nei dati (SNZ-350, D-97): <c>baseWeapon</c> e <c>baseArmor</c> in <c>classi.json</c>, l'arma e l'armatura
/// che riceve gratis chi entra nel dungeon con la classe senza un'arma adatta. Tutti e due facoltativi; l'arma va nel posto dell'arma, l'armatura in
/// un altro posto dell'equipaggiamento, e la classe li deve poter indossare. Le classi del gioco li hanno.
/// </summary>
public class ClassKitDefinitionTests
{
    private const string Items = """
        { "entries": [
          { "id": "x_sword", "kind": "weapon", "slot": "weapon", "damage": 6, "classTags": ["melee"] },
          { "id": "x_bow", "kind": "weapon", "slot": "weapon", "damage": 5, "classTags": ["ranged"] },
          { "id": "x_armor", "kind": "armor", "slot": "chest", "damageReduction": 2 },
          { "id": "x_ore", "kind": "resource", "maxStack": 10 } ] }
        """;

    [Fact]
    public void TheBaseWeaponAndArmor_AreRead_AndAreOptional()
    {
        var db = Load("""{ "entries": [ { "id": "x_class", "tags": ["melee"], "baseWeapon": "x_sword", "baseArmor": "x_armor" }, { "id": "x_bare" } ] }""");

        var kit = db.Classes.Get(new ClassId("x_class"));
        Assert.Equal((new ItemId("x_sword"), new ItemId("x_armor")), (kit.BaseWeapon, kit.BaseArmor));
        var bare = db.Classes.Get(new ClassId("x_bare"));
        Assert.Equal((null, null), (bare.BaseWeapon, bare.BaseArmor));
    }

    [Theory]
    [InlineData(""" "baseWeapon": "x_nowhere" """, "baseWeapon", ContentErrorCodes.UnknownReference)]
    [InlineData(""" "baseWeapon": "x_armor" """, "baseWeapon", ContentErrorCodes.InvalidValue)]
    [InlineData(""" "baseWeapon": "x_bow" """, "baseWeapon", ContentErrorCodes.InvalidValue)]
    [InlineData(""" "baseArmor": "x_nowhere" """, "baseArmor", ContentErrorCodes.UnknownReference)]
    [InlineData(""" "baseArmor": "x_sword" """, "baseArmor", ContentErrorCodes.InvalidValue)]
    [InlineData(""" "baseArmor": "x_ore" """, "baseArmor", ContentErrorCodes.InvalidValue)]
    public void AWrongBasePiece_IsAnErrorNamingFileClassAndField(string field, string named, string code)
    {
        var result = Read($$"""{ "entries": [ { "id": "x_class", "tags": ["melee"], {{field}} } ] }""");

        Assert.False(result.IsSuccess);
        var error = Assert.Single(result.Errors.Cast<ContentError>());
        Assert.Equal(("classi.json", "x_class", named, code), (error.File, error.EntryId, error.Field, error.Code));
    }

    [Fact]
    public void EveryClassOfTheGame_HasItsBaseWeaponAndArmor()
    {
        using var data = new TestDataDirectory();
        foreach (var file in Directory.GetFiles(RepositoryPaths.GameData, "*.json"))
        {
            data.Write(Path.GetFileName(file), File.ReadAllText(file));
        }

        var result = ContentLoader.Load(data.Source);
        Assert.True(result.IsSuccess, string.Join("\n", result.Errors));
        Assert.All(result.Value.Classes.All, each => Assert.True(each.BaseWeapon is not null && each.BaseArmor is not null, each.Id.Value));
    }

    private static Sanzen.Core.Data.Registries.ContentDb Load(string classes)
    {
        var result = Read(classes);
        Assert.True(result.IsSuccess, string.Join("\n", result.Errors));
        return result.Value;
    }

    private static Sanzen.Core.Common.Result<Sanzen.Core.Data.Registries.ContentDb> Read(string classes)
    {
        using var data = new TestDataDirectory().WriteEmptyFiles(ContentCatalog.Standard)
            .Write("oggetti.json", Items)
            .Write("classi.json", classes);
        return ContentLoader.Load(data.Source);
    }
}
