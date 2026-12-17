using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Levels;
using Sanzen.Core.Rules.Dungeon;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Rules.Dungeon;

// SNZ-243: la mappa del dungeon che si scrive esplorando. Ogni piano nasce con la forma della sua mappa (le zone: i pezzi, i raccordi e le
// zone segrete divise alla fenditura; i segni: l'ingresso e la discesa); la mappa del gruppo tiene le zone in cui qualcuno è entrato, per
// piano, finché il seme della settimana non cambia.
public class DungeonChartsTests
{
    private const string Dungeon = "primo_dungeon";

    private static BiomeDef FirstDungeon => LevelSample.Content.Biomes.Get(new BiomeId(Dungeon));

    [Fact]
    public void EveryFloor_HasItsChart_WithEveryWalkableCellInOneArea_AndTheEntranceAndTheDescent()
    {
        var floors = new DungeonFloors(FirstDungeon);
        foreach (var week in new long[] { 1, 2, 9 })
        {
            foreach (var floor in floors.Numbers)
            {
                var born = RealRooms.Born(FirstDungeon, week, floor)!;
                var chart = born.Chart;

                Assert.Equal((born.Level.Width, born.Level.Depth), (chart.Width, chart.Depth));
                Assert.All(chart.Areas, area => Assert.NotEmpty(area.Cells));
                Assert.Equal(chart.Areas.Count, chart.Areas.Select(area => area.Id).Distinct().Count());
                Assert.Equal(Enumerable.Range(0, chart.Areas.Count), chart.Areas.Select(area => area.Id));

                // Dall'inizio, dove si arriva, si è nella prima zona: l'ingresso.
                var start = born.Level.Markers.Single(marker => marker.Kind == LevelMarkerKind.Start);
                Assert.Equal(0, chart.AreaAt(start.X + 0.5f, start.Z + 0.5f));
                Assert.Single(chart.Marks, mark => mark.Kind == ChartMarkKind.Entrance && mark.Area == 0);
                Assert.Equal(floors.IsLast(floor) ? 0 : 1, chart.Marks.Count(mark => mark.Kind == ChartMarkKind.Descent));

                // Ogni cella del pavimento sta in una zona: nessun pezzo del piano manca alla mappa.
                var floorCells = born.Level.Cells.Where(cell => cell.Layer == 0).Select(cell => (cell.X, cell.Z)).Distinct().ToList();
                var missing = floorCells.Where(cell => chart.AreaAt(cell.X + 0.5f, cell.Z + 0.5f) is null && !IsClosedDoor(born.Level, cell)).ToList();
                Assert.True(missing.Count == 0, $"settimana {week}, piano {floor}: {missing.Count} celle fuori dalla mappa, come {string.Join(' ', missing.Take(5))}");
                Assert.Equal(born.Layout.Rooms.Count(room => room.Role == RoomRole.Secret), chart.Areas.Count(area => area.Kind == ChartAreaKind.Secret));
            }
        }
    }

    [Fact]
    public void ASecretZone_IsSplitAtItsCrack_AndTheLootIsAllBehindIt()
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var floors = new DungeonFloors(FirstDungeon);
        for (var week = 1L; week <= 12 && seen.Count < 4; week++)
        {
            foreach (var floor in floors.Numbers)
            {
                var born = RealRooms.Born(FirstDungeon, week, floor)!;
                var loot = born.Level.Markers.Where(marker => marker.Kind == LevelMarkerKind.Loot).Select(marker => (marker.X, marker.Z)).ToHashSet();
                foreach (var secret in born.Chart.Areas.Where(area => area.Kind == ChartAreaKind.Secret))
                {
                    // La parte che si vede dall'uscita è la zona appena prima: una stanza, che non ha bottino; quella nascosta lo ha tutto.
                    var front = born.Chart.Areas[secret.Id - 1];
                    Assert.Equal(ChartAreaKind.Room, front.Kind);
                    Assert.DoesNotContain(front.Cells, loot.Contains);
                    Assert.Contains(secret.Cells, loot.Contains);
                    Assert.True(front.Cells.Count >= 4, $"la parte davanti di una zona segreta ha {front.Cells.Count} celle");
                    Assert.True(secret.Cells.Count > front.Cells.Count / 4, $"la parte nascosta ha {secret.Cells.Count} celle");
                }

                seen.UnionWith(born.Layout.Rooms.Where(room => room.Role == RoomRole.Secret).Select(room => room.Piece));
            }
        }

        Assert.Equal(4, seen.Count);
    }

    [Fact]
    public void Split_KeepsTheCrackBehind_AndWithoutACrackHidesEverything()
    {
        // Una tasca 3 × 3 con l'uscita in basso, una fenditura di due celle a sinistra e di là una camera col bottino.
        //   z0  CCC.PPP
        //   z1  CCCFPPP
        //   z2  CCCFPPP
        //   z3  .....D.
        var cells = new List<(int X, int Z)>();
        for (var z = 0; z < 3; z++)
        {
            cells.AddRange([(0, z), (1, z), (2, z), (4, z), (5, z), (6, z)]);
        }

        cells.AddRange([(3, 1), (3, 2), (5, 3)]);
        var (front, back) = FloorChart.Split(cells, [(5, 3)], [(0, 0)]);

        Assert.Equal(10, front.Length);
        Assert.Contains((5, 3), front);
        Assert.Contains((3, 1), back);
        Assert.Contains((3, 2), back);
        Assert.Contains((0, 0), back);

        // Senza la fenditura (la camera attaccata alla tasca) non c'è niente da staccare: tutto resta nascosto.
        var open = cells.Concat([(3, 0)]).ToList();
        var whole = FloorChart.Split(open, [(5, 3)], [(0, 0)]);
        Assert.Empty(whole.Front);
        Assert.Equal(open.Count, whole.Back.Length);
    }

    [Fact]
    public void TheGroupMap_WritesAnAreaOnce_PerFloor_AndForgetsItAfterTheReset()
    {
        var charts = new DungeonCharts();

        Assert.True(charts.Reveal(Dungeon, 1, 1, 0));
        Assert.False(charts.Reveal(Dungeon, 1, 1, 0));
        Assert.True(charts.Reveal(Dungeon, 1, 1, 3));
        Assert.True(charts.Reveal(Dungeon, 1, 2, 0));
        Assert.False(charts.Reveal(Dungeon, 1, 2, -1));

        Assert.Equal([0, 3], charts.Known(Dungeon, 1, 1));
        Assert.Equal([0], charts.Known(Dungeon, 1, 2));
        Assert.Empty(charts.Known(Dungeon, 1, 3));

        // Col seme nuovo i piani sono altri: la mappa della settimana prima non vale, e la prima zona scritta la ricomincia.
        Assert.Empty(charts.Known(Dungeon, 2, 1));
        Assert.True(charts.Reveal(Dungeon, 2, 1, 5));
        Assert.Equal([5], charts.Known(Dungeon, 2, 1));
        Assert.Empty(charts.Known(Dungeon, 2, 2));
        Assert.Empty(charts.Known(Dungeon, 1, 1));
    }

    [Fact]
    public void TheGroupMap_IsWrittenAndReadBack_AsItWas()
    {
        var charts = new DungeonCharts();
        charts.Reveal(Dungeon, 4, 2, 7);
        charts.Reveal(Dungeon, 4, 1, 2);
        charts.Reveal(Dungeon, 4, 1, 1);
        charts.Reveal("altro", 9, 1, 0);

        var copy = new DungeonCharts();
        copy.Replace(charts.All);

        Assert.Equal(
            [new DungeonChartRecord("altro", 9, [new FloorChartRecord(1, [0])]), new DungeonChartRecord(Dungeon, 4, [new FloorChartRecord(1, [1, 2]), new FloorChartRecord(2, [7])])],
            copy.All, new RecordComparer());
        Assert.Equal([1, 2], copy.Known(Dungeon, 4, 1));

        copy.Replace([new DungeonChartRecord(Dungeon, 4, [new FloorChartRecord(1, [-3, 4])])]);
        Assert.Equal([4], copy.Known(Dungeon, 4, 1));
        Assert.Empty(copy.Known("altro", 9, 1));
    }

    // Si disegna solo ciò che è scritto: le stanze e i corridoi in cui qualcuno è entrato, coi segni delle loro zone; la zona segreta solo
    // quando la sua parte nascosta è scritta. Verso una zona non scritta il lato resta aperto, verso la roccia c'è il muro.
    [Fact]
    public void TheView_DrawsOnlyWhatIsWritten_AndTheSecretOnlyOnceFound()
    {
        var chart = new FloorChart(8, 3,
            [
                new ChartArea(0, ChartAreaKind.Room, [(0, 1), (1, 1)]),
                new ChartArea(1, ChartAreaKind.Corridor, [(2, 1), (3, 1)]),
                new ChartArea(2, ChartAreaKind.Room, [(4, 1), (5, 1)]),
                new ChartArea(3, ChartAreaKind.Secret, [(5, 0)]),
            ],
            [new ChartMark(ChartMarkKind.Entrance, 0, 0, 1), new ChartMark(ChartMarkKind.Descent, 2, 5, 1)]);

        Assert.True(chart.View([]).IsEmpty);
        Assert.Empty(chart.View([]).Marks);

        var first = chart.View([0]);
        Assert.Equal([(0, 1, ChartAreaKind.Room), (1, 1, ChartAreaKind.Room)], first.Cells);
        Assert.Equal((0, 1, 1, 1), first.Bounds);
        Assert.Contains((1, 1, RoomSide.North), first.Walls);
        Assert.Contains((0, 1, RoomSide.West), first.Walls);
        Assert.DoesNotContain((1, 1, RoomSide.East), first.Walls); // di là c'è il corridoio, ancora da scrivere
        Assert.Equal([ChartMarkKind.Entrance], first.Marks.Select(mark => mark.Kind));

        var later = chart.View([0, 1, 2]);
        Assert.DoesNotContain(later.Cells, cell => cell.Kind == ChartAreaKind.Secret);
        Assert.Contains((5, 1, RoomSide.North), later.Walls); // la fenditura non si tradisce: si disegna come la roccia
        Assert.Contains(later.Marks, mark => mark.Kind == ChartMarkKind.Descent);

        var found = chart.View([0, 1, 2, 3]);
        Assert.Contains((5, 0, ChartAreaKind.Secret), found.Cells);
        Assert.Equal((0, 0, 5, 1), found.Bounds);
        Assert.DoesNotContain((5, 1, RoomSide.North), found.Walls);
    }

    [Fact]
    public void AreaAt_IsNullOffTheFloor()
    {
        var chart = new FloorChart(4, 4, [new ChartArea(0, ChartAreaKind.Room, [(1, 1), (2, 1)])], []);

        Assert.Equal(0, chart.AreaAt(1.2f, 1.9f));
        Assert.Equal(0, chart.AreaAt(2.99f, 1f));
        Assert.Null(chart.AreaAt(0.5f, 0.5f));
        Assert.Null(chart.AreaAt(-0.5f, 1.5f));
        Assert.Null(chart.AreaAt(9f, 1f));
        Assert.Null(chart.AreaAt(float.NaN, 1f));
    }

    // Un'uscita non usata è chiusa dal muro dallo strato 1: la sua cella di pavimento non è della mappa.
    private static bool IsClosedDoor(Level level, (int X, int Z) cell) =>
        level.Cells.Any(other => other.Layer == 1 && other.X == cell.X && other.Z == cell.Z);

    private sealed class RecordComparer : IEqualityComparer<DungeonChartRecord>
    {
        public bool Equals(DungeonChartRecord? x, DungeonChartRecord? y) =>
            x is not null && y is not null && x.Dungeon == y.Dungeon && x.Week == y.Week
            && x.Floors.Select(floor => $"{floor.Floor}:{string.Join(',', floor.Areas)}").SequenceEqual(y.Floors.Select(floor => $"{floor.Floor}:{string.Join(',', floor.Areas)}"));

        public int GetHashCode(DungeonChartRecord obj) => obj.Dungeon.GetHashCode(StringComparison.Ordinal);
    }
}
