using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Data.Validation;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Data;

// ARCHITETTURA §11.2: caricamento dei file di definizioni in registri tipizzati, lettura severa,
// validazione tutta insieme.
public class ContentLoaderTests
{
    private const string Items = "oggetti.json";
    private const string Species = "specie.json";

    [Fact]
    public void Load_StandardCatalog_BuildsARegistryPerTypeInFileOrder()
    {
        using var data = new TestDataDirectory().WriteEmptyFiles(ContentCatalog.Standard);
        data.Write(Items, """{ "entries": [ { "id": "sword", "kind": "weapon", "slot": "weapon" }, { "id": "apple", "kind": "product" }, { "id": "mead", "kind": "potion" } ] }""");

        var result = ContentLoader.Load(data.Source);

        Assert.True(result.IsSuccess, string.Join("\n", result.Errors));
        var items = result.Value.Items;
        Assert.Equal(["sword", "apple", "mead"], items.All.Select(item => item.Id.Value));
        Assert.Equal(new ItemId("apple"), items.Get(new ItemId("apple")).Id);
        Assert.True(items.TryGet(new ItemId("mead"), out var mead));
        Assert.Equal(new ItemId("mead"), mead!.Id);
        Assert.False(items.TryGet(new ItemId("shield"), out _));
        Assert.Throws<KeyNotFoundException>(() => items.Get(new ItemId("shield")));
        Assert.Empty(result.Value.Species.All);
    }

    [Fact]
    public void Load_RealRepositoryData_HasNoErrors()
    {
        var result = ContentLoader.Load(new DirectoryContentSource(RepositoryPaths.GameData));

        Assert.True(result.IsSuccess, string.Join("\n", result.Errors));
    }

    [Fact]
    public void StandardCatalog_CoversEveryDefinitionFileOfTheArchitecture()
    {
        // ARCHITETTURA §8.1, tutti salvo parametri.json.
        string[] expected =
        [
            "abilita.json", "azioni_faccia.json", "biomi.json", "bottino_piani.json", "classi.json", "dialoghi.json", "espressioni.json", "job.json", "mercanti.json", "occhi.json", "oggetti.json",
            "pezzi.json", "proiettili.json", "quest.json", "raccolta.json", "razze.json", "ricette.json", "specie.json", "strutture.json", "tinte.json", "tipologie_stanze.json", "vestiti.json",
        ];

        Assert.Equal(expected, ContentCatalog.Standard.Files.Select(file => file.FileName).Order(StringComparer.Ordinal));
        foreach (var name in expected)
        {
            Assert.True(File.Exists(Path.Combine(RepositoryPaths.GameData, name)), $"manca gioco/dati/{name}");
        }
    }

    [Fact]
    public void Load_OptionalField_TakesTheDefaultWrittenInTheRecord()
    {
        using var data = new TestDataDirectory().WriteEmptyFiles(TestCatalog.Create());
        data.Write(Items, """{ "entries": [ { "id": "sword" }, { "id": "apple", "value": 2 } ] }""");

        var result = ContentLoader.Load(data.Source, TestCatalog.Create());

        Assert.True(result.IsSuccess, string.Join("\n", result.Errors));
        var items = result.Value.Registry<ItemId, TestItemDef>();
        Assert.Equal(7, items.Get(new ItemId("sword")).Value);
        Assert.Equal(2, items.Get(new ItemId("apple")).Value);
    }

    [Fact]
    public void Load_UnknownField_IsAnErrorNamingFileIdAndField()
    {
        var error = Assert.Single(LoadItems("""{ "entries": [ { "id": "sword", "valeu": 3 } ] }"""));

        Assert.Equal((Items, "sword", "valeu", ContentErrorCodes.UnknownField), (error.File, error.EntryId, error.Field, error.Code));
    }

    [Fact]
    public void Load_FieldWithDifferentCase_IsAnUnknownField()
    {
        var error = Assert.Single(LoadItems("""{ "entries": [ { "id": "sword", "Value": 3 } ] }"""));

        Assert.Equal(("Value", ContentErrorCodes.UnknownField), (error.Field, error.Code));
    }

    [Fact]
    public void Load_MissingRequiredField_IsAnErrorNamingTheField()
    {
        var errors = LoadAll(
            items: """{ "entries": [ { "id": "sword" } ] }""",
            species: """{ "entries": [ { "id": "goblin", "visual": "goblin", "loot": [ { "chance": 0.5 } ] } ] }""");

        var error = Assert.Single(errors);
        Assert.Equal((Species, "goblin", "loot[0].itemId", ContentErrorCodes.MissingField), (error.File, error.EntryId, error.Field, error.Code));
    }

    [Fact]
    public void Load_MissingId_IsAnError()
    {
        var error = Assert.Single(LoadItems("""{ "entries": [ { "value": 3 } ] }"""));

        Assert.Equal(("entries[0]", "id", ContentErrorCodes.MissingField), (error.EntryId, error.Field, error.Code));
    }

    [Fact]
    public void Load_WrongValueType_IsAnErrorNamingTheField()
    {
        var error = Assert.Single(LoadItems("""{ "entries": [ { "id": "sword", "value": "tre" } ] }"""));

        Assert.Equal(("sword", "value", ContentErrorCodes.InvalidValue), (error.EntryId, error.Field, error.Code));
    }

    [Theory]
    [InlineData("Sword")]
    [InlineData("s")]
    [InlineData("sword-2")]
    [InlineData("1sword")]
    public void Load_IdNotMatchingThePattern_IsAnErrorNamingFileAndId(string id)
    {
        var error = Assert.Single(LoadItems($$"""{ "entries": [ { "id": "{{id}}" } ] }"""));

        Assert.Equal((Items, id, "id", ContentErrorCodes.InvalidId), (error.File, error.EntryId, error.Field, error.Code));
    }

    [Fact]
    public void Load_DuplicateIdInTheSameFile_IsAnErrorNamingFileAndId()
    {
        var error = Assert.Single(LoadItems("""{ "entries": [ { "id": "sword" }, { "id": "apple" }, { "id": "sword" } ] }"""));

        Assert.Equal((Items, "sword", "id", ContentErrorCodes.DuplicateId), (error.File, error.EntryId, error.Field, error.Code));
    }

    [Fact]
    public void Load_IdNotTheFirstField_IsAnError()
    {
        var error = Assert.Single(LoadItems("""{ "entries": [ { "value": 1, "id": "sword" } ] }"""));

        Assert.Equal(("sword", "id", ContentErrorCodes.IdNotFirst), (error.EntryId, error.Field, error.Code));
    }

    [Theory]
    [InlineData("""{ "entries": [], "extra": 1 }""")]
    [InlineData("""[]""")]
    [InlineData("""{ }""")]
    [InlineData("""{ "entries": {} }""")]
    public void Load_FileNotInTheCommonShape_IsAnError(string text)
    {
        var error = Assert.Single(LoadItems(text));

        Assert.Equal((Items, ContentErrorCodes.InvalidShape), (error.File, error.Code));
    }

    [Fact]
    public void Load_MalformedJson_IsAnError()
    {
        var error = Assert.Single(LoadItems("""{ "entries": [ { "id": "sword", } ] }"""));

        Assert.Equal((Items, ContentErrorCodes.InvalidJson), (error.File, error.Code));
    }

    [Fact]
    public void Load_MissingDefinitionFile_IsAnError()
    {
        using var data = new TestDataDirectory().Write(Items, """{ "entries": [] }""");

        var result = ContentLoader.Load(data.Source, TestCatalog.Create());

        var error = Assert.Single(result.Errors.OfType<ContentError>());
        Assert.Equal((Species, ContentErrorCodes.MissingFile), (error.File, error.Code));
    }

    [Fact]
    public void Load_CollectsEveryErrorTogether_UnknownFieldBadReferenceAndProbability()
    {
        var errors = LoadAll(
            items: """{ "entries": [ { "id": "goblin_ear" }, { "id": "sword", "sharpness": 3 } ] }""",
            species: """
            { "entries": [
              { "id": "goblin", "visual": "goblin", "loot": [ { "itemId": "goblin_ear", "chance": 1.5 } ] },
              { "id": "wolf", "visual": "wolf", "loot": [ { "itemId": "wolf_pelt", "chance": 0.5 } ] }
            ] }
            """);

        Assert.Equal(3, errors.Count);
        Assert.Contains(errors, error => error is { File: Items, EntryId: "sword", Field: "sharpness", Code: ContentErrorCodes.UnknownField });
        Assert.Contains(errors, error => error is { File: Species, EntryId: "wolf", Field: "loot[0].itemId", Code: ContentErrorCodes.UnknownReference }
            && error.Detail.Contains("wolf_pelt", StringComparison.Ordinal));
        Assert.Contains(errors, error => error is { File: Species, EntryId: "goblin", Field: "loot[0].chance", Code: ContentErrorCodes.OutOfRange }
            && error.Detail.Contains("1.5", StringComparison.Ordinal));
        Assert.All(errors, error => Assert.False(string.IsNullOrEmpty(error.Detail)));
    }

    [Fact]
    public void Load_CollectsVisualReferencesOfTheDefinitions()
    {
        using var data = new TestDataDirectory().WriteEmptyFiles(TestCatalog.Create());
        data.Write(Items, """{ "entries": [ { "id": "goblin_ear" } ] }""");
        data.Write(Species, """{ "entries": [ { "id": "goblin", "visual": "goblin_base", "loot": [] } ] }""");

        var result = ContentLoader.Load(data.Source, TestCatalog.Create());

        Assert.True(result.IsSuccess, string.Join("\n", result.Errors));
        var reference = Assert.Single(result.Value.VisualReferences);
        Assert.Equal((Species, "goblin", VisualKind.Visual, "goblin_base"), (reference.File, reference.EntryId, reference.Kind, reference.Name));
    }

    // SNZ-392: le voci di lootPick di uno stadio in specie.json (il pezzo unico di un boss), validate all'avvio come il bottino.
    [Theory]
    [InlineData("""{ "itemId": "x_nothing", "count": 1, "weight": 1 }""", "stages[0].lootPick[0].itemId", ContentErrorCodes.UnknownReference)]
    [InlineData("""{ "itemId": "x_gem", "count": 0, "weight": 1 }""", "stages[0].lootPick[0].count", ContentErrorCodes.OutOfRange)]
    [InlineData("""{ "itemId": "x_gem", "count": 1, "weight": 0 }""", "stages[0].lootPick[0].weight", ContentErrorCodes.OutOfRange)]
    [InlineData("null", "stages[0].lootPick[0]", ContentErrorCodes.InvalidValue)]
    public void Load_AWrongLootPick_IsAnErrorNamingTheField(string pick, string field, string code)
    {
        var species = $$"""
            { "entries": [ { "id": "x_grub", "stages": [ { "id": "base", "visual": "x_grub", "brain": "chaser",
              "baseStats": { "maxHealth": 12, "damage": 3, "moveSpeed": 2 },
              "senses": { "sightDistance": 8, "sightDegrees": 120, "hearing": 1, "giveUpDistance": 16, "alertRadius": 6, "grudgeSeconds": 0 },
              "abilities": ["x_bite"], "lootPick": [ {{pick}} ] } ] } ] }
            """;
        using var data = new TestDataDirectory().WriteEmptyFiles(ContentCatalog.Standard)
            .Write("oggetti.json", """{ "entries": [ { "id": "x_gem", "kind": "resource" } ] }""")
            .Write("abilita.json", """{ "entries": [ { "id": "x_bite", "targeting": { "shape": "melee_arc", "range": 1.2, "arcDegrees": 60 }, "cooldownSeconds": 2, "effects": [ { "type": "damage" } ] } ] }""")
            .Write(Species, species);

        var result = ContentLoader.Load(data.Source);

        Assert.False(result.IsSuccess);
        var error = Assert.Single(result.Errors.Cast<ContentError>());
        Assert.Equal((Species, "x_grub", field, code), (error.File, error.EntryId, error.Field, error.Code));
    }

    private static IReadOnlyList<ContentError> LoadItems(string items) => LoadAll(items, """{ "entries": [] }""");

    private static IReadOnlyList<ContentError> LoadAll(string items, string species)
    {
        using var data = new TestDataDirectory().Write(Items, items).Write(Species, species);

        var result = ContentLoader.Load(data.Source, TestCatalog.Create());

        Assert.False(result.IsSuccess);
        Assert.All(result.Errors, error => Assert.IsType<ContentError>(error));
        return result.Errors.OfType<ContentError>().ToList();
    }
}
