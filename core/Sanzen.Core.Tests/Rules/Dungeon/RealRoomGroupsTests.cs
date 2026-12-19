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
    public void AVariantThatIsNotThere_FallsBackToItsRoom()
    {
        Assert.Equal("rv_anse_v1", RealRooms.VariantOf("rv_anse", 1));
        Assert.Equal("rv_anse", RealRooms.VariantOf("rv_anse", 0));
        Assert.Equal("rv_anse", RealRooms.VariantOf("rv_anse", 9));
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
        // SNZ-171: la stanza di riposo del piano 6 viene da roccia viva, finché cera non ha le sue.
        Assert.All(sixth.Value.Rooms.Where(room => room.Role != RoomRole.Rest), room => Assert.Equal("cera", room.Group));
        Assert.Equal("rv_ingresso", first.Value.Rooms[0].Piece);
        Assert.Equal("cr_ingresso", sixth.Value.Rooms[0].Piece);
        Assert.Equal("rv_discesa", first.Value.Rooms[first.Value.Goal].Piece);
        Assert.Empty(FloorRules.Check(first.Value, groups, LevelSample.Content.Parameters.Dungeon.Floor, FirstDungeon));
        Assert.Empty(FloorRules.Check(sixth.Value, groups, LevelSample.Content.Parameters.Dungeon.Floor, FirstDungeon));
    }
}

/// <summary>
/// I gruppi di stanze e i piani veri dai file del gioco (SNZ-170), con <see cref="DungeonFloorBirth"/>, lo stesso che usa il gioco
/// (<c>gioco/src/World/DungeonFloorPlaces.cs</c>): qui si danno solo i file.
/// </summary>
internal static class RealRooms
{
    private static readonly Lazy<LevelLibrary> Loaded = new(() => LevelLibrary.Load(LevelCheckTests.GameFiles, LevelSample.Content).Value);

    private static readonly Lazy<DungeonFloorBirth> Birth = new(() => new DungeonFloorBirth(
        SimulationBuilder.CreateStandard(LevelSample.Content).Build(),
        Loaded.Value,
        name => Path.Combine(RepositoryPaths.Root, "gioco", "livelli", "stanze", name, "gruppo.json") is var path && File.Exists(path) ? File.ReadAllText(path) : null));

    public static LevelLibrary Library => Loaded.Value;

    public static string VariantName(string piece, int variant) => DungeonFloorBirth.VariantName(piece, variant);

    public static string VariantOf(string piece, int variant) => Birth.Value.VariantOf(piece, variant);

    public static Sanzen.Core.Common.Result<RoomGroup> Group(string name) => Birth.Value.Group(name);

    public static IReadOnlyList<RoomGroup> Groups(BiomeDef biome) => [.. biome.Themes.Select(theme => Group(theme.RoomGroup).Value)];

    /// <summary>Il piano <paramref name="floor"/> della settimana <paramref name="week"/>, come lo fa nascere il gioco.</summary>
    public static BornFloor? Born(BiomeDef biome, long week, int floor) =>
        Birth.Value.Floor(biome, week, floor) is { IsSuccess: true } born ? born.Value : null;

    /// <summary>Il piano <paramref name="floor"/> della settimana <paramref name="week"/>, come lo fa nascere il gioco.</summary>
    public static (FloorLayout Layout, Level? Level) Floor(BiomeDef biome, long week, int floor) =>
        Birth.Value.Floor(biome, week, floor) is { IsSuccess: true } born ? (born.Value.Layout, born.Value.Level) : (null!, null);
}
