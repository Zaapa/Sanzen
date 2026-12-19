using System.Numerics;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Events;
using Sanzen.Core.Rules.Characters;
using Sanzen.Core.Rules.Combat;
using Sanzen.Core.Rules.Inventory;
using Sanzen.Core.Sim;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Sim;

// SNZ-365 (BACHECA_QUEST §7 Q-2): gli eventi che le quest ascoltano. L'uccisione dice la specie, lo stadio e il rango del nemico; in un piano del
// dungeon diventa un'uccisione nel piano, col piano e con chi c'era; un boss vinto lo dice, e nell'ultimo piano completa il dungeon; la discesa
// dalla scala al piano dopo è un piano raggiunto per chi scende. Coi dati veri: primo_dungeon ha 10 piani, goblin_king è il boss.
public class DungeonDeedsTests
{
    private const string Valley = "region_valley";

    private static readonly Lazy<ContentDb> Real = new(() => ContentLoader.Load(new DirectoryContentSource(RepositoryPaths.GameData)).Value);

    private static readonly Guid Aiko = Guid.Parse("0c9a7b3e-5d21-4f68-8e4a-1b2c3d4e5f60");
    private static readonly Guid Bruno = Guid.Parse("1d8b6c2f-4e10-4a57-9d3b-2c1d0e9f8a71");
    private static readonly Guid Chiara = Guid.Parse("2e7a5d1c-3f09-4b46-8c2a-3d0e1f2a9b82");
    private static readonly Guid Dario = Guid.Parse("3f6b4e0d-2a18-4c35-9b1a-4e0f1a2b3c93");
    private static readonly Guid Foe = Guid.Parse("4a5c3f1e-1b27-4d24-8a09-5f1a2b3c4da4");

    private static string Floor(int floor) => $"primo_dungeon/piano_{floor}";

    [Theory]
    [InlineData("goblin", "veteran", false)]
    [InlineData("pit_grub", "base", false)]
    [InlineData("goblin_king", "base", true)]
    public void AKilledEnemy_SaysItsSpeciesStageAndWhetherItIsABoss(string species, string stage, bool boss)
    {
        var definition = Real.Value.Species.Get(new SpeciesId(species));
        var enemy = EnemyCombatants.Create(Foe, definition, definition.Stages.Single(each => each.Id.Value == stage), Real.Value.Parameters.Progression);
        var player = PlayerCombatants.Create(Aiko, Real.Value.Classes.All[0], 1, EquipmentBonus.None, Real.Value.Parameters);
        enemy.MoveTo(Floor(2), Vector3.Zero);
        var published = new List<IDomainEvent>();

        Damage.Deal(player, enemy, 100_000, published.Add);

        var killed = Assert.Single(published.OfType<EnemyKilled>());
        Assert.Equal((new SpeciesId(species), new StageId(stage), boss, Foe, Aiko), (killed.Species, killed.Stage, killed.IsBoss, killed.EnemyId, killed.KillerId));
    }

    [Fact]
    public void AKillOnAFloor_IsAKillOnThatFloor_ForEveryoneWhoWasOnIt()
    {
        var (simulation, heard) = Compose();
        Enter(simulation, Aiko, Floor(3));
        Enter(simulation, Bruno, Floor(4));
        Enter(simulation, Chiara, Floor(3));
        simulation.State.Progression.Track(Dario, CharacterProgress.Start); // in partita, ma il gioco non ha ancora detto dove

        simulation.Events.Publish(new EnemyKilled(Floor(3), Vector3.Zero, 10)
        {
            EnemyId = Foe,
            KillerId = Chiara,
            Species = new SpeciesId("pit_grub"),
            Stage = new StageId("base"),
        });

        var kill = Assert.Single(heard.OfType<EnemyKilledOnFloor>());
        Assert.Equal((Floor(3), 3, new SpeciesId("pit_grub"), new StageId("base"), Foe, Chiara), (kill.LocationId, kill.Floor, kill.Species, kill.Stage, kill.EnemyId, kill.KillerId));
        Assert.Equal([Aiko, Chiara], kill.Present);
        Assert.Empty(heard.OfType<BossDefeated>());
    }

    [Fact]
    public void AKillOutsideTheDungeon_IsNoDeed()
    {
        var (simulation, heard) = Compose();
        Enter(simulation, Aiko, Valley);

        simulation.Events.Publish(new EnemyKilled(Valley, Vector3.Zero, 10) { Species = new SpeciesId("goblin_king"), IsBoss = true });
        simulation.Events.Publish(new EnemyKilled("primo_dungeon/piano_11", Vector3.Zero, 10) { IsBoss = true });

        Assert.Empty(heard.OfType<EnemyKilledOnFloor>());
        Assert.Empty(heard.OfType<BossDefeated>());
    }

    [Fact]
    public void TheBossOfTheLastFloor_IsWon_AndClearsTheDungeon()
    {
        var (simulation, heard) = Compose();
        Enter(simulation, Aiko, Floor(10));
        Enter(simulation, Bruno, Floor(9));

        simulation.Events.Publish(new EnemyKilled(Floor(10), Vector3.Zero, 10)
        {
            EnemyId = Foe,
            KillerId = Aiko,
            Species = new SpeciesId("goblin_king"),
            Stage = new StageId("base"),
            IsBoss = true,
        });

        var boss = Assert.Single(heard.OfType<BossDefeated>());
        Assert.Equal((Floor(10), 10, new SpeciesId("goblin_king"), new StageId("base"), true, Foe, Aiko), (boss.LocationId, boss.Floor, boss.Species, boss.Stage, boss.ClearsDungeon, boss.EnemyId, boss.KillerId));
        Assert.Equal([Aiko], boss.Present);
        Assert.Single(heard.OfType<EnemyKilledOnFloor>()); // il boss è anche un'uccisione, per la caccia
    }

    [Fact]
    public void ABossOnAnotherFloor_IsWon_ButDoesNotClearTheDungeon()
    {
        var (simulation, heard) = Compose();
        Enter(simulation, Aiko, Floor(5));

        simulation.Events.Publish(new EnemyKilled(Floor(5), Vector3.Zero, 10) { Species = new SpeciesId("goblin_king"), IsBoss = true });

        var boss = Assert.Single(heard.OfType<BossDefeated>());
        Assert.Equal((5, false), (boss.Floor, boss.ClearsDungeon));
        Assert.Equal([Aiko], boss.Present);
    }

    [Fact]
    public void TheDescentToTheNextFloor_IsAFloorReached_ForEveryoneWhoWasOnTheFloorLeft()
    {
        var (simulation, heard) = Compose();
        Enter(simulation, Aiko, Floor(2));
        Enter(simulation, Bruno, Floor(2));
        Enter(simulation, Chiara, Floor(5));

        Assert.True(simulation.Deeds.Descend(Floor(2), Floor(3)));

        var reached = Assert.Single(heard.OfType<FloorReached>());
        Assert.Equal((Floor(3), 3), (reached.LocationId, reached.Floor));
        Assert.Equal([Aiko, Bruno], reached.Present);
    }

    [Theory]
    [InlineData("primo_dungeon/piano_2", "primo_dungeon/piano_4")]
    [InlineData("primo_dungeon/piano_3", "primo_dungeon/piano_2")]
    [InlineData("primo_dungeon/piano_10", "primo_dungeon/piano_11")]
    [InlineData(Valley, "primo_dungeon/piano_1")]
    [InlineData("primo_dungeon/piano_1", Valley)]
    public void AnythingButTheStairsToTheNextFloor_IsNoFloorReached(string from, string to)
    {
        var (simulation, heard) = Compose();
        Enter(simulation, Aiko, from);

        Assert.False(simulation.Deeds.Descend(from, to));

        Assert.Empty(heard.OfType<FloorReached>());
    }

    private static void Enter(Simulation simulation, Guid characterId, string locationId)
    {
        simulation.State.Progression.Track(characterId, CharacterProgress.Start);
        simulation.State.Progression.MoveTo(characterId, new CharacterPlace(locationId, Vector3.Zero));
    }

    private static (Simulation Simulation, List<IDomainEvent> Heard) Compose()
    {
        var heard = new List<IDomainEvent>();
        var simulation = SimulationBuilder.CreateStandard(Real.Value)
            .Subscribe<EnemyKilledOnFloor>(heard.Add)
            .Subscribe<BossDefeated>(heard.Add)
            .Subscribe<FloorReached>(heard.Add)
            .Build();
        return (simulation, heard);
    }
}
