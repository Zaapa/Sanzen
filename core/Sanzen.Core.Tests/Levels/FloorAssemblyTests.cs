using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Levels;
using Sanzen.Core.Rules.Dungeon;
using Sanzen.Core.Tests.Rules.Dungeon;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Levels;

// SNZ-170: un piano composto (SNZ-39) dalle stanze vere (SNZ-38) diventa un luogo solo, con ogni stanza al suo posto, le uscite unite che
// combaciano, i muri sulle uscite non usate, i nemici delle specie del piano, il bottino e i distruttibili ai loro punti, l'ingresso e la discesa.
public class FloorAssemblyTests
{
    private static BiomeDef FirstDungeon => LevelSample.Content.Biomes.Get(new BiomeId("primo_dungeon"));

    [Fact]
    public void EveryFloorOfTheFirstDungeon_BecomesAPlace_ForManyWeeks()
    {
        var floors = new DungeonFloors(FirstDungeon);
        for (var week = 1L; week <= 12; week++)
        {
            foreach (var floor in floors.Numbers)
            {
                var (layout, level) = RealRooms.Floor(FirstDungeon, week, floor);

                Assert.NotNull(level);
                Assert.Equal(floors.PlaceOf(floor), level.Name);
                Assert.Single(level.Markers, marker => marker.Kind == LevelMarkerKind.Start);
                Assert.Equal(floors.IsLast(floor) ? 0 : 1, level.Markers.Count(marker => marker.Kind == LevelMarkerKind.Portal));
                Assert.DoesNotContain(level.Markers, marker => marker.Kind == LevelMarkerKind.Exit);
                // All'ultimo piano, in più, il boss del bioma (SNZ-40).
                var boss = floors.IsLast(floor) ? [FirstDungeon.Boss!.Value.Value] : Array.Empty<string>();
                var species = layout.Rooms.SelectMany(room => room.Enemies).Where(one => one is not null).Select(one => one!.Value.Value).Concat(boss).Order(StringComparer.Ordinal);
                Assert.Equal(species, level.Markers.Where(marker => marker.Kind == LevelMarkerKind.Enemy).Select(marker => marker.Id!).Order(StringComparer.Ordinal));
                Assert.Equal(FirstDungeon.ThemeOn(floor)!.Surroundings, level.Surroundings);
            }
        }
    }

    [Fact]
    public void OnlyTheLastFloor_HasTheBoss_InHisRoom_WithTheThresholdOfTheRoomAtTheDoorUsed()
    {
        // SNZ-40: il boss del bioma compare nella sua stanza dell'ultimo piano, al punto «boss» o, senza, al primo punto nemico; la soglia della sala
        // è l'uscita della stanza che il piano usa, col suo lato, e da lì si cammina fino al boss.
        var floors = new DungeonFloors(FirstDungeon);
        foreach (var week in new long[] { 1, 2, 5 })
        {
            foreach (var floor in floors.Numbers)
            {
                var level = RealRooms.Floor(FirstDungeon, week, floor).Level!;
                var kings = level.Markers.Where(marker => marker.Kind == LevelMarkerKind.Enemy && marker.Id == FirstDungeon.Boss!.Value.Value).ToList();
                var thresholds = level.Markers.Where(marker => marker.Kind == LevelMarkerKind.Point && marker.Id == BossPoints.Threshold).ToList();
                if (!floors.IsLast(floor))
                {
                    Assert.Empty(kings);
                    Assert.Empty(thresholds);
                    continue;
                }

                Assert.Single(kings);
                var threshold = Assert.Single(thresholds);
                Assert.NotNull(threshold.Side);
                Assert.True(threshold.Width >= 1);
                var plan = RealRooms.Library.PlanOf(level);
                Assert.Contains(plan.Markers, marker => marker.Kind == LevelMarkerKind.Enemy && marker.Id == FirstDungeon.Boss!.Value.Value);
            }
        }
    }

    // SNZ-40 con SNZ-353: all'ultimo piano la sala del trono dà al boss il suo punto, i quattro rinforzi, il portale della vittoria e la chiusura,
    // che è proprio la soglia da cui si entra; e le otto luci del Buio arrivano al piano col loro gruppo.
    [Fact]
    public void TheThroneRoom_GivesTheBossItsPoints_AndTheClosureIsTheThreshold()
    {
        var floors = new DungeonFloors(FirstDungeon);
        foreach (var week in new long[] { 1, 2, 5 })
        {
            var level = RealRooms.Floor(FirstDungeon, week, floors.Numbers.Last()).Level!;
            var named = level.Markers.Where(marker => marker.Kind == LevelMarkerKind.Point).ToLookup(marker => marker.Id);
            var king = Assert.Single(level.Markers, marker => marker.Kind == LevelMarkerKind.Enemy && marker.Id == FirstDungeon.Boss!.Value.Value);
            var spot = Assert.Single(named[BossPoints.Boss]);
            Assert.Equal((spot.X, spot.Z), (king.X, king.Z));
            Assert.Equal(4, named[BossPoints.Summon].Count());
            Assert.Single(named[BossPoints.Exit]);
            var closure = Assert.Single(named[BossPoints.Closure]);
            var threshold = Assert.Single(named[BossPoints.Threshold]);
            Assert.Equal(threshold.Side, closure.Side);
            Assert.Equal(threshold.Cells, closure.Cells);
            var plan = RealRooms.Library.PlanOf(level);
            Assert.Equal(8, plan.Pieces.Count(piece => piece.Group == BossPoints.DarkGroup && piece.Light is not null));
        }
    }

    [Fact]
    public void TheBoss_StandsOnThePointNamedBoss_WhenTheRoomHasOne()
    {
        var errors = new List<Sanzen.Core.Data.Validation.ContentError>();
        var room = LevelReader.Read("sala.livello", string.Join('\n',
            "sanzen-livello 1", "nome sala", "tipo stanza_boss arena", "ambiente chiuso cera", "dimensioni 4 4 4", "", "legenda", "g grotta_pavimento", "",
            "strato 0", "gggg", "gggg", "gggg", "gggg", "", "marcatori", "uscita sud 1 1 3", "nemico 0 1 0", "punto 2 1 1 boss", "punto 3 1 2 rinforzo"), errors);
        Assert.True(room is not null && errors.Count == 0, string.Join("\n", errors));
        var dressing = new FloorDressing("muro", "pavimento", "soffitto", [], []);
        var parts = new[] { new FloorPart("sala", 0, [null], [], []) { Boss = "re" } };

        var level = FloorAssembly.Build("piano", "cera", 1, parts, [], dressing, _ => room)!;

        var king = Assert.Single(level.Markers, marker => marker.Kind == LevelMarkerKind.Enemy);
        Assert.Equal(("re", 2, 1), (king.Id, king.X, king.Z));
        Assert.Contains(level.Markers, marker => marker.Kind == LevelMarkerKind.Point && marker.Id == BossPoints.Summon && (marker.X, marker.Z) == (3, 2));
    }

    [Fact]
    public void TheSameFloor_IsTheSamePlace_AndTwoFloorsAreDifferent()
    {
        var first = RealRooms.Floor(FirstDungeon, 7, 2).Level!;
        var again = RealRooms.Floor(FirstDungeon, 7, 2).Level!;
        var other = RealRooms.Floor(FirstDungeon, 7, 3).Level!;

        Assert.Equal(Describe(first), Describe(again));
        Assert.NotEqual(Describe(first), Describe(other));
    }

    [Fact]
    public void ThePlace_FollowsTheRulesOfIndoorPlaces_AndFromTheEntranceOneWalksToTheDescent()
    {
        foreach (var floor in new[] { 1, 6, 10 })
        {
            var level = RealRooms.Floor(FirstDungeon, 3, floor).Level!;
            var plan = RealRooms.Library.PlanOf(level);

            Assert.NotNull(LevelEntry.Of(plan));

            // Le regole dei luoghi al chiuso, come per ogni .livello: soffitti, muri senza buchi, corridoi larghi, e si arriva a ogni marcatore
            // che conta, la discesa compresa, camminando dall'inizio. Il piano non ha una tipologia: quella è delle sue stanze.
            var problems = LevelCheck.Check(plan).Where(problem => problem.Code != LevelRuleCodes.RoomType).ToList();
            Assert.True(problems.Count == 0, $"piano {floor}: {string.Join('\n', problems)}");
        }
    }

    [Fact]
    public void FullPoints_HaveTheirThings_AndEmptyOnesNothing()
    {
        var (layout, level) = RealRooms.Floor(FirstDungeon, 5, 1);
        var theme = FirstDungeon.ThemeOn(1)!;
        var table = LevelSample.Content.FloorLoot.All.First(one => one.IsOn(1));
        var breakables = theme.Pieces.BreakablesOrNone.Select(piece => piece.Value).ToList();

        Assert.Equal(layout.Rooms.Sum(room => room.Loot.Count(full => full)), level!.Markers.Count(marker => marker.Kind == LevelMarkerKind.Loot));
        Assert.All(level.Markers.Where(marker => marker.Kind == LevelMarkerKind.Loot), marker =>
        {
            // Dalla SNZ-227 il bottino viene dalla tabella del piano (FloorLootTablesTests).
            Assert.Contains(table.Room!.Concat(table.Prize!), loot => loot.ItemId.Value == marker.Id && loot.Count == marker.Count);
        });
        var placed = level.Markers.Where(marker => marker.Kind == LevelMarkerKind.Breakable).ToList();
        Assert.Equal(layout.Rooms.Sum(room => room.Breakables.Count(full => full)), placed.Count);

        // I distruttibili sono quelli della raccolta (SNZ-34): il marcatore senza oggetto, e nessun pezzo del tema messo sopra.
        Assert.Contains(LevelSample.Content.Gatherings.All, one => one.Kind == GatheringKind.Breakable);
        Assert.All(placed, marker => Assert.Null(marker.Id));
        Assert.DoesNotContain(level.Copies, copy => breakables.Contains(copy.Piece) && placed.Any(marker => copy.X == marker.X + 0.5f && copy.Z == marker.Z + 0.5f));
    }

    [Fact]
    public void WithoutTheGathering_FullBreakablePoints_GetAPieceOfTheTheme()
    {
        var dressing = new FloorDressing("muro_pietra_scura", "pavimento_pietra_scura", "soffitto_pietra_scura", ["vaso"], []);
        var room = RealRooms.Library.Get("rv_ingresso");
        var points = room.Markers.Count(marker => marker.Kind == LevelMarkerKind.Breakable);
        var level = FloorAssembly.Build("prova/piano_1", "roccia_viva", 1,
            [new FloorPart("rv_ingresso", 0, [null, null], [false], [.. Enumerable.Repeat(true, points)])], [], dressing, RealRooms.Library.Get)!;

        var placed = level.Markers.Where(marker => marker.Kind == LevelMarkerKind.Breakable).ToList();
        Assert.Equal(points, placed.Count);
        Assert.All(placed, marker => Assert.Equal("vaso", marker.Id));
        Assert.All(placed, marker => Assert.Contains(level.Copies, copy => copy.Piece == "vaso" && copy.X == marker.X + 0.5f && copy.Z == marker.Z + 0.5f));
    }

    [Fact]
    public void AnExitNobodyUses_IsClosedByTheWall_UpToTheCeiling()
    {
        var entrance = RealRooms.Library.Get("rv_ingresso");
        var dressing = new FloorDressing("muro_pietra_scura", "pavimento_pietra_scura", "soffitto_pietra_scura", [], []);
        var level = FloorAssembly.Build("prova/piano_1", "roccia_viva", 1, [new FloorPart("rv_ingresso", 0, [null, null], [false], [false, false, false])], [], dressing, RealRooms.Library.Get)!;

        // rv_ingresso: uscita nord 10 1 0 e uscita est 21 1 10, larghe 2.
        foreach (var (x, z) in new[] { (10, 0), (11, 0), (21, 10), (21, 11) })
        {
            Assert.Equal(Enumerable.Range(1, entrance.Layers - 1), level.Cells.Where(cell => cell.X == x && cell.Z == z && cell.Piece == "muro_pietra_scura").Select(cell => cell.Layer).Order());
        }
    }

    [Fact]
    public void TwoRoomsJoined_StandWithTheirExitsFacing_AndATunnelOnlyIfNeeded()
    {
        var dressing = new FloorDressing("muro_pietra_scura", "pavimento_pietra_scura", "soffitto_pietra_scura", [], []);
        var parts = new[]
        {
            new FloorPart("rv_ingresso", 0, [], [], []),
            new FloorPart("rv_discesa", 0, [], [], []),
        };

        // L'ingresso esce a nord, la discesa a sud: si attaccano. A nord la discesa non ha uscite.
        var level = FloorAssembly.Build("prova/piano_1", "roccia_viva", 1, parts, [new FloorJoin(0, LevelSide.East, 1, LevelSide.North)], dressing, RealRooms.Library.Get);
        var joined = FloorAssembly.Build("prova/piano_1", "roccia_viva", 1, parts, [new FloorJoin(0, LevelSide.North, 1, LevelSide.South)], dressing, RealRooms.Library.Get)!;

        Assert.Null(level);
        Assert.Equal(22 + 26, joined.Depth);
        Assert.DoesNotContain(joined.Cells, cell => cell.Piece == "soffitto_pietra_scura");
    }

    private static string Describe(Level level) =>
        string.Join('\n', level.Cells.Select(cell => $"{cell.X} {cell.Layer} {cell.Z} {cell.Piece} {cell.Quarter}")
            .Concat(level.Copies.Select(copy => $"{copy.Piece} {copy.X} {copy.Z} {copy.Degrees}"))
            .Concat(level.Markers.Select(marker => $"{marker.Kind} {marker.X} {marker.Z} {marker.Id} {marker.Count}")));
}
