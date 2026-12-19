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
        var player = PlayerCombatants.Create(Id(1), characterClass, Sanzen.Core.Rules.Inventory.EquipmentBonus.None, loaded.Value.Parameters);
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
    public void Use_AnEnemyKilledByAnAbilityGivesNoExperience()
    {
        // SNZ-348 (ND-05): la crescita del personaggio non cambia per un nemico ucciso.
        var simulation = NewSimulation();
        var characterId = Id(1);
        simulation.State.Progression.Track(characterId, Sanzen.Core.Rules.Characters.CharacterProgress.Start);
        simulation.State.Progression.MoveTo(characterId, new Sanzen.Core.Rules.Characters.CharacterPlace("test_play", Here));
        var player = Player(characterId, armed: true);
        var enemy = Enemy(Id(2), maxHealth: 10);
        enemy.MoveTo("test_play", Here);

        simulation.Abilities.Use(player, Strike, [enemy]);

        Assert.True(enemy.Health.IsDead);
        Assert.Equal(Sanzen.Core.Rules.Characters.CharacterProgress.Start, simulation.State.Progression.ProgressOf(characterId));
    }

    [Fact]
    public void Use_AnAbilityTheRegistryDoesNotHaveIsADefect()
    {
        var simulation = NewSimulation();

        Assert.Throws<KeyNotFoundException>(() => simulation.Abilities.Use(Player(Id(1)), new AbilityId("nowhere"), []));
    }

    // SNZ-92: la richiesta di un client arriva un po' prima o un po' dopo; l'anticipo si paga con la ricarica seguente.
    [Fact]
    public void Use_AnEarlyRequestIsTakenWithinTheMarginButDoesNotBuyMoreStrikes()
    {
        var simulation = NewSimulation();
        var player = Player(Id(1), armed: true);
        simulation.State.Combat.Add(player);
        simulation.Abilities.Use(player, Strike, [], 0.25);

        simulation.Tick(new SimTick(1, 0.8));
        Assert.True(simulation.Abilities.Use(player, Strike, [], 0.25).IsSuccess);
        Assert.Equal(1.2, player.Abilities.RemainingCooldown(Strike), 6);

        simulation.Tick(new SimTick(2, 0.8));
        Assert.False(simulation.Abilities.Use(player, Strike, [], 0.25).IsSuccess);
        simulation.Tick(new SimTick(3, 0.2));
        Assert.True(simulation.Abilities.Use(player, Strike, [], 0.25).IsSuccess);
    }

    [Fact]
    public void WhyNot_ChecksTheClassThenLifeThenTheCooldown()
    {
        var simulation = NewSimulation();
        var player = Player(Id(1));

        Assert.Equal(CombatErrorCodes.AbilityUnknown, simulation.Abilities.WhyNot(player, Rage));
        Assert.Equal(CombatErrorCodes.AbilityUnknown, simulation.Abilities.WhyNot(player, new AbilityId("nowhere")));
        Assert.Null(simulation.Abilities.WhyNot(player, Strike));
        simulation.Abilities.Use(player, Strike, []);
        Assert.Equal(CombatErrorCodes.AbilityNotReady, simulation.Abilities.WhyNot(player, Strike));
        Damage.Deal(Enemy(Id(2)), player, 1000, _ => { });
        Assert.Equal(CombatErrorCodes.CasterDead, simulation.Abilities.WhyNot(player, Strike));
    }

    [Fact]
    public void Begin_OnAClientStartsTheCooldownAndNothingElse()
    {
        var simulation = NewSimulation();
        var player = Player(Id(1));
        var damage = player.Stats.Value(StatId.Damage);

        Assert.True(simulation.Abilities.Begin(player, Rage).IsSuccess);

        Assert.Equal(damage, player.Stats.Value(StatId.Damage));
        Assert.False(simulation.Abilities.Begin(player, Rage).IsSuccess);
        player.Abilities.CancelCooldown(Rage);
        Assert.True(player.Abilities.IsReady(Rage));
    }

    [Fact]
    public void TheMeleeReach_GrowsForAClientAndTheOtherShapesDoNot()
    {
        var strike = Content.Abilities.Get(Strike).Targeting;
        var rage = Content.Abilities.Get(Rage).Targeting;

        Assert.Equal(strike with { Range = strike.Range + 0.5 }, strike.WithMeleeReach(0.5));
        Assert.Equal(rage, rage.WithMeleeReach(0.5));
    }
    // SNZ-20: un tiro fa partire la ricarica e basta; il danno lo porta il proiettile, a chi tocca, quando arriva, una volta.
    [Fact]
    public void Use_AProjectileAbilityStartsTheCooldownWithoutTouchingAnyone()
    {
        var simulation = NewSimulation();
        var player = Player(Id(1), armed: true);
        var enemy = Enemy(Id(2));

        var used = simulation.Abilities.Use(player, Shot, [enemy]);

        Assert.True(used.IsSuccess);
        Assert.Empty(used.Value.Targets);
        Assert.Equal(30, enemy.Health.Current);
        Assert.Equal(0.5, player.Abilities.RemainingCooldown(Shot), 6);
    }

    [Fact]
    public void Land_TheProjectileHitsWithTheDamageOfTheAbilityAndTheCaster()
    {
        var simulation = NewSimulation();
        var player = Player(Id(1), armed: true);
        var enemy = Enemy(Id(2));
        simulation.Abilities.Use(player, Shot, []);

        var landed = simulation.Abilities.Land(player, Shot, enemy);

        Assert.True(landed.IsSuccess);
        Assert.Equal([enemy.Id], landed.Value.Targets);
        Assert.Equal(18, enemy.Health.Current); // come il colpo di mischia della stessa classe con la stessa arma
    }

    [Fact]
    public void Land_OnTheShooterOrOnTheDeadDoesNothing()
    {
        var simulation = NewSimulation();
        var player = Player(Id(1), armed: true);
        var dead = Enemy(Id(2), maxHealth: 5);
        Damage.Deal(player, dead, 50, _ => { });

        var onSelf = simulation.Abilities.Land(player, Shot, player);
        var onDead = simulation.Abilities.Land(player, Shot, dead);

        Assert.Empty(onSelf.Value.Targets);
        Assert.Empty(onDead.Value.Targets);
        Assert.Equal(player.Health.Max, player.Health.Current);
    }

    // SNZ-20: quanto è passato dall'ultimo uso, perché l'ospite misuri la carica che un client dice d'aver tirato (ShotCharge.Bound).
    [Fact]
    public void Use_CountsTheSecondsSinceTheLastUse()
    {
        var simulation = NewSimulation();
        var player = Player(Id(1), armed: true);
        simulation.State.Combat.Add(player);

        var never = player.Abilities.SinceUse(Shot);
        simulation.Abilities.Use(player, Shot, []);
        var right = player.Abilities.SinceUse(Shot);
        simulation.Tick(new SimTick(1, 0.6));
        var later = player.Abilities.SinceUse(Shot);
        simulation.Abilities.Use(player, Shot, []);

        Assert.Equal(double.PositiveInfinity, never);
        Assert.Equal(0, right);
        Assert.Equal(0.6, later, 6);
        Assert.Equal(0, player.Abilities.SinceUse(Shot));
    }
}
