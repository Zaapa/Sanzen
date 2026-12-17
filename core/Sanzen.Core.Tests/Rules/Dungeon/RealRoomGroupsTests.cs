using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Levels;
using Sanzen.Core.Rules.Dungeon;
using Sanzen.Core.Sim;
using Sanzen.Core.Tests.Levels;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Rules.Dungeon;

// SNZ-170: i gruppi di stanze veri (SNZ-38), dai file: gruppo.json e i .livello della cartella di ogni tema, letti come li legge il gioco, e un
// piano composto con room_graph (SNZ-39) dalle stanze del gruppo che il bioma nomina per quel piano.
public class RealRoomGroupsTests
{
    private const long Week = 20261217;

    private static BiomeDef FirstDungeon => LevelSample.Content.Biomes.Get(new BiomeId("primo_dungeon"));

    [Fact]
    public void EveryThemeOfTheFirstDungeon_HasItsGroupOfRooms_WithoutProblems()
    {
        foreach (var theme in FirstDungeon.Themes)
        {
            var group = RealRooms.Group(theme.RoomGroup);

            Assert.True(group.IsSuccess, string.Join('\n', group.Errors));
            Assert.Equal(theme.RoomGroup, group.Value.Name);
            Assert.Single(group.Value.Of(RoomRole.Entrance));
            Assert.Single(group.Value.Of(RoomRole.Passage));
            Assert.Single(group.Value.Of(RoomRole.Boss));
        }
    }

    [Fact]
    public void TheShapeOfARoom_ComesFromItsLevel_ExitsAndPoints()
    {
        var piece = RealRooms.Group("roccia_viva").Value.Get("rv_discesa");

        // uscita sud, uscita ovest; 2 nemici, 2 bottini, 4 distruttibili (gioco/livelli/stanze/roccia_viva/rv_discesa.livello).
        Assert.Equal([RoomSide.South, RoomSide.West], piece.Shape.Exits);
        Assert.Equal((2, 2, 4), (piece.Shape.EnemyPoints, piece.Shape.LootPoints, piece.Shape.BreakablePoints));
        Assert.Equal(RoomRole.Passage, piece.Role);
    }

    [Fact]
    public void EveryVariant_HasTheSamePlanAsItsRoom()
    {
        foreach (var theme in FirstDungeon.Themes)
        {
            foreach (var piece in RealRooms.Group(theme.RoomGroup).Value.Pieces)
            {
                for (var variant = 1; variant < piece.Variants; variant++)
                {
                    var name = RealRooms.VariantName(piece.Name, variant);
                    Assert.True(LevelOutline.SamePlan(RealRooms.Library.Get(piece.Name), RealRooms.Library.Get(name)), $"{name} ≠ {piece.Name}");
                }
            }
        }
    }

    [Fact]
    public void AFloorOfRocciaViva_AndOneOfCera_AreComposedFromTheRealRooms()
    {
        var simulation = SimulationBuilder.CreateStandard(LevelSample.Content).Build();
        var groups = RealRooms.Groups(FirstDungeon);

        var first = simulation.ComposeFloor(new FloorSeed(Week, 1), FirstDungeon, groups);
        var sixth = simulation.ComposeFloor(new FloorSeed(Week, 6), FirstDungeon, groups);

        Assert.True(first.IsSuccess, string.Join('\n', first.Errors));
        Assert.True(sixth.IsSuccess, string.Join('\n', sixth.Errors));
        Assert.All(first.Value.Rooms, room => Assert.Equal("roccia_viva", room.Group));
        Assert.All(sixth.Value.Rooms, room => Assert.Equal("cera", room.Group));
        Assert.Equal("rv_ingresso", first.Value.Rooms[0].Piece);
        Assert.Equal("cr_ingresso", sixth.Value.Rooms[0].Piece);
        Assert.Equal("rv_discesa", first.Value.Rooms[first.Value.Goal].Piece);
        Assert.Empty(FloorRules.Check(first.Value, groups, LevelSample.Content.Parameters.Dungeon.Floor, FirstDungeon));
        Assert.Empty(FloorRules.Check(sixth.Value, groups, LevelSample.Content.Parameters.Dungeon.Floor, FirstDungeon));
    }
}

/// <summary>
/// I gruppi di stanze veri dai file del gioco (SNZ-170), come li carica il gioco (<c>gioco/src/World/DungeonFloorPlaces.cs</c>): la forma di
/// ogni pezzo viene dal suo <c>.livello</c> (<see cref="LevelOutline"/>), il resto da <c>gruppo.json</c>.
/// </summary>
internal static class RealRooms
{
    private static readonly Lazy<LevelLibrary> Loaded = new(() => LevelLibrary.Load(LevelCheckTests.GameFiles, LevelSample.Content).Value);

    public static LevelLibrary Library => Loaded.Value;

    public static string VariantName(string piece, int variant) => variant == 0 ? piece : $"{piece}_v{variant}";

    public static Sanzen.Core.Common.Result<RoomGroup> Group(string name)
    {
        var json = File.ReadAllText(Path.Combine(RepositoryPaths.Root, "gioco", "livelli", "stanze", name, "gruppo.json"));
        return RoomGroup.Read(name, json, ShapeOf, LevelSample.Content.Parameters.Dungeon.Floor);
    }

    public static IReadOnlyList<RoomGroup> Groups(BiomeDef biome) => [.. biome.Themes.Select(theme => Group(theme.RoomGroup).Value)];

    /// <summary>
    /// Il piano <paramref name="floor"/> della settimana <paramref name="week"/> messo insieme dalle stanze vere, come lo fa il gioco: la prima
    /// composizione, fra quelle dei tentativi, i cui pezzi stanno nel mondo senza sovrapporsi.
    /// </summary>
    public static (FloorLayout Layout, Level? Level) Floor(BiomeDef biome, long week, int floor)
    {
        var simulation = Sanzen.Core.Sim.SimulationBuilder.CreateStandard(LevelSample.Content).Build();
        var groups = Groups(biome);
        var theme = biome.ThemeOn(floor)!;
        var dressing = new FloorDressing(theme.Pieces.Wall.Value, theme.Pieces.Floor.Value, theme.Pieces.Ceiling.Value,
            [.. theme.Pieces.BreakablesOrNone.Select(piece => piece.Value)], [.. theme.LootOrNone.Select(loot => new FloorLoot(loot.ItemId.Value, loot.Count, loot.Weight))]);
        FloorLayout? layout = null;
        for (var attempt = 0; attempt < Attempts; attempt++)
        {
            layout = simulation.ComposeFloor(new FloorSeed(week + (attempt * AttemptStride), floor), biome, groups).Value;
            var parts = layout.Rooms.Select(room => new FloorPart(VariantName(room.Piece, room.Variant), room.Turns,
                [.. room.Enemies.Select(species => species?.Value)], room.Loot, room.Breakables)).ToList();
            var joins = layout.Links.Select(link => new FloorJoin(link.From, (LevelSide)(int)link.FromExit, link.To, (LevelSide)(int)link.ToExit)).ToList();
            var place = new DungeonFloors(biome).PlaceOf(floor);
            if (FloorAssembly.Build(place, theme.Surroundings, unchecked((int)((week * 31) + floor)), parts, joins, dressing, Library.Get) is { } level)
            {
                return (layout, level);
            }
        }

        return (layout!, null);
    }

    private const int Attempts = 16;
    private const long AttemptStride = 1L << 32;

    private static RoomShape? ShapeOf(string name)
    {
        if (!Library.TryGet(name, out var level))
        {
            return null;
        }

        var outline = LevelOutline.Of(level);
        return new RoomShape([.. outline.Exits.Select(side => (RoomSide)(int)side)], outline.Enemies, outline.Loot, outline.Breakables);
    }
}
