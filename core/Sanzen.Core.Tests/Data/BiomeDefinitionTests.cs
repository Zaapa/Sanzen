using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Data.Validation;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Data;

// SNZ-39: il bioma porta il suo dungeon: compositore, gruppo di stanze, piani, e le specie coi pesi e coi piani in cui compaiono.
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
            { "entries": [ { "id": "bosco", "composer": "room_graph", "roomGroup": "bosco", "floors": 3, "species": [
              { "speciesId": "lupo", "weight": 0, "floors": [2, 5] } ] } ] }
            """);

        var errors = ContentLoader.Load(data.Source).Errors.OfType<ContentError>().Select(error => (error.Field, error.Code)).ToList();

        Assert.Contains(("species[0].speciesId", ContentErrorCodes.UnknownReference), errors);
        Assert.Contains(("species[0].weight", ContentErrorCodes.OutOfRange), errors);
        Assert.Contains(("species[0].floors", ContentErrorCodes.OutOfRange), errors);
        Assert.Contains(("species", ContentErrorCodes.InvalidValue), errors);
    }
}
