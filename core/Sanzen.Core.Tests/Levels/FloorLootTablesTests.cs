using System.Text.Json;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Levels;
using Sanzen.Core.Rules.Dungeon;
using Sanzen.Core.Tests.Rules.Dungeon;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Levels;

// SNZ-227: il bottino di un piano viene dalla tabella del suo piano in bottino_piani.json: i punti delle stanze dalla tabella `room`, quelli
// della zona segreta (e del vicolo col premio) dalla tabella `prize`. Le due tabelle di un piano non hanno pile in comune, quindi dal luogo
// si conta quanti punti vengono dall'una e quanti dall'altra.
public class FloorLootTablesTests
{
    private static BiomeDef FirstDungeon => LevelSample.Content.Biomes.Get(new BiomeId("primo_dungeon"));

    [Theory]
    [InlineData(1)]
    [InlineData(8)]
    public void ThePointsOfAFloor_ComeFromItsTable_AndTheSecretOnesFromThePrize(int floor)
    {
        var (room, prize) = TablesOf(floor);
        Assert.Empty(room.Intersect(prize));
        for (var week = 1L; week <= 6; week++)
        {
            var (layout, level) = RealRooms.Floor(FirstDungeon, week, floor);
            var points = Loot(level!);
            var prized = layout.Rooms.Where(one => one.Role is RoomRole.Secret or RoomRole.Reward).Sum(one => one.Loot.Count(full => full));
            var normal = layout.Rooms.Where(one => one.Role is not (RoomRole.Secret or RoomRole.Reward)).Sum(one => one.Loot.Count(full => full));

            Assert.Contains(layout.Rooms, one => one.Role == RoomRole.Secret && one.Loot.Any(full => full));
            Assert.Equal(normal, points.Count(room.Contains));
            Assert.Equal(prized, points.Count(prize.Contains));
        }
    }

    [Fact]
    public void TheFirstFloorAndTheEighth_GiveDifferentLoot_AndTheSameSeedTheSameLoot()
    {
        var first = Loot(RealRooms.Floor(FirstDungeon, 4, 1).Level!);
        var again = Loot(RealRooms.Floor(FirstDungeon, 4, 1).Level!);
        var eighth = Loot(RealRooms.Floor(FirstDungeon, 4, 8).Level!);

        var (room, prize) = TablesOf(1);

        Assert.Equal(first, again);
        Assert.NotEmpty(first);
        Assert.Contains(eighth, pile => !room.Contains(pile) && !prize.Contains(pile));
    }

    private static List<(string Item, int Count)> Loot(Level level) =>
        [.. level.Markers.Where(marker => marker.Kind == LevelMarkerKind.Loot).Select(marker => (marker.Id!, marker.Count))];

    // Le due tabelle del piano, lette dal file come le scrive il level designer.
    private static (HashSet<(string, int)> Room, HashSet<(string, int)> Prize) TablesOf(int floor)
    {
        using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(RepositoryPaths.GameData, "bottino_piani.json")));
        var entry = document.RootElement.GetProperty("entries").EnumerateArray()
            .First(one => one.GetProperty("floors")[0].GetInt32() <= floor && floor <= one.GetProperty("floors")[1].GetInt32());
        return (Table(entry.GetProperty("room")), Table(entry.GetProperty("prize")));
    }

    private static HashSet<(string, int)> Table(JsonElement table) =>
        [.. table.EnumerateArray().Select(one => (one.GetProperty("itemId").GetString()!, one.GetProperty("count").GetInt32()))];
}
