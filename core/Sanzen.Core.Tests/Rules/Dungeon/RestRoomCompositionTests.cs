using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Levels;
using Sanzen.Core.Rules.Dungeon;
using Sanzen.Core.Tests.Levels;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Rules.Dungeon;

// SNZ-171 (DG-13): in ogni piano c'è esattamente una stanza di riposo, messa dal seme fuori dal percorso principale ma raggiungibile dall'ingresso.
// Viene dal gruppo del tema del piano o, se non ne ha, dal primo tema del bioma che ne ha una (cera prende quelle di roccia viva).
public class RestRoomCompositionTests
{
    private static readonly RoomGraphComposer Composer = new(SampleRooms.Parameters);

    // Il gruppo di prova con una stanza di riposo, attaccabile ai corridoi.
    private static RoomGroup WithRest(string name) => new(name,
    [
        .. SampleRooms.GroupNamed(name).Pieces.Select(piece => piece.Role == RoomRole.Corridor ? piece with { Neighbors = [.. piece.Neighbors, RoomRole.Rest] } : piece),
        new RoomPiece("bivacco", RoomRole.Rest, false, [RoomRole.Corridor], [], 1, new RoomShape([RoomSide.North, RoomSide.South], 0, 0, 0)),
    ]);

    private static BiomeDef FirstDungeon => LevelSample.Content.Biomes.Get(new BiomeId("primo_dungeon"));

    [Fact]
    public void EveryFloor_HasExactlyOneRestRoom_OffTheMainPath_ReachableFromTheEntrance()
    {
        var group = WithRest("gruppo_prova");
        Assert.Empty(group.Problems(SampleRooms.Parameters));
        for (var seed = 1; seed <= 300; seed++)
        {
            var floor = 1 + (seed % SampleRooms.Biome.Floors);
            var result = Composer.Compose(new FloorSeed(seed * 7919L, floor), SampleRooms.Biome, [group]);

            Assert.True(result.IsSuccess, $"seme {seed}: {string.Join('\n', result.Errors)}");
            var layout = result.Value;
            Assert.Empty(FloorRules.Check(layout, [group], SampleRooms.Parameters, SampleRooms.Biome));
            var rest = Assert.Single(layout.Rooms, room => room.Role == RoomRole.Rest);
            Assert.False(rest.OnMainPath);
            Assert.DoesNotContain(rest.Index, layout.MainPath);
            Assert.NotEmpty(layout.WayFromEntrance(rest.Index));
            Assert.All(rest.Enemies, species => Assert.Null(species));
        }
    }

    [Fact]
    public void AThemeWithoutRestRooms_TakesTheOneOfTheFirstThemeThatHasIt()
    {
        var biome = SampleRooms.Themed("a", "b");
        IReadOnlyList<RoomGroup> groups = [WithRest("a"), SampleRooms.GroupNamed("b")];

        var sixth = Composer.Compose(new FloorSeed(42, 6), biome, groups);

        Assert.True(sixth.IsSuccess, string.Join('\n', sixth.Errors));
        Assert.Equal("a", Assert.Single(sixth.Value.Rooms, room => room.Role == RoomRole.Rest).Group);
        Assert.All(sixth.Value.Rooms.Where(room => room.Role is not (RoomRole.Rest or RoomRole.Corridor)), room => Assert.Equal("b", room.Group));
        Assert.Empty(FloorRules.Check(sixth.Value, groups, SampleRooms.Parameters, biome));
    }

    [Fact]
    public void ABiomeWithoutRestRooms_StillComposes_WithoutOne()
    {
        var result = Composer.Compose(new FloorSeed(42, 3), SampleRooms.Biome, [SampleRooms.Group]);

        Assert.True(result.IsSuccess, string.Join('\n', result.Errors));
        Assert.DoesNotContain(result.Value.Rooms, room => room.Role == RoomRole.Rest);
    }

    [Fact]
    public void AFloorWithTwoRestRooms_BreaksTheRules()
    {
        var group = WithRest("gruppo_prova");
        var layout = Composer.Compose(new FloorSeed(42, 3), SampleRooms.Biome, [group]).Value;
        var prize = layout.Rooms.First(room => room.Role is RoomRole.Reward or RoomRole.Secret);
        var broken = layout with { Rooms = [.. layout.Rooms.Select(room => room.Index == prize.Index ? room with { Role = RoomRole.Rest } : room)] };

        Assert.Contains(FloorRules.Check(broken, [group], SampleRooms.Parameters, SampleRooms.Biome), problem => problem.Contains("Rest", StringComparison.Ordinal));
    }

    [Fact]
    public void ARestRoomWithFights_IsAProblemOfTheGroup()
    {
        var group = new RoomGroup("g", [.. WithRest("g").Pieces.Select(piece => piece.Role == RoomRole.Rest ? piece with { Fight = true } : piece)]);

        Assert.Contains(group.Problems(SampleRooms.Parameters), error => error.Detail.Contains("stanza di riposo", StringComparison.Ordinal));
    }

    // Correzione 1 del verdetto 2202: la stanza di riposo non cambia i piani di prima. Ogni piano nasce due volte dai file veri, coi gruppi di oggi
    // e coi gruppi senza le voci «rest» (il gioco di prima): stesso seme, stesse stanze, stesso angolo, stessi marcatori fuori dal riparo, coi
    // loro bottini e rompibili; e la stanza di riposo c'è.
    [Theory]
    [InlineData(1L)]
    [InlineData(2L)]
    [InlineData(3L)]
    [InlineData(11L)]
    [InlineData(20261217L)]
    public void TheRestRoom_LeavesTheRestOfTheFloorAsItWas(long week)
    {
        for (var floor = 1; floor <= FirstDungeon.Floors; floor++)
        {
            var now = RealRooms.Born(FirstDungeon, week, floor);
            var before = WithoutRestRooms.Value.Floor(FirstDungeon, week, floor);

            Assert.True(before.IsSuccess && now is not null, $"settimana {week}, piano {floor}");
            var old = before.Value;
            Assert.Equal(old.Layout.Seed, now.Layout.Seed);
            Assert.Equal(old.Layout.Describe(), (now.Layout with
            {
                Rooms = [.. now.Layout.Rooms.Where(room => room.Role != RoomRole.Rest)],
                Links = [.. now.Layout.Links.Where(link => now.Layout.Rooms[link.From].Role != RoomRole.Rest && now.Layout.Rooms[link.To].Role != RoomRole.Rest)],
            }).Describe());
            Assert.Single(now.Layout.Rooms, room => room.Role == RoomRole.Rest);
            var shelter = now.Rest.ToHashSet();
            static string Mark(LevelMarker marker) => $"{marker.Kind} {marker.X} {marker.Layer} {marker.Z} {marker.Id} {marker.Count}";
            Assert.Equal(
                old.Level.Markers.Select(Mark).Order(StringComparer.Ordinal),
                now.Level.Markers.Where(marker => !shelter.Contains((marker.X, marker.Z))).Select(Mark).Order(StringComparer.Ordinal));

            // La mappa salvata vale ancora: le zone di prima hanno gli stessi numeri; cambia solo la stanza che apriva la sua uscita, ora aperta.
            Assert.Equal(old.Chart.Areas.Select(area => (area.Id, area.Kind)), now.Chart.Areas.Take(old.Chart.Areas.Count).Select(area => (area.Id, area.Kind)));
        }
    }

    private static readonly Lazy<Sanzen.Core.Sim.DungeonFloorBirth> WithoutRestRooms = new(() => new Sanzen.Core.Sim.DungeonFloorBirth(
        Sanzen.Core.Sim.SimulationBuilder.CreateStandard(LevelSample.Content).Build(),
        RealRooms.Library,
        name => Path.Combine(RepositoryPaths.Root, "gioco", "livelli", "stanze", name, "gruppo.json") is var path && File.Exists(path)
            ? string.Join('\n', File.ReadAllLines(path).Where(line => !line.Contains("\"role\": \"rest\"", StringComparison.Ordinal)))
            : null));

    // I piani veri, nati come li fa nascere il gioco: la stanza di riposo c'è in tutti e dieci, coi pezzi di roccia viva; il suo pavimento
    // (BornFloor.Rest) contiene il punto d'estrazione e le soglie, e nessun punto nemico.
    [Fact]
    public void EveryRealFloor_HasOneRestRoom_WithItsExtractionPointInside()
    {
        for (var floor = 1; floor <= FirstDungeon.Floors; floor++)
        {
            var born = RealRooms.Born(FirstDungeon, 20261219, floor);

            Assert.NotNull(born);
            var rest = Assert.Single(born.Layout.Rooms, room => room.Role == RoomRole.Rest);
            Assert.False(rest.OnMainPath, $"piano {floor}");
            Assert.Equal("roccia_viva", rest.Group);
            Assert.StartsWith("rv_", rest.Piece, StringComparison.Ordinal);
            var cells = born.Rest.ToHashSet();
            Assert.NotEmpty(cells);
            var extraction = Assert.Single(born.Level.Markers, marker => marker.Kind == LevelMarkerKind.Point && marker.Id == RestPoints.Extraction);
            Assert.Contains((extraction.X, extraction.Z), cells);
            var thresholds = born.Level.Markers.Where(marker => marker.Kind == LevelMarkerKind.Point && marker.Id == RestPoints.Threshold).ToList();
            Assert.NotEmpty(thresholds);
            Assert.All(thresholds, marker => Assert.Contains((marker.X, marker.Z), cells));
            Assert.DoesNotContain(born.Level.Markers, marker => marker.Kind == LevelMarkerKind.Enemy && cells.Contains((marker.X, marker.Z)));
        }
    }
}
