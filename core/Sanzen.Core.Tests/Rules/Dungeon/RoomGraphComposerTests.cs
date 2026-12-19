using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Data.Parameters;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Rules.Dungeon;
using Sanzen.Core.Sim;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Rules.Dungeon;

// SNZ-39: un piano del dungeon si compone dal seme della settimana e dal suo numero, coi pezzi disegnati a mano del gruppo e col senso
// dell'assemblaggio (D-69): il percorso principale con le deviazioni e i loro premi, l'adiacenza dei dati, il ritmo; le specie del piano.
public class RoomGraphComposerTests
{
    private static readonly Lazy<ContentDb> Real = new(() => ContentLoader.Load(new DirectoryContentSource(RepositoryPaths.GameData)).Value);

    private static readonly RoomGraphComposer Composer = new(SampleRooms.Parameters);

    [Fact]
    public void AThousandFloors_FromDifferentSeeds_KeepEveryRule()
    {
        foreach (var group in (RoomGroup[])[SampleRooms.Group, SampleRooms.Narrow])
        {
            AThousandFloors(group);
        }
    }

    private static void AThousandFloors(RoomGroup group)
    {
        var biome = SampleRooms.Biome with { Themes = [SampleRooms.Theme("tema", 1, SampleRooms.Biome.Floors, group.Name)] };
        for (var seed = 1; seed <= 1000; seed++)
        {
            var floor = 1 + (seed % SampleRooms.Biome.Floors);
            var result = Composer.Compose(new FloorSeed(seed * 7919L, floor), biome, [group]);

            Assert.True(result.IsSuccess, $"seme {seed}, piano {floor}: {string.Join("\n", result.Errors)}");
            var layout = result.Value;
            Assert.Empty(FloorRules.Check(layout, [group], SampleRooms.Parameters, biome));

            // Le parti, contate qui senza le regole del compositore.
            var rooms = layout.Rooms;
            var goal = floor == SampleRooms.Biome.Floors ? RoomRole.Boss : RoomRole.Passage;
            Assert.Single(rooms, room => room.Role == RoomRole.Entrance);
            Assert.Single(rooms, room => room.Role == goal);
            Assert.DoesNotContain(rooms, room => room.Role == (goal == RoomRole.Boss ? RoomRole.Passage : RoomRole.Boss));
            Assert.Equal(SampleRooms.Parameters.Rooms, rooms.Count(room => room.Role == RoomRole.Room));
            Assert.Equal(RoomRole.Entrance, rooms[layout.MainPath[0]].Role);
            Assert.Equal(goal, rooms[layout.MainPath[^1]].Role);
            Assert.InRange(layout.MainPath.Count(index => rooms[index].Role == RoomRole.Room), SampleRooms.Parameters.MainPathMin, SampleRooms.Parameters.MainPathMax);
            Assert.DoesNotContain(layout.MainPath, index => rooms[index].Role is RoomRole.Secret or RoomRole.Reward);
            foreach (var link in layout.Links)
            {
                Assert.True(group.Get(rooms[link.From].Piece).CanBorder(group.Get(rooms[link.To].Piece)), $"seme {seed}: {rooms[link.From].Piece}-{rooms[link.To].Piece}");
                Assert.False(rooms[link.From].Role != RoomRole.Corridor && rooms[link.To].Role != RoomRole.Corridor, $"seme {seed}: due stanze senza corridoio");
            }
        }
    }

    [Fact]
    public void TheSameSeedAndFloor_GiveTheSameFloor_EvenFromAnotherComposer()
    {
        var seed = new FloorSeed(20261216, 4);

        var first = Composer.Compose(seed, SampleRooms.Biome, [SampleRooms.Group]).Value;
        var again = new RoomGraphComposer(SampleRooms.Parameters).Compose(seed, SampleRooms.Biome, [SampleRooms.Group]).Value;

        Assert.Equal(first.Describe(), again.Describe());
    }

    [Fact]
    public void AFixedSeed_GivesAlwaysThisFloor_OnEveryPcAndVersion()
    {
        // Il riferimento del determinismo: se cambia, cambiano i piani di chi ha già un seme (SNZ-41).
        const string Expected = """
        0 ingresso Entrance giri 0 variante 0 principale nemici  bottino 0 distruttibili 1,1
        1 sala_media Room giri 1 variante 0 principale nemici goblin,- bottino 1 distruttibili 1,0,1
        2 corridoio_curva Corridor giri 2 variante 0 principale nemici  bottino 0 distruttibili
        3 sala_stretta Room giri 1 variante 0 principale nemici -,goblin,-,- bottino 0 distruttibili 1
        4 corridoio_curva Corridor giri 2 variante 0 principale nemici  bottino 1 distruttibili
        5 salto Room giri 2 variante 0 principale nemici  bottino 0 distruttibili
        6 corridoio_curva Corridor giri 0 variante 1 principale nemici  bottino 0 distruttibili
        7 enigma Room giri 1 variante 0 principale nemici  bottino 0 distruttibili 1
        8 corridoio_curva Corridor giri 3 variante 0 principale nemici  bottino 0 distruttibili
        9 salto Room giri 1 variante 0 principale nemici  bottino 1 distruttibili
        10 corridoio_curva Corridor giri 3 variante 0 principale nemici  bottino 0 distruttibili
        11 trono Boss giri 3 variante 0 principale nemici goblin bottino 0,1 distruttibili
        12 corridoio_dritto Corridor giri 3 variante 0 principale nemici  bottino  distruttibili 0
        13 sala_grande Room giri 3 variante 1 nemici -,goblin,- bottino 0,0 distruttibili 0,1
        14 corridoio_dritto Corridor giri 3 variante 0 nemici  bottino  distruttibili 0
        15 sala_media Room giri 0 variante 1 nemici goblin,goblin bottino 0 distruttibili 0,0,0
        16 corridoio_curva Corridor giri 0 variante 0 nemici  bottino 1 distruttibili
        17 sala_grande Room giri 2 variante 1 nemici -,goblin,goblin bottino 0,0 distruttibili 0,0
        18 corridoio_dritto Corridor giri 1 variante 0 nemici  bottino  distruttibili 1
        19 cripta_nascosta Secret giri 0 variante 0 nemici  bottino 1 distruttibili
        20 corridoio_dritto Corridor giri 3 variante 0 nemici  bottino  distruttibili 1
        0 North - 2 South
        2 West - 1 East
        1 West - 4 South
        4 West - 3 East
        3 West - 6 East
        6 North - 5 South
        5 East - 8 South
        8 East - 7 South
        7 West - 10 South
        10 East - 9 West
        9 South - 12 West
        12 East - 11 West
        5 North - 14 West
        14 East - 13 East
        13 South - 16 East
        16 North - 15 East
        15 South - 18 West
        18 East - 17 South
        17 West - 20 East
        20 West - 19 West
        percorso 0 2 1 4 3 6 5 8 7 10 9 12 11
        """;

        var layout = Composer.Compose(new FloorSeed(20261216, 10), SampleRooms.Biome, [SampleRooms.Group]).Value;

        Assert.Equal(Expected.Split('\n').Select(line => line.TrimEnd()), layout.Describe().TrimEnd('\n').Split('\n').Select(line => line.TrimEnd()));
    }

    [Fact]
    public void TwoDifferentSeeds_ChangeTheOrderTheChoiceOrTheTurnOfTheRooms()
    {
        for (var week = 1L; week <= 200; week++)
        {
            var one = Composer.Compose(new FloorSeed(week, 3), SampleRooms.Biome, [SampleRooms.Group]).Value;
            var other = Composer.Compose(new FloorSeed(week + 1, 3), SampleRooms.Biome, [SampleRooms.Group]).Value;

            Assert.NotEqual(Shape(one), Shape(other));
        }

        static string Shape(FloorLayout layout) => string.Join(' ', layout.Rooms.Select(room => $"{room.Piece}/{room.Turns}"));
    }

    [Fact]
    public void TheLastFloor_EndsWithTheBoss_AndTheRoomBeforeHasNoEnemies()
    {
        var group = SampleRooms.Group;
        for (var week = 1L; week <= 200; week++)
        {
            var layout = Composer.Compose(new FloorSeed(week, SampleRooms.Biome.Floors), SampleRooms.Biome, [group]).Value;

            var path = layout.MainPath.Where(index => layout.Rooms[index].Role != RoomRole.Corridor).ToList();
            Assert.Equal(RoomRole.Boss, layout.Rooms[path[^1]].Role);
            var before = layout.Rooms[path[^2]];
            Assert.All(before.Enemies, species => Assert.Null(species));
            Assert.False(group.Get(before.Piece).Fight);
        }
    }

    [Fact]
    public void OnTheMainPath_NoMoreFightRoomsInARowThanTheParameter()
    {
        var group = SampleRooms.Group;
        var parameters = SampleRooms.Parameters with { FightStreak = 1 };
        var composer = new RoomGraphComposer(parameters);
        for (var week = 1L; week <= 200; week++)
        {
            var layout = composer.Compose(new FloorSeed(week, 2), SampleRooms.Biome, [group]).Value;

            var fights = layout.MainPath.Where(index => layout.Rooms[index].Role != RoomRole.Corridor).Select(index => group.Get(layout.Rooms[index].Piece).Fight).ToList();
            Assert.DoesNotContain(fights.Zip(fights.Skip(1)), pair => pair.First && pair.Second);
        }
    }

    [Fact]
    public void ThePassage_IsNeverNextToTheEntrance_EvenWithOneRoomOnThePath()
    {
        var parameters = SampleRooms.Parameters with { Rooms = 1, MainPathMin = 1, MainPathMax = 1, DeviationsMin = 0, DeviationsMax = 0 };
        var layout = new RoomGraphComposer(parameters).Compose(new FloorSeed(5, 1), SampleRooms.Biome, [SampleRooms.Group]).Value;

        Assert.Equal(
            [RoomRole.Entrance, RoomRole.Corridor, RoomRole.Room, RoomRole.Corridor, RoomRole.Passage],
            layout.MainPath.Select(index => layout.Rooms[index].Role));
    }

    [Fact]
    public void TheChecker_SeesABrokenRule()
    {
        var group = SampleRooms.Group;
        var layout = Composer.Compose(new FloorSeed(42, 2), SampleRooms.Biome, [group]).Value;
        var corridor = layout.MainPath[1];
        var room = layout.MainPath[2];

        // Due stanze unite senza corridoio, e un nemico dove non si combatte.
        var skipped = layout with
        {
            Links = layout.Links.Select(link => link.From == corridor && link.To == room ? link with { From = layout.MainPath[0] } : link).ToList(),
        };
        var calm = layout.Rooms.First(placed => placed.Role == RoomRole.Entrance);
        var enemyAtTheEntrance = layout with
        {
            Rooms = layout.Rooms.Select(placed => placed == calm ? placed with { Enemies = [new SpeciesId("larva")] } : placed).ToList(),
        };

        Assert.NotEmpty(FloorRules.Check(skipped, [group], SampleRooms.Parameters, SampleRooms.Biome));
        Assert.Contains(FloorRules.Check(enemyAtTheEntrance, [group], SampleRooms.Parameters, SampleRooms.Biome), problem => problem.Contains("punti", StringComparison.Ordinal) || problem.Contains("nemici", StringComparison.Ordinal));
    }

    // SNZ-22: nella fascia di piani di difficolta_giocatori.json la probabilità dei punti nemico è quella della fascia; fuori, quella del parametro.
    [Fact]
    public void TheEnemyChance_OfAFloorBand_ReplacesTheParameter()
    {
        var group = SampleRooms.Group;
        var difficulty = PlayerDifficulty.Neutral with { Density = [new DensityBand([1, 2], [2, 3], 1)] };
        var composer = new RoomGraphComposer(SampleRooms.Parameters with { EnemyChance = 0 }, difficulty);
        for (var week = 1L; week <= 30; week++)
        {
            foreach (var room in composer.Compose(new FloorSeed(week, 2), SampleRooms.Biome, [group]).Value.Rooms)
            {
                var piece = group.Get(room.Piece);
                Assert.Equal(piece.Fight ? piece.Shape.EnemyPoints : 0, room.Enemies.Count(species => species is not null));
            }

            foreach (var room in composer.Compose(new FloorSeed(week, 3), SampleRooms.Biome, [group]).Value.Rooms)
            {
                Assert.Equal(group.Get(room.Piece).Fight ? 1 : 0, room.Enemies.Count(species => species is not null));
            }
        }
    }

    [Fact]
    public void ThePoints_FollowTheParameters()
    {
        var group = SampleRooms.Group;
        var none = new RoomGraphComposer(SampleRooms.Parameters with { EnemyChance = 0, LootChance = 0, BreakableChance = 0 });
        var all = new RoomGraphComposer(SampleRooms.Parameters with { EnemyChance = 1, LootChance = 1, BreakableChance = 1 });
        for (var week = 1L; week <= 100; week++)
        {
            foreach (var room in none.Compose(new FloorSeed(week, 2), SampleRooms.Biome, [group]).Value.Rooms)
            {
                var piece = group.Get(room.Piece);
                Assert.Equal(piece.Fight ? 1 : 0, room.Enemies.Count(species => species is not null));
                Assert.Equal(piece.Role is RoomRole.Reward or RoomRole.Secret ? piece.Shape.LootPoints : 0, room.Loot.Count(on => on));
                Assert.DoesNotContain(true, room.Breakables);
                Assert.InRange(room.Variant, 0, piece.Variants - 1);
            }

            foreach (var room in all.Compose(new FloorSeed(week, 2), SampleRooms.Biome, [group]).Value.Rooms)
            {
                var piece = group.Get(room.Piece);
                Assert.Equal(piece.Fight ? piece.Shape.EnemyPoints : 0, room.Enemies.Count(species => species is not null));
                Assert.All(room.Loot, Assert.True);
                Assert.All(room.Breakables, Assert.True);
            }
        }
    }

    [Fact]
    public void ADeviation_EndsInAPrize_AndTheSecretZoneOnlyThere()
    {
        var group = SampleRooms.Group;
        var secrets = 0;
        for (var week = 1L; week <= 200; week++)
        {
            var layout = Composer.Compose(new FloorSeed(week, 6), SampleRooms.Biome, [group]).Value;
            var degree = layout.Rooms.Select(room => layout.Links.Count(link => link.From == room.Index || link.To == room.Index)).ToList();

            foreach (var room in layout.Rooms.Where(room => degree[room.Index] == 1 && room.Role is not (RoomRole.Entrance or RoomRole.Passage)))
            {
                Assert.Contains(room.Role, (RoomRole[])[RoomRole.Reward, RoomRole.Secret]);
                Assert.False(room.OnMainPath);
                Assert.Contains(true, room.Loot);
            }

            secrets += layout.Rooms.Count(room => room.Role == RoomRole.Secret);
        }

        Assert.Equal(200, secrets);
    }

    [Fact]
    public void RealData_OnFloor3NoGoblins_OnFloor7Goblins()
    {
        var biome = Real.Value.Biomes.Get(new BiomeId("primo_dungeon"));
        var composer = new RoomGraphComposer(Real.Value.Parameters.Dungeon.Floor);
        var goblin = new SpeciesId("goblin");
        var third = new HashSet<SpeciesId>();
        var seventh = new HashSet<SpeciesId>();
        for (var week = 1L; week <= 100; week++)
        {
            third.UnionWith(Species(composer.Compose(new FloorSeed(week, 3), biome, RealGroups(biome)).Value));
            seventh.UnionWith(Species(composer.Compose(new FloorSeed(week, 7), biome, RealGroups(biome)).Value));
        }

        Assert.DoesNotContain(goblin, third);
        Assert.Equal(biome.SpeciesOn(3).Select(entry => entry.SpeciesId.Value).Order(StringComparer.Ordinal), third.Select(species => species.Value).Order(StringComparer.Ordinal));
        Assert.Equal([goblin], seventh);

        static IEnumerable<SpeciesId> Species(FloorLayout layout) =>
            layout.Rooms.SelectMany(room => room.Enemies).Where(species => species is not null).Select(species => species!.Value);
    }

    [Fact]
    public void TheWeightsOfTheBiome_DecideHowOftenEachSpeciesComes()
    {
        var composer = new RoomGraphComposer(SampleRooms.Parameters with { EnemyChance = 1 });
        var counts = new Dictionary<string, int>(StringComparer.Ordinal);
        for (var week = 1L; week <= 300; week++)
        {
            foreach (var species in composer.Compose(new FloorSeed(week, 1), SampleRooms.Biome, [SampleRooms.Group]).Value.Rooms.SelectMany(room => room.Enemies))
            {
                counts[species!.Value.Value] = counts.GetValueOrDefault(species.Value.Value) + 1;
            }
        }

        // Pesi 3 e 2: la larva compare una volta e mezza il ragno, con un margine largo.
        var share = counts["larva"] / (double)(counts["larva"] + counts["ragno"]);
        Assert.InRange(share, 0.55, 0.65);
    }

    [Fact]
    public void RealData_TheBiomeChoosesARegisteredComposer()
    {
        var simulation = SimulationBuilder.CreateStandard(Real.Value).Build();

        Assert.NotEmpty(Real.Value.Biomes.All);
        foreach (var biome in Real.Value.Biomes.All)
        {
            var result = simulation.ComposeFloor(new FloorSeed(7, 1), biome, RealGroups(biome));
            Assert.True(result.IsSuccess, string.Join("\n", result.Errors));
        }

        var unknown = simulation.ComposeFloor(new FloorSeed(7, 1), SampleRooms.Biome with { Composer = "ignoto" }, [SampleRooms.Group]);
        Assert.Equal(DungeonErrorCodes.UnknownComposer, Assert.Single(unknown.Errors).Code);
    }

    /// <summary>I gruppi dei temi del bioma vero, fatti con le stanze di prova finché le stanze vere non arrivano (SNZ-38).</summary>
    internal static IReadOnlyList<RoomGroup> RealGroups(BiomeDef biome) => biome.Themes.Select(theme => SampleRooms.GroupNamed(theme.RoomGroup)).ToList();

    [Fact]
    public void AFloorOutsideTheBiome_IsAnError()
    {
        var result = Composer.Compose(new FloorSeed(1, SampleRooms.Biome.Floors + 1), SampleRooms.Biome, [SampleRooms.Group]);

        Assert.Equal(DungeonErrorCodes.FloorOutOfRange, Assert.Single(result.Errors).Code);
    }
}
