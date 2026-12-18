using System.Numerics;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Events;
using Sanzen.Core.Rules.Ai;
using Sanzen.Core.Rules.Combat;
using Sanzen.Core.Rules.Inventory;
using Sanzen.Core.Sim;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Rules.Ai;

// SNZ-21: i nemici dei dati veri. Ogni stadio di specie.json dà vita, danno, abilità, bottino, aspetto, sensi e un cervello registrato;
// chi uccide un personaggio lo ricorda, e PlayerKilled dice specie, stadio e i tags della classe della vittima; il bottino cade con le
// probabilità e le quantità della sua voce.
public class GoblinTests
{
    private static readonly Lazy<ContentDb> Real = new(() => ContentLoader.Load(new DirectoryContentSource(RepositoryPaths.GameData)).Value);

    [Fact]
    public void RealData_EveryStageHasItsNumbersAndARegisteredBrain()
    {
        var simulation = SimulationBuilder.CreateStandard(Real.Value).Build();

        Assert.NotEmpty(Real.Value.Species.All);
        foreach (var species in Real.Value.Species.All)
        {
            foreach (var stage in species.Stages)
            {
                Assert.True(simulation.Strategies.TryGet<IEnemyBrain>(stage.Brain, out _), $"{species.Id}/{stage.Id}: nessun cervello '{stage.Brain}'");
                Assert.True(stage.BaseStats.MaxHealth > 0 && stage.Abilities.Count > 0 && stage.Loot.Count > 0, $"{species.Id}/{stage.Id}");
            }
        }
    }

    [Fact]
    public void Combatant_TakesHealthDamageAndAbilitiesFromItsStage()
    {
        var (species, stage) = FirstStage();

        var enemy = EnemyCombatants.Create(Guid.NewGuid(), species, stage, Real.Value.Parameters.Progression);

        Assert.Equal((CombatTeam.Enemies, stage.BaseStats.MaxHealth, stage.BaseStats.Damage), (enemy.Team, enemy.Health.Current, enemy.Stats.Rounded(StatId.Damage)));
        Assert.Equal(stage.Abilities, enemy.Abilities.Abilities);
        Assert.Equal((species.Id, stage.Id), (enemy.Species!.Value, enemy.Stage!.Value));
    }

    [Fact]
    public void KillingAPlayer_PublishesPlayerKilledWithSpeciesStageAndTheVictimTags_AndTheEnemyRemembersIt()
    {
        var content = Real.Value;
        var (species, stage) = FirstStage();
        var published = new List<PlayerKilled>();
        var simulation = SimulationBuilder.CreateStandard(content).Subscribe<PlayerKilled>(published.Add).Build();
        var characterClass = content.Classes.All.First(each => each.Tags.Count > 0);
        var player = PlayerCombatants.Create(Guid.NewGuid(), characterClass, 1, EquipmentBonus.None, content.Parameters);
        player.MoveTo("campo_base", new Vector3(3, 0, 4));
        var enemy = EnemyCombatants.Create(Guid.NewGuid(), species, stage, content.Parameters.Progression);
        simulation.State.Combat.Add(player);
        simulation.State.Combat.Add(enemy);
        var attack = stage.Abilities[0];

        for (var blow = 0; blow < 1000 && !player.Health.IsDead; blow++)
        {
            Assert.True(simulation.Abilities.Use(enemy, attack, [player]).IsSuccess);
            simulation.Tick(new SimTick(blow, 100));
        }

        var killed = Assert.Single(published);
        Assert.Equal((player.Id, enemy.Id, "campo_base", new Vector3(3, 0, 4)), (killed.CharacterId, killed.KillerId, killed.LocationId, killed.Position));
        Assert.Equal((species.Id, stage.Id), (killed.KillerSpecies!.Value, killed.KillerStage!.Value));
        Assert.Equal(characterClass.Tags, killed.VictimTags);
        Assert.Equal([player.Id], enemy.Victims);
    }

    [Fact]
    public void KilledByAnotherPlayerLikeKiller_HasNoSpecies()
    {
        var killer = new Combatant(Guid.NewGuid(), CombatTeam.Objects, new Sanzen.Core.Rules.Stats.Stats(new Dictionary<StatId, double> { [StatId.MaxHealth] = 1 }));
        var victim = new Combatant(Guid.NewGuid(), CombatTeam.Players, new Sanzen.Core.Rules.Stats.Stats(new Dictionary<StatId, double> { [StatId.MaxHealth] = 1 }));
        var published = new List<IDomainEvent>();

        Damage.Deal(killer, victim, 5, published.Add);

        var killed = Assert.IsType<PlayerKilled>(published[^1]);
        Assert.Null(killed.KillerSpecies);
        Assert.Null(killed.KillerStage);
        Assert.Empty(killed.VictimTags);
    }

    [Fact]
    public void Loot_EachEntryFallsWithItsChanceAndAQuantityWithinItsBounds()
    {
        LootDef[] loot = [new(new ItemId("coin"), [1, 4], 1.0), new(new ItemId("potion"), [1], 0.25), new(new ItemId("ore"), [2, 3], 0.5)];

        // Il caso: 0,9 (cade la prima), 0,99 (quattro monete); 0,3 (la pozione no); 0,4 (il minerale sì), 0 (due).
        var rolls = new Queue<double>([0.9, 0.99, 0.3, 0.4, 0.0]);
        var dropped = LootTable.Roll(loot, rolls.Dequeue);

        Assert.Equal([(new ItemId("coin"), 4), (new ItemId("ore"), 2)], dropped);
        Assert.Empty(rolls);
    }

    [Fact]
    public void Loot_OverManyKillsFollowsTheChances()
    {
        var (_, stage) = FirstStage();
        var random = new Random(21);
        var counts = new Dictionary<ItemId, int>();
        const int Kills = 4000;

        for (var kill = 0; kill < Kills; kill++)
        {
            foreach (var (item, quantity) in LootTable.Roll(stage.Loot, random.NextDouble))
            {
                var entry = stage.Loot.First(each => each.ItemId == item);
                Assert.InRange(quantity, entry.Least, entry.Most);
                counts[item] = counts.GetValueOrDefault(item) + 1;
            }
        }

        foreach (var entry in stage.Loot)
        {
            Assert.InRange(counts.GetValueOrDefault(entry.ItemId) / (double)Kills, entry.Chance - 0.03, entry.Chance + 0.03);
        }
    }

    [Theory]
    [InlineData("\"evolveAt\": 100", "\"evolveAt\": null", "stages[1].evolveAt")]
    [InlineData("\"sightDegrees\": 120", "\"sightDegrees\": 0", "stages[1].senses.sightDegrees")]
    [InlineData("\"giveUpDistance\": 30", "\"giveUpDistance\": 3", "stages[1].senses.giveUpDistance")]
    [InlineData("\"count\": [5, 10]", "\"count\": [10, 5]", "stages[1].loot[0].count")]
    [InlineData("\"maxHealth\": 60,", "\"maxHealth\": 0,", "stages[1].baseStats.maxHealth")] // con la virgola: non il 600 del Re dei Lumi (SNZ-40)
    [InlineData("\"abilities\": [\"goblin_cleave\"]", "\"abilities\": [\"nothing_like_this\"]", "stages[1].abilities[0]")]
    public void WrongStage_IsAnErrorNamingItsField(string before, string after, string field)
    {
        using var data = new TestDataDirectory();
        foreach (var file in Directory.EnumerateFiles(RepositoryPaths.GameData, "*.json"))
        {
            data.Write(Path.GetFileName(file), File.ReadAllText(file));
        }

        var species = File.ReadAllText(Path.Combine(RepositoryPaths.GameData, "specie.json"));
        Assert.Contains(before, species, StringComparison.Ordinal);
        data.Write("specie.json", species.Replace(before, after, StringComparison.Ordinal));

        var loaded = ContentLoader.Load(data.Source);

        Assert.False(loaded.IsSuccess);
        Assert.Contains(loaded.Errors, error => error is Sanzen.Core.Data.Validation.ContentError { File: "specie.json" } found && found.Field == field);
    }

    private static (SpeciesDef Species, StageDef Stage) FirstStage()
    {
        var species = Real.Value.Species.All[0];
        return (species, species.Stages[0]);
    }
}
