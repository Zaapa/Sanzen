using System.Text.Json;
using Sanzen.Core.Common;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Rules.Dungeon;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Rules.Dungeon;

// SNZ-186 (DG-15): il dungeon cambia tema; il primo piano di un tema è tutto suo, e nei piani prima del cambio una parte delle stanze
// normali viene già dal tema dopo, quante ne dice dungeon.floor.themeBlend. Le stanze sono quelle di prova, coi nomi dei gruppi dei temi.
public class DungeonThemesTests
{
    private const long Week = 20261216;

    private static readonly Lazy<ContentDb> Real = new(() => ContentLoader.Load(new DirectoryContentSource(RepositoryPaths.GameData)).Value);

    [Fact]
    public void RealData_TheFirstDungeon_IsLivingRockFrom1To5_AndWaxFrom6To10()
    {
        var biome = Real.Value.Biomes.Get(new BiomeId("primo_dungeon"));

        Assert.Equal(["roccia_viva 1-5", "cera 6-10"], biome.Themes.Select(theme => $"{theme.Id} {theme.From}-{theme.To}"));
        foreach (var theme in biome.Themes)
        {
            Assert.False(string.IsNullOrEmpty(theme.RoomGroup));
            Assert.True(File.Exists(Path.Combine(RepositoryPaths.Root, "gioco", "scenes", "world", "ambienti", $"{theme.Surroundings}.tscn")), theme.Surroundings);
            Assert.All([theme.Pieces.Wall, theme.Pieces.Floor, theme.Pieces.Ceiling], piece => Assert.True(Real.Value.Pieces.TryGet(piece, out _), piece.Value));
        }

        Assert.NotEqual(biome.Themes[0].Surroundings, biome.Themes[1].Surroundings);
    }

    [Fact]
    public void RealData_WithAFixedSeed_TheWaxRoomsFloorByFloor_Are0_0_0_1_2_ThenAll()
    {
        var biome = Real.Value.Biomes.Get(new BiomeId("primo_dungeon"));
        var parameters = Real.Value.Parameters.Dungeon.Floor;
        var composer = new RoomGraphComposer(parameters);
        var groups = RoomGraphComposerTests.RealGroups(biome);

        var wax = new List<int>();
        var rock = new List<int>();
        for (var floor = 1; floor <= biome.Floors; floor++)
        {
            var result = composer.Compose(new FloorSeed(Week, floor), biome, groups);
            Assert.True(result.IsSuccess, $"piano {floor}: {string.Join("\n", result.Errors)}");
            var rooms = result.Value.Rooms.Where(room => room.Role == RoomRole.Room).ToList();
            wax.Add(rooms.Count(room => room.Group == "cera"));
            rock.Add(rooms.Count(room => room.Group == "roccia_viva"));
        }

        Assert.Equal([0, 0, 10, 20], parameters.ThemeBlend);
        Assert.Equal([0, 0, 0, 1, 2, 8, 8, 8, 8, 8], wax);
        Assert.Equal([8, 8, 8, 7, 6, 0, 0, 0, 0, 0], rock);
    }

    [Fact]
    public void EveryFiveFloors_TheFirstFloorOfATheme_IsAllItsOwn_AndTheFourBefore_Have20_40_60_80Percent()
    {
        var biome = SampleRooms.Themed("a", "b", "c");
        var composer = new RoomGraphComposer(SampleRooms.Parameters);
        var groups = biome.Themes.Select(theme => SampleRooms.GroupNamed(theme.RoomGroup)).ToList();

        var next = new List<int>();
        for (var floor = 1; floor <= biome.Floors; floor++)
        {
            var layout = composer.Compose(new FloorSeed(Week, floor), biome, groups).Value;
            var theme = biome.ThemeOn(floor)!;
            var after = biome.ThemeAfter(theme)?.RoomGroup;
            next.Add(layout.Rooms.Count(room => room.Role == RoomRole.Room && room.Group == after));

            // Ingresso, fine, vicoli e zone segrete sono sempre del tema del piano; i pezzi di un terzo tema non ci sono mai.
            Assert.All(layout.Rooms.Where(room => room.Role is not (RoomRole.Room or RoomRole.Corridor)), room => Assert.Equal(theme.RoomGroup, room.Group));
            Assert.All(layout.Rooms, room => Assert.Contains(room.Group, (string?[])[theme.RoomGroup, after]));
            if (floor is 1 or 6 or 11)
            {
                Assert.All(layout.Rooms, room => Assert.Equal(theme.RoomGroup, room.Group));
            }
        }

        // 8 stanze: il 20, 40, 60 e 80% sono 1,6, 3,2, 4,8 e 6,4, arrotondati.
        Assert.Equal([20, 40, 60, 80], SampleRooms.Parameters.ThemeBlend);
        Assert.Equal([0, 2, 3, 5, 6, 0, 2, 3, 5, 6, 0, 0, 0, 0, 0], next);
    }

    [Fact]
    public void TheSameSeed_GivesTheSameMix_AndOtherSeedsPickOtherRooms()
    {
        var biome = SampleRooms.Themed("a", "b");
        var composer = new RoomGraphComposer(SampleRooms.Parameters);
        var groups = biome.Themes.Select(theme => SampleRooms.GroupNamed(theme.RoomGroup)).ToList();

        var first = composer.Compose(new FloorSeed(Week, 4), biome, groups).Value.Describe();
        var again = new RoomGraphComposer(SampleRooms.Parameters).Compose(new FloorSeed(Week, 4), biome, groups.AsEnumerable().Reverse().ToList()).Value.Describe();

        Assert.Equal(first, again);
        Assert.Contains(" gruppo b", first, StringComparison.Ordinal);

        var mixes = Enumerable.Range(1, 50)
            .Select(week => string.Join(' ', composer.Compose(new FloorSeed(week, 4), biome, groups).Value.Rooms.Where(room => room.Group == "b").Select(room => room.Index)))
            .ToHashSet(StringComparer.Ordinal);
        Assert.True(mixes.Count > 10, $"solo {mixes.Count} miscele diverse su 50 semi");
    }

    [Fact]
    public void AThemeMore_IsOnlyData_AndComposesItsFloors()
    {
        // Il terzo tema scritto come in biomi.json, letto come lo legge il gioco: nessuna riga di codice lo conosce.
        var third = JsonSerializer.Deserialize<BiomeThemeDef>(
            """{ "id": "ossa", "floors": [11, 15], "roomGroup": "ossa", "surroundings": "cripta", "pieces": { "wall": "muro_pietra_chiara", "floor": "pavimento_pietra_scura", "ceiling": "soffitto_pietra_scura" } }""",
            JsonDefaults.Strict)!;
        var real = Real.Value.Biomes.Get(new BiomeId("primo_dungeon"));
        var biome = real with
        {
            Floors = 15,
            Species = [.. real.Species, new BiomeSpeciesDef(new SpeciesId("goblin"), 1, [11, 15])],
            Themes = [.. real.Themes, third],
        };
        var composer = new RoomGraphComposer(Real.Value.Parameters.Dungeon.Floor);
        var groups = RoomGraphComposerTests.RealGroups(biome);

        var tenth = composer.Compose(new FloorSeed(Week, 10), biome, groups).Value;
        var eleventh = composer.Compose(new FloorSeed(Week, 11), biome, groups).Value;

        Assert.Equal(2, tenth.Rooms.Count(room => room.Role == RoomRole.Room && room.Group == "ossa"));
        Assert.All(eleventh.Rooms, room => Assert.Equal("ossa", room.Group));
        Assert.Equal(RoomRole.Passage, tenth.Rooms[tenth.MainPath[^1]].Role);
        Assert.Equal(RoomRole.Boss, composer.Compose(new FloorSeed(Week, 15), biome, groups).Value.Rooms.Single(room => room.Role is RoomRole.Boss or RoomRole.Passage).Role);
    }

    [Fact]
    public void AMissingGroupOfTheFloor_IsAnError_NotAFloorOfAnotherTheme()
    {
        var biome = SampleRooms.Themed("a", "b");
        var composer = new RoomGraphComposer(SampleRooms.Parameters);

        var mixed = composer.Compose(new FloorSeed(Week, 5), biome, [SampleRooms.GroupNamed("a")]);
        var pure = composer.Compose(new FloorSeed(Week, 1), biome, [SampleRooms.GroupNamed("a")]);

        Assert.Equal(DungeonErrorCodes.MissingGroup, Assert.Single(mixed.Errors).Code);
        Assert.True(pure.IsSuccess);
    }

    [Fact]
    public void TheChecker_SeesTheWrongNumberOfRoomsFromTheNextTheme()
    {
        var biome = SampleRooms.Themed("a", "b");
        var parameters = SampleRooms.Parameters;
        var groups = biome.Themes.Select(theme => SampleRooms.GroupNamed(theme.RoomGroup)).ToList();
        var layout = new RoomGraphComposer(parameters).Compose(new FloorSeed(Week, 3), biome, groups).Value;
        var stranger = layout.Rooms.First(room => room.Role == RoomRole.Room && room.Group == "a");

        var oneMore = layout with { Rooms = layout.Rooms.Select(room => room == stranger ? room with { Group = "b" } : room).ToList() };

        Assert.Empty(FloorRules.Check(layout, groups, parameters, biome));
        Assert.Contains(FloorRules.Check(oneMore, groups, parameters, biome), problem => problem.Contains("stanze del tema b", StringComparison.Ordinal));
    }
}
