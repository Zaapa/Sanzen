using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Data.Validation;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Data;

// SNZ-39: il bioma porta il suo dungeon: compositore, piani, e le specie coi pesi e coi piani in cui compaiono; SNZ-186: i suoi temi,
// ognuno coi suoi piani, il gruppo di stanze, l'ambiente e i pezzi.
public class BiomeDefinitionTests
{
    private const string Biomes = "biomi.json";

    [Fact]
    public void RealData_TheFirstDungeon_HasTenFloors_GoblinsFrom5To10_AndTheNewSpeciesFrom1To4()
    {
        var biome = ContentLoader.Load(new DirectoryContentSource(RepositoryPaths.GameData)).Value.Biomes.Get(new BiomeId("primo_dungeon"));

        Assert.Equal(10, biome.Floors);
        Assert.Equal("room_graph", biome.Composer);
        Assert.DoesNotContain(biome.SpeciesOn(3), entry => entry.SpeciesId.Value == "goblin");
        Assert.Contains(biome.SpeciesOn(7), entry => entry.SpeciesId.Value == "goblin");
        Assert.Equal(["pit_grub", "lantern_spider"], biome.SpeciesOn(1).Select(entry => entry.SpeciesId.Value));
    }

    [Fact]
    public void Load_FloorsOutsideTheDungeon_OrAFloorWithoutSpecies_AreErrors()
    {
        using var data = new TestDataDirectory().WriteEmptyFiles(ContentCatalog.Standard);
        data.Write(Biomes, """
            { "entries": [ { "id": "bosco", "composer": "room_graph", "floors": 3, "species": [
              { "speciesId": "lupo", "weight": 0, "floors": [2, 5] } ], "themes": [
              { "id": "bosco", "floors": [1, 3], "roomGroup": "bosco", "surroundings": "autunno", "pieces": { "wall": "muro", "floor": "prato", "ceiling": "cielo" } } ] } ] }
            """);

        var errors = ContentLoader.Load(data.Source).Errors.OfType<ContentError>().Select(error => (error.Field, error.Code)).ToList();

        Assert.Contains(("species[0].speciesId", ContentErrorCodes.UnknownReference), errors);
        Assert.Contains(("species[0].weight", ContentErrorCodes.OutOfRange), errors);
        Assert.Contains(("species[0].floors", ContentErrorCodes.OutOfRange), errors);
        Assert.Contains(("species", ContentErrorCodes.InvalidValue), errors);
    }

    [Theory]
    [InlineData("[1, 4]", "[6, 10]", "themes")]
    [InlineData("[1, 5]", "[5, 10]", "themes")]
    [InlineData("[1, 5]", "[6, 9]", "themes")]
    [InlineData("[1, 5]", "[6, 11]", "themes[1].floors")]
    [InlineData("[0, 5]", "[6, 10]", "themes[0].floors")]
    public void Load_ThemesWithAGapAnOverlapOrOutsideTheDungeon_AreErrors(string first, string second, string field)
    {
        var errors = LoadThemes($$"""
            { "id": "uno", "floors": {{first}}, "roomGroup": "uno", "surroundings": "cripta", "pieces": { "wall": "muro_pietra_scura", "floor": "pavimento_pietra_scura", "ceiling": "soffitto_pietra_scura" } },
            { "id": "due", "floors": {{second}}, "roomGroup": "due", "surroundings": "cripta", "pieces": { "wall": "muro_pietra_scura", "floor": "pavimento_pietra_scura", "ceiling": "soffitto_pietra_scura" } }
            """);

        Assert.Contains(errors, error => error.Field == field);
    }

    [Fact]
    public void Load_NoThemes_ARepeatedTheme_OrAnUnknownPiece_AreErrors()
    {
        Assert.Contains(LoadThemes(string.Empty), error => (error.Field, error.Code) == ("themes", ContentErrorCodes.InvalidValue));
        Assert.Contains(LoadThemes("""
            { "id": "uno", "floors": [1, 5], "roomGroup": "uno", "surroundings": "cripta", "pieces": { "wall": "muro_pietra_scura", "floor": "pavimento_pietra_scura", "ceiling": "soffitto_pietra_scura" } },
            { "id": "uno", "floors": [6, 10], "roomGroup": "due", "surroundings": "cripta", "pieces": { "wall": "muro_pietra_scura", "floor": "pavimento_pietra_scura", "ceiling": "soffitto_pietra_scura" } }
            """), error => error.Field == "themes" && error.Detail.Contains("due volte", StringComparison.Ordinal));
        Assert.Contains(LoadThemes("""
            { "id": "uno", "floors": [1, 10], "roomGroup": "uno", "surroundings": "cripta", "pieces": { "wall": "muro_di_cera", "floor": "pavimento_pietra_scura", "ceiling": "soffitto_pietra_scura" } }
            """), error => (error.Field, error.Code) == ("themes[0].pieces.wall", ContentErrorCodes.UnknownReference));
    }

    /// <summary>Gli errori dei dati veri con i temi del primo dungeon sostituiti da <paramref name="themes"/>.</summary>
    private static List<ContentError> LoadThemes(string themes)
    {
        using var data = new TestDataDirectory();
        foreach (var file in Directory.GetFiles(RepositoryPaths.GameData, "*.json"))
        {
            data.Write(Path.GetFileName(file), File.ReadAllText(file));
        }

        data.Write(Biomes, $$"""
            { "entries": [ { "id": "primo_dungeon", "composer": "room_graph", "floors": 10, "species": [
              { "speciesId": "goblin", "weight": 1, "floors": [1, 10] } ], "themes": [ {{themes}} ] } ] }
            """);

        var result = ContentLoader.Load(data.Source);
        return result.IsSuccess ? [] : result.Errors.OfType<ContentError>().Where(error => error.File == Biomes).ToList();
    }
}
