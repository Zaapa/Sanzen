using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Rules.Dungeon;
using Sanzen.Core.Sim;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Rules.Dungeon;

// SNZ-170 (DG-02): il dungeon ha i piani della sua definizione, ognuno composto dal seme della settimana e dal suo numero; ogni piano
// tranne l'ultimo porta al piano dopo dal passaggio, l'ultimo ha il boss; dall'ingresso del piano 1 si esce nella regione. Le stanze
// sono quelle di prova finché non arrivano le vere (SNZ-38).
public class DungeonFloorsTests
{
    private const long Week = 20261216;

    private static readonly Lazy<ContentDb> Real = new(() => ContentLoader.Load(new DirectoryContentSource(RepositoryPaths.GameData)).Value);

    private static BiomeDef FirstDungeon => Real.Value.Biomes.Get(new BiomeId("primo_dungeon"));

    [Fact]
    public void RealData_TheFirstDungeon_HasTheFloorsOfItsDefinition()
    {
        var floors = new DungeonFloors(FirstDungeon);

        Assert.Equal(10, floors.Count);
        Assert.Equal(FirstDungeon.Floors, floors.Count);
        Assert.Equal(Enumerable.Range(1, 10), floors.Numbers);
    }

    [Fact]
    public void TheFloorsOfAWeek_AreAllDifferent_AndEachIsTheSameAtEveryReturn()
    {
        var floors = new DungeonFloors(FirstDungeon);

        var first = floors.Numbers.Select(floor => Compose(floor)).ToList();
        var again = floors.Numbers.Reverse().Select(floor => Compose(floor)).Reverse().ToList();

        Assert.Equal(floors.Count, first.Distinct(StringComparer.Ordinal).Count());
        Assert.Equal(first, again);

        // Una settimana dopo, lo stesso piano è un altro.
        Assert.NotEqual(first[0], Compose(1, Week + 1));
    }

    [Fact]
    public void EveryFloorButTheLast_HasThePassage_ReachableFromTheEntrance_AndTheLastTheBoss()
    {
        var floors = new DungeonFloors(FirstDungeon);
        var simulation = SimulationBuilder.CreateStandard(Real.Value).Build();

        foreach (var floor in floors.Numbers)
        {
            var layout = simulation.ComposeFloor(new FloorSeed(Week, floor), FirstDungeon, RoomGraphComposerTests.RealGroups(FirstDungeon)).Value;
            var expected = floors.IsLast(floor) ? RoomRole.Boss : RoomRole.Passage;

            var goal = layout.Rooms[layout.Goal];
            Assert.Equal(expected, goal.Role);
            Assert.DoesNotContain(layout.Rooms, room => room.Role == (expected == RoomRole.Boss ? RoomRole.Passage : RoomRole.Boss));
            var way = layout.WayFromEntrance(layout.Goal);
            Assert.Equal(0, way[0]);
            Assert.Equal(layout.Goal, way[^1]);
            for (var step = 1; step < way.Count; step++)
            {
                Assert.Contains(layout.Links, link => (link.From, link.To) == (way[step - 1], way[step]) || (link.From, link.To) == (way[step], way[step - 1]));
            }
        }
    }

    [Fact]
    public void ThePassage_LeadsToTheNextFloor_TheLastHasNone_AndOnlyFloor1GoesOutToTheRegion()
    {
        var floors = new DungeonFloors(SampleRooms.Biome with { Floors = 3, Themes = [SampleRooms.Theme("tema", 1, 3, "gruppo_prova")] });

        Assert.Equal([2, 3, (int?)null], floors.Numbers.Select(floors.After));
        Assert.Null(floors.After(0));
        Assert.Null(floors.After(4));
        Assert.Equal([true, false, false], floors.Numbers.Select(floors.ExitsToRegion));
        Assert.False(floors.IsLast(2));
        Assert.True(floors.IsLast(3));
    }

    [Fact]
    public void EachFloorIsAPlace_WithItsName_ThatTheSaveKeeps()
    {
        var floors = new DungeonFloors(FirstDungeon);

        Assert.Equal("primo_dungeon/piano_3", floors.PlaceOf(3));
        Assert.Equal(3, floors.FloorOf("primo_dungeon/piano_3"));
        Assert.Equal(floors.Numbers, floors.Numbers.Select(floor => floors.FloorOf(floors.PlaceOf(floor))!.Value));
        foreach (var other in (string[])["campo_base", "citta", "primo_dungeon/piano_11", "primo_dungeon/piano_0", "altro_dungeon/piano_3", "primo_dungeon/piano_03", "primo_dungeon/piano_x", ""])
        {
            Assert.Null(floors.FloorOf(other));
        }

        Assert.Throws<ArgumentOutOfRangeException>(() => floors.PlaceOf(11));
    }

    private static string Compose(int floor, long week = Week)
    {
        var simulation = SimulationBuilder.CreateStandard(Real.Value).Build();
        var result = simulation.ComposeFloor(new FloorSeed(week, floor), FirstDungeon, RoomGraphComposerTests.RealGroups(FirstDungeon));
        Assert.True(result.IsSuccess, string.Join("\n", result.Errors));
        return result.Value.Describe();
    }
}
