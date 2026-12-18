using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Parameters;
using Sanzen.Core.Rules.Characters;
using Sanzen.Core.Rules.Combat;
using Sanzen.Core.Rules.Inventory;
using Sanzen.Core.Rules.Stats;

namespace Sanzen.Core.Sim;

/// <summary>
/// Il personaggio di un giocatore come combattente (T-018, E-2): le basi da <c>player</c> di
/// <c>parametri.json</c> e i modificatori delle sue fonti, la classe, il livello (T-014) e l'equipaggiamento
/// (T-015). Sta qui perché unisce aree di funzione diverse (personaggi e combattimento), e il punto di
/// composizione è Sim (ARCHITETTURA §11.4). Dalla SNZ-345 anche i potenziamenti sbloccati nell'albero della classe, solo di quella con cui
/// si gioca (la fonte <see cref="ModifierSources.ClassTree"/>). La razza e le mutazioni si aggiungono come fonti con le loro card.
/// </summary>
public static class PlayerCombatants
{
    /// <summary>Il combattente del personaggio <paramref name="characterId"/>, con l'attacco base della classe, le abilità dei suoi posti (SNZ-297), la sua stamina se ne ha (SNZ-246), il suo scudo se para (SNZ-190) e la vita piena.</summary>
    public static Combatant Create(Guid characterId, ClassDef characterClass, int level, EquipmentBonus equipment, GameParameters parameters, ClassBook? classes = null, Func<ClassId, ClassDef?>? classOf = null)
    {
        ArgumentNullException.ThrowIfNull(characterClass);
        ArgumentNullException.ThrowIfNull(parameters);
        var stats = new Rules.Stats.Stats(new Dictionary<StatId, double>
        {
            [StatId.MaxHealth] = parameters.Player.MaxHealth,
            [StatId.Damage] = parameters.Player.Damage,
        });
        stats.SetSource(ModifierSources.Class, characterClass.Modifiers.Select(modifier => StatModifier.From(modifier, ModifierSources.Class)));
        var stamina = characterClass.Stamina is { } staminaDef ? new StaminaPool(staminaDef, parameters.Combat.SpentSlowdown) : null;
        var combatant = new Combatant(characterId, CombatTeam.Players, stats, characterClass.BasicAttack is { } attack ? [attack] : [])
        {
            Tags = characterClass.Tags,
            Stamina = stamina,
            Guard = characterClass.Guard is { } guard && stamina is not null ? new ShieldGuard(guard, stamina) : null,
        };
        foreach (var ability in characterClass.Abilities)
        {
            combatant.Abilities.Slot(ability);
        }

        Refresh(combatant, level, equipment, parameters.Progression, characterClass, classes, classOf);
        combatant.Health.Restore(combatant.Health.Max);
        return combatant;
    }

    /// <summary>
    /// Il livello, l'equipaggiamento e i potenziamenti sbloccati nell'albero di <paramref name="runClass"/> (SNZ-345: solo di quella classe;
    /// senza classe o senza libro, nessuno) nelle fonti del personaggio. Si chiama a ogni passo: se sono quelli di prima non fa niente.
    /// </summary>
    public static void Refresh(Combatant combatant, int level, EquipmentBonus equipment, ProgressionParameters progression, ClassDef? runClass = null, ClassBook? classes = null, Func<ClassId, ClassDef?>? classOf = null)
    {
        ArgumentNullException.ThrowIfNull(combatant);
        var bonus = Progression.Bonus(level, progression);
        combatant.Stats.KeepSource(ModifierSources.Level,
            (StatId.MaxHealth, ModifierKind.Add, bonus.MaxHealth),
            (StatId.Damage, ModifierKind.Add, bonus.Damage));
        combatant.Stats.KeepSource(ModifierSources.Equipment,
            (StatId.Damage, ModifierKind.Add, equipment.Damage),
            (StatId.DamageReduction, ModifierKind.Add, equipment.DamageReduction));
        var tree = default(ClassTreeBonus);
        if (runClass is not null && classes is not null)
        {
            ClassTrees.AddModifiers(classes, runClass, classOf, ref tree);
        }

        combatant.Stats.KeepSource(ModifierSources.ClassTree,
            (StatId.MaxHealth, ModifierKind.Add, tree.MaxHealthAdd),
            (StatId.MaxHealth, ModifierKind.Multiply, tree.MaxHealthMultiply),
            (StatId.Damage, ModifierKind.Add, tree.DamageAdd),
            (StatId.Damage, ModifierKind.Multiply, tree.DamageMultiply),
            (StatId.DamageReduction, ModifierKind.Add, tree.DamageReductionAdd),
            (StatId.DamageReduction, ModifierKind.Multiply, tree.DamageReductionMultiply));
    }
}
