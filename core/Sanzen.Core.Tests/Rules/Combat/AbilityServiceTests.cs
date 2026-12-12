using System.Text.Json.Nodes;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Rules.Combat;
using Sanzen.Core.Sim;
using Sanzen.Core.Tests.Support;
using static Sanzen.Core.Tests.Rules.Combat.CombatTestContent;

namespace Sanzen.Core.Tests.Rules.Combat;

// T-018, ARCHITETTURA §11.3 e §11.6: un'abilità è una voce di abilita.json; AbilityService applica i suoi
// effetti coi gestori registrati e fa partire la ricarica. Un'abilità nuova con effetti esistenti non
// chiede codice nuovo.
public class AbilityServiceTests
{
    [Fact]
    public void Use_AnAbilityWrittenOnlyInTheDataWorksWithoutNewCode()
    {
        // I dati veri del repository, con in più un'abilità che il codice non conosce.
        using var data = new TestDataDirectory();
        foreach (var file in Directory.EnumerateFiles(RepositoryPaths.GameData, "*.json"))
        {
            data.Write(Path.GetFileName(file), File.ReadAllText(file));
        }

        var abilities = JsonNode.Parse(File.ReadAllText(Path.Combine(RepositoryPaths.GameData, "abilita.json")))!.AsObject();
        abilities["entries"]!.AsArray().Add(JsonNode.Parse("""
            { "id": "data_only_second_wind", "targeting": { "shape": "self" }, "cooldownSeconds": 4,
              "effects": [
                { "type": "heal", "amount": 7 },
                { "type": "modifier", "stat": "damage_reduction", "kind": "add", "value": 3, "durationSeconds": 2 }
              ] }
            """));
        data.Write("abilita.json", abilities.ToJsonString());
        var loaded = ContentLoader.Load(data.Source);
        Assert.True(loaded.IsSuccess, string.Join("\n", loaded.Errors));
        var simulation = SimulationBuilder.CreateStandard(loaded.Value).Build();
        var characterClass = loaded.Value.Classes.All[0];
        var player = PlayerCombatants.Create(Id(1), characterClass, 1, Sanzen.Core.Rules.Inventory.EquipmentBonus.None, loaded.Value.Parameters);
        var enemy = Enemy(Id(2));
        Damage.Deal(enemy, player, 20, _ => { });
        var secondWind = new AbilityId("data_only_second_wind");

        var used = simulation.Abilities.Use(player, secondWind, [enemy]);

        Assert.True(used.IsSuccess);
        Assert.Equal([player.Id], used.Value.Targets);
        Assert.Equal(player.Health.Max - 20 + 7, player.Health.Current);
        Assert.Equal(3, player.Stats.Rounded(StatId.DamageReduction));
        Assert.Equal(30, enemy.Health.Current);
        Assert.Equal(4, player.Abilities.RemainingCooldown(secondWind), 6);
    }

    [Fact]
    public void Use_ADamageAbilityHitsTheGivenTargetsButNotTheCasterNorTheCompanions()
    {
        var simulation = NewSimulation();
        var player = Player(Id(1), armed: true);
        var companion = Player(Id(2));
        var first = Enemy(Id(3));
        var second = Enemy(Id(4));

        var used = simulation.Abilities.Use(player, Strike, [first, companion, player, second, first]);

        Assert.True(used.IsSuccess);
        Assert.Equal([first.Id, companion.Id, second.Id], used.Value.Targets);
        Assert.Equal((18, 18), (first.Health.Current, second.Health.Current));
        Assert.Equal(companion.Health.Max, companion.Health.Current);
        Assert.Equal(player.Health.Max, player.Health.Current);
    }

    [Fact]
    public void Use_DuringTheCooldownDoesNothingUntilItExpires()
    {
        var simulation = NewSimulation();
        var player = Player(Id(1), armed: true);
        var enemy = Enemy(Id(2));
        simulation.State.Combat.Add(player);

        Assert.True(simulation.Abilities.Use(player, Strike, [enemy]).IsSuccess);
        var again = simulation.Abilities.Use(player, Strike, [enemy]);
        Assert.Equal(CombatErrorCodes.AbilityNotReady, Assert.Single(again.Errors).Code);
        Assert.Equal(18, enemy.Health.Current);

        simulation.Tick(new SimTick(1, 0.6));
        Assert.False(simulation.Abilities.Use(player, Strike, [enemy]).IsSuccess);
        simulation.Tick(new SimTick(2, 0.4));
        Assert.True(simulation.Abilities.Use(player, Strike, [enemy]).IsSuccess);
        Assert.Equal(6, enemy.Health.Current);
    }

    [Fact]
    public void Use_TheDeadDoNotUseAbilitiesAndAreNotTargets()
    {
        var simulation = NewSimulation();
        var player = Player(Id(1), armed: true);
        var dead = Enemy(Id(2));
        Damage.Deal(player, dead, 1000, _ => { });

        var used = simulation.Abilities.Use(player, Strike, [dead]);
        Assert.Empty(used.Value.Targets);

        var refused = simulation.Abilities.Use(dead, Strike, [player]);
        Assert.Equal(CombatErrorCodes.CasterDead, Assert.Single(refused.Errors).Code);
        Assert.Equal(player.Health.Max, player.Health.Current);
    }

    [Fact]
    public void Use_AnEnemyKilledByAnAbilityGivesExperienceThroughTheEventAlone()
    {
        var simulation = NewSimulation();
        var characterId = Id(1);
        simulation.State.Progression.Track(characterId, new Sanzen.Core.Rules.Characters.CharacterProgress(1, 0));
        simulation.State.Progression.MoveTo(characterId, new Sanzen.Core.Rules.Characters.CharacterPlace("test_play", Here));
        var player = Player(characterId, armed: true);
        var enemy = Enemy(Id(2), maxHealth: 10);
        enemy.MoveTo("test_play", Here);

        simulation.Abilities.Use(player, Strike, [enemy]);

        Assert.True(enemy.Health.IsDead);
        Assert.Equal(25, simulation.State.Progression.ProgressOf(characterId).Experience);
    }

    [Fact]
    public void Use_AnAbilityTheRegistryDoesNotHaveIsADefect()
    {
        var simulation = NewSimulation();

        Assert.Throws<KeyNotFoundException>(() => simulation.Abilities.Use(Player(Id(1)), new AbilityId("nowhere"), []));
    }
}
