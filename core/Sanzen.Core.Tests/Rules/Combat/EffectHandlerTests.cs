using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Definitions.Effects;
using Sanzen.Core.Events;
using Sanzen.Core.Rules.Combat;
using Sanzen.Core.Rules.Combat.Effects;
using Sanzen.Core.Sim;
using static Sanzen.Core.Tests.Rules.Combat.CombatTestContent;

namespace Sanzen.Core.Tests.Rules.Combat;

// T-018, ARCHITETTURA §11.3: damage, heal e modifier hanno ciascuno il suo gestore, registrato in
// SimulationBuilder col nome del tipo; il danno non ferisce i compagni (D-37); chi muore è un evento.
public class EffectHandlerTests
{
    private readonly List<IDomainEvent> _published = [];

    [Theory]
    [InlineData(DamageEffectDef.Name, typeof(DamageEffectHandler))]
    [InlineData(HealEffectDef.Name, typeof(HealEffectHandler))]
    [InlineData(ModifierEffectDef.Name, typeof(ModifierEffectHandler))]
    public void CreateStandard_RegistersAHandlerForEachEffect(string name, Type handler)
    {
        var simulation = NewSimulation();

        Assert.IsType(handler, simulation.Strategies.Get<IEffectHandler>(name));
    }

    [Fact]
    public void Damage_TakesTheCasterDamageMinusTheTargetReduction()
    {
        var player = Player(Id(1), armed: true);
        var enemy = Enemy(Id(2));

        Apply(new DamageEffectHandler(), new DamageEffectDef(), player, enemy);

        // 13 di danno, meno 1 di riduzione.
        Assert.Equal(30 - 12, enemy.Health.Current);
        Assert.Equal(new CombatantDamaged(enemy.Id, player.Id, 12, 18), Assert.Single(_published));
    }

    [Fact]
    public void Damage_ScaleMultipliesTheDamageAndTheReductionNeverMakesItNegative()
    {
        var player = Player(Id(1), armed: true);
        var enemy = Enemy(Id(2));
        var armored = Player(Id(3), armed: true);

        Apply(new DamageEffectHandler(), new DamageEffectDef(Scale: 1.5), player, enemy);
        Apply(new DamageEffectHandler(), new DamageEffectDef(Scale: 0.1), enemy, armored);

        // round(13 × 1.5) = 20, meno 1; 4 × 0.1 = 0, meno 2 non scende sotto zero (ma il colpo c'è).
        Assert.Equal(30 - 19, enemy.Health.Current);
        Assert.Equal(armored.Health.Max, armored.Health.Current);
        Assert.Equal(new CombatantDamaged(armored.Id, enemy.Id, 0, armored.Health.Max), _published[^1]);
    }

    [Fact]
    public void Damage_DoesNotHurtCompanions()
    {
        var player = Player(Id(1), armed: true);
        var companion = Player(Id(2));

        Apply(new DamageEffectHandler(), new DamageEffectDef(), player, companion);

        Assert.Equal(companion.Health.Max, companion.Health.Current);
        Assert.Empty(_published);
    }

    [Fact]
    public void Damage_AnEnemyAtZeroDiesOncePublishingEnemyKilledWithTheKiller()
    {
        var player = Player(Id(1), armed: true);
        var enemy = Enemy(Id(2), maxHealth: 10);
        enemy.MoveTo("test_play", Here);

        Apply(new DamageEffectHandler(), new DamageEffectDef(), player, enemy);
        Apply(new DamageEffectHandler(), new DamageEffectDef(), player, enemy);

        Assert.True(enemy.Health.IsDead);
        Assert.Equal(0, enemy.Health.Current);
        Assert.Equal(2, _published.Count);
        Assert.Equal(new CombatantDamaged(enemy.Id, player.Id, 10, 0), _published[0]);
        var killed = Assert.IsType<EnemyKilled>(_published[1]);
        Assert.Equal(("test_play", Here, 25, enemy.Id, player.Id), (killed.LocationId, killed.Position, killed.Experience, killed.EnemyId, killed.KillerId));
    }

    [Fact]
    public void Damage_APlayerAtZeroPublishesPlayerKilledWithTheKiller()
    {
        var enemy = Enemy(Id(2));
        var player = Player(Id(1));
        player.MoveTo("test_play", Here);
        var heavy = new DamageEffectDef(Scale: 100);

        Apply(new DamageEffectHandler(), heavy, enemy, player);

        Assert.True(player.Health.IsDead);
        var killed = Assert.IsType<PlayerKilled>(_published[^1]);
        Assert.Equal((player.Id, enemy.Id, "test_play", Here), (killed.CharacterId, killed.KillerId, killed.LocationId, killed.Position));
        Assert.DoesNotContain(_published, published => published is EnemyKilled);
    }

    [Fact]
    public void Heal_GivesBackTheAmountUpToTheMaximum()
    {
        var player = Player(Id(1));
        var enemy = Enemy(Id(2));
        Damage.Deal(enemy, player, 60, _published.Add);

        Apply(new HealEffectHandler(), new HealEffectDef(30), player, player);
        Assert.Equal(110 - 60 + 30, player.Health.Current);

        Apply(new HealEffectHandler(), new HealEffectDef(100), player, player);
        Assert.Equal(110, player.Health.Current);
    }

    // SNZ-225: la cura si vede sopra chi la riceve, coi punti resi davvero; a vita piena non c'è niente da vedere.
    [Fact]
    public void Heal_PublishesThePointsGivenBack_AndNothingAtFullHealth()
    {
        var player = Player(Id(1));
        Damage.Deal(Enemy(Id(2)), player, 20, _published.Add);
        _published.Clear();

        Apply(new HealEffectHandler(), new HealEffectDef(30), player, player);
        Apply(new HealEffectHandler(), new HealEffectDef(30), player, player);

        Assert.Equal(new CombatantHealed(player.Id, 20, 110), Assert.Single(_published));
    }

    [Fact]
    public void Heal_DoesNotBringBackTheDead()
    {
        var player = Player(Id(1));
        Damage.Deal(Enemy(Id(2)), player, 1000, _published.Add);

        Apply(new HealEffectHandler(), new HealEffectDef(30), player, player);

        Assert.True(player.Health.IsDead);
    }

    [Fact]
    public void Modifier_IsATimedEffectThatTheSimulationTakesAwayWhenItExpires()
    {
        var simulation = NewSimulation();
        var player = Player(Id(1));
        simulation.State.Combat.Add(player);

        Apply(new ModifierEffectHandler(), new ModifierEffectDef(StatId.Damage, ModifierKind.Multiply, 0.5, 3), player, player);
        Assert.Equal(7 * 1.5, player.Stats.Value(StatId.Damage), 6);

        simulation.Tick(new SimTick(1, 2.0));
        Assert.Equal(7 * 1.5, player.Stats.Value(StatId.Damage), 6);

        simulation.Tick(new SimTick(2, 1.0));
        Assert.Equal(7, player.Stats.Value(StatId.Damage), 6);
        Assert.Empty(player.Effects.All);
    }

    private void Apply(IEffectHandler handler, EffectDef effect, Combatant caster, Combatant target) =>
        handler.Apply(effect, new EffectContext(caster, target, _published.Add));
}
