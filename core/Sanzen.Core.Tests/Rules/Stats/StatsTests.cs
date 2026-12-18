using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Rules.Stats;
using Sanzen.Core.Tests.Rules.Combat;

namespace Sanzen.Core.Tests.Rules.Stats;

// T-018, ARCHITETTURA §11.1 E-2: una statistica finale è (base + Σ Add) × (1 + Σ Multiply) sui modificatori
// di tutte le fonti; qui la classe (dai dati), l'equipaggiamento (T-015), il livello (T-014) e un effetto attivo.
public class StatsTests
{
    [Fact]
    public void Value_CombinesBaseWithAddAndMultiplyFromSeveralSources()
    {
        var stats = new Sanzen.Core.Rules.Stats.Stats(new Dictionary<StatId, double> { [StatId.Damage] = 5, [StatId.MaxHealth] = 100 });
        stats.SetSource(ModifierSources.Class,
        [
            new StatModifier(StatId.Damage, ModifierKind.Add, 2, ModifierSources.Class),
            new StatModifier(StatId.Damage, ModifierKind.Multiply, 0.5, ModifierSources.Class),
        ]);
        stats.SetSource(ModifierSources.Equipment,
        [
            new StatModifier(StatId.Damage, ModifierKind.Add, 6, ModifierSources.Equipment),
            new StatModifier(StatId.Damage, ModifierKind.Multiply, 0.25, ModifierSources.Equipment),
        ]);

        // (5 + 2 + 6) × (1 + 0.5 + 0.25) = 13 × 1.75
        Assert.Equal(22.75, stats.Value(StatId.Damage), 6);
        Assert.Equal(23, stats.Rounded(StatId.Damage));
        Assert.Equal(100, stats.Value(StatId.MaxHealth));
        Assert.Equal(0, stats.Value(StatId.DamageReduction));
    }

    [Fact]
    public void Player_ClassFromTheDataAndEquipmentAreModifiersOfTheirOwnSources()
    {
        var unarmed = CombatTestContent.Player(CombatTestContent.Id(1));
        var armed = CombatTestContent.Player(CombatTestContent.Id(2), armed: true);

        // Vita: 100 × (1 + 0.1) della classe; danno: 5 + 2 della classe (+ 6 della spada); riduzione: 2 dell'armatura.
        Assert.Equal((110, 7, 0), (unarmed.Health.Max, unarmed.Stats.Rounded(StatId.Damage), unarmed.Stats.Rounded(StatId.DamageReduction)));
        Assert.Equal((110, 13, 2), (armed.Health.Max, armed.Stats.Rounded(StatId.Damage), armed.Stats.Rounded(StatId.DamageReduction)));
        Assert.Equal(110, armed.Health.Current);
        Assert.Equal(
            [ModifierSources.Class, ModifierSources.Level, ModifierSources.Equipment, ModifierSources.ClassTree],
            armed.Stats.Modifiers.Select(modifier => modifier.Source).Distinct());
    }

    [Fact]
    public void Player_TheLevelAddsToTheBaseBeforeTheMultiplier()
    {
        var player = CombatTestContent.Player(CombatTestContent.Id(1), level: 2, armed: true);

        // (100 + 12) × 1.1 = 123.2; 5 + 2 + 3 + 6 = 16.
        Assert.Equal((123, 16), (player.Health.Max, player.Stats.Rounded(StatId.Damage)));
    }

    [Fact]
    public void SetSource_ReplacesOnlyThatSource()
    {
        var player = CombatTestContent.Player(CombatTestContent.Id(1), armed: true);

        Sanzen.Core.Sim.PlayerCombatants.Refresh(player, 1, Sanzen.Core.Rules.Inventory.EquipmentBonus.None, CombatTestContent.Content.Parameters.Progression);

        Assert.Equal((7, 0), (player.Stats.Rounded(StatId.Damage), player.Stats.Rounded(StatId.DamageReduction)));
        Assert.Throws<ArgumentException>(() => player.Stats.SetSource(ModifierSources.Class, [new StatModifier(StatId.Damage, ModifierKind.Add, 1, ModifierSources.Level)]));
    }

    [Fact]
    public void KeepSource_RepeatedEveryStep_AllocatesOnlyWhenSomethingChanges()
    {
        var player = CombatTestContent.Player(CombatTestContent.Id(1), armed: true);
        var progression = CombatTestContent.Content.Parameters.Progression;
        var worn = new Sanzen.Core.Rules.Inventory.EquipmentBonus(6, 2);
        void Step(int level) => Sanzen.Core.Sim.PlayerCombatants.Refresh(player, level, worn, progression);
        Step(1);
        var before = player.Stats.Modifiers.ToList();
        var health = player.Health.Max;

        var bytes = GC.GetAllocatedBytesForCurrentThread();
        for (var step = 0; step < 1000; step++)
        {
            Step(1);
            health = player.Health.Max;
        }

        // Chi misura qualcosa alloca anche lui: meno di un byte a passo è niente.
        Assert.InRange(GC.GetAllocatedBytesForCurrentThread() - bytes, 0, 999);
        Assert.Equal(before, player.Stats.Modifiers);

        Step(2);
        Assert.True(player.Health.Max > health);
        Assert.Equal(before.Count, player.Stats.Modifiers.Count);
    }

    [Fact]
    public void ActiveEffects_AddATimedModifierThatGoesAwayWhenItExpires()
    {
        var stats = new Sanzen.Core.Rules.Stats.Stats(new Dictionary<StatId, double> { [StatId.Damage] = 10 });
        var effects = new ActiveEffects(stats);

        effects.Apply(new StatModifier(StatId.Damage, ModifierKind.Multiply, 0.5, ModifierSources.Effect), 3);
        Assert.Equal(15, stats.Value(StatId.Damage));

        effects.Tick(2.5);
        Assert.Equal(15, stats.Value(StatId.Damage));
        Assert.Equal(0.5, Assert.Single(effects.All).RemainingSeconds, 6);

        effects.Tick(0.5);
        Assert.Equal(10, stats.Value(StatId.Damage));
        Assert.Empty(effects.All);
    }
}
