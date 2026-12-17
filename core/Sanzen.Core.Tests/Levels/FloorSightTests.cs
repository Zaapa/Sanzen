using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Levels;
using Sanzen.Core.Rules.Dungeon;
using Sanzen.Core.Tests.Rules.Dungeon;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Levels;

// SNZ-266: di un piano del dungeon si disegnano solo la zona in cui si è e quelle collegate. Le zone sono i rettangoli dei pezzi e dei
// raccordi, coi loro muri; un confine collega un pezzo al suo raccordo, o due pezzi attaccati.
public class FloorSightTests
{
    // Tre stanze in fila, la seconda e la terza unite da un raccordo: 0 | 1 | 3 | 2.
    private static FloorSight Row() => new(40, 10,
        [new SightZone(0, 0, 0, 10, 10), new SightZone(1, 10, 0, 20, 10), new SightZone(2, 30, 0, 40, 10), new SightZone(3, 20, 3, 30, 7)],
        [(0, 1), (1, 3), (3, 2)]);

    [Fact]
    public void APoint_IsInTheZoneOfItsCell_AndOutsideEveryZone_IsNull()
    {
        var sight = Row();

        Assert.Equal(0, sight.ZoneAt(9.9f, 5f));
        Assert.Equal(1, sight.ZoneAt(10f, 5f));
        Assert.Equal(3, sight.ZoneAt(25f, 3f));
        Assert.Null(sight.ZoneAt(25f, 1f));
        Assert.Null(sight.ZoneAt(-0.5f, 5f));
        Assert.Null(sight.ZoneAt(float.NaN, 5f));

        // Sul bordo di fuori di una zona, quella a mezza cella.
        Assert.Equal(2, sight.ZoneNear(40f, 5f));
        Assert.Null(sight.ZoneNear(25f, 1f));
    }

    [Fact]
    public void FromAZone_OneSeesItAndTheZonesUpToTheDepth_FromTwoZonesBoth()
    {
        var sight = Row();

        Assert.Equal([0], sight.Seen([0], 0).Order());
        Assert.Equal([0, 1], sight.Seen([0], 1).Order());
        Assert.Equal([0, 1, 3], sight.Seen([0], 2).Order());
        Assert.Equal([1, 2, 3], sight.Seen([3], 1).Order());
        Assert.Equal([0, 1, 2, 3], sight.Seen([0, 2], 1).Order());
    }

    // Tre stanze in fila con le porte allineate, e una quarta chiusa da un muro pieno: 0 | 1 | 2 || 3.
    private static FloorSight Walled()
    {
        var sight = new FloorSight(40, 10,
            [new SightZone(0, 0, 0, 10, 10), new SightZone(1, 10, 0, 20, 10), new SightZone(2, 20, 0, 30, 10), new SightZone(3, 30, 0, 40, 10)],
            [(0, 1), (1, 2), (2, 3)]);
        static LevelBox Wall(float x, float z0, float z1) => new(x, 0f, z0, x + 1f, 7f, z1, true, true, false, false);
        LevelBox[] walls = [Wall(10f, 0f, 4f), Wall(10f, 6f, 10f), Wall(20f, 0f, 4f), Wall(20f, 6f, 10f), Wall(30f, 0f, 10f),
            new(12f, 0f, 1f, 13f, 0.8f, 2f, true, true, false, false), new(14f, 3.5f, 4f, 15f, 5f, 6f, false, true, false, false)];
        return sight.Seeing(walls, 100f);
    }

    [Fact]
    public void WithTheSightLines_OneSeesTheZonesInALineThroughTheDoors_NotThoseBehindAFullWall()
    {
        var sight = Walled();

        // Da 0, per le due porte, si vede dentro 2 anche a zero collegamenti; la 3 sta dietro un muro pieno, anche se è collegata alla 2.
        Assert.Equal([0, 1, 2], sight.Seen([0], 0).Order());
        Assert.Equal([0, 1, 2, 3], sight.Seen([2], 1).Order());
        Assert.Equal([2, 3], sight.Seen([3], 1).Order());

        // Un sasso basso e una trave sopra la testa non fermano lo sguardo; il muro sì.
        Assert.Contains(1, sight.Seen([0], 0));
    }

    [Fact]
    public void FromOutsideEveryZone_OneSeesEverything()
    {
        Assert.Equal([0, 1, 2, 3], Row().Seen([0, null], 0).Order());
    }

    [Fact]
    public void EveryRealFloor_HasZonesThatHoldEveryPiece_WithoutOverlapping_AllLinkedFromTheEntrance()
    {
        var biome = LevelSample.Content.Biomes.Get(new BiomeId("primo_dungeon"));
        var floors = new DungeonFloors(biome);
        foreach (var week in new long[] { 1, 2, 9 })
        {
            foreach (var floor in floors.Numbers)
            {
                var born = RealRooms.Born(biome, week, floor)!;
                var (sight, level) = (born.Sight, born.Level);
                var label = $"settimana {week}, piano {floor}";

                // Un pezzo e un raccordo per zona, e nessuna sopra un'altra.
                Assert.True(sight.Zones.Count >= born.Layout.Rooms.Count, label);
                foreach (var zone in sight.Zones)
                {
                    Assert.Equal(zone.Id, sight.ZoneAt(zone.X0 + 0.5f, zone.Z0 + 0.5f));
                    Assert.Equal(zone.Id, sight.ZoneAt(zone.X1 - 0.5f, zone.Z1 - 0.5f));
                    Assert.DoesNotContain(sight.Zones, other => other.Id != zone.Id && other.X0 < zone.X1 && zone.X0 < other.X1 && other.Z0 < zone.Z1 && zone.Z0 < other.Z1);
                }

                // Ogni cella e ogni copia del luogo sta in una zona: niente resta sempre acceso o sempre spento.
                var cells = level.Cells.Where(cell => sight.ZoneAt(cell.X + 0.5f, cell.Z + 0.5f) is null).Select(cell => (cell.X, cell.Z)).Distinct().ToList();
                Assert.True(cells.Count == 0, $"{label}: {cells.Count} celle fuori dalle zone, come {string.Join(' ', cells.Take(5))}");
                var copies = level.Copies.Where(copy => sight.ZoneNear(copy.X, copy.Z) is null).ToList();
                Assert.True(copies.Count == 0, $"{label}: {copies.Count} copie fuori dalle zone, come {string.Join(' ', copies.Take(3))}");

                // Dall'ingresso, a passi di un collegamento, si arriva a ogni zona: i confini ci sono tutti.
                var start = level.Markers.Single(marker => marker.Kind == LevelMarkerKind.Start);
                Assert.Equal(0, sight.ZoneAt(start.X + 0.5f, start.Z + 0.5f));
                Assert.Equal(sight.Zones.Count, sight.Seen([0], sight.Zones.Count).Count);
            }
        }
    }
}
