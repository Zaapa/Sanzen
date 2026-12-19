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
        Refresh(combatant, level, equipment, parameters.Progression, characterClass, classes, classOf, parameters.Combat.AbilitySlots);
        combatant.Health.Restore(combatant.Health.Max);
        return combatant;
    }

    /// <summary>
    /// Il livello, l'equipaggiamento e i potenziamenti sbloccati nell'albero di <paramref name="runClass"/> (SNZ-345: solo di quella classe;
    /// senza classe o senza libro, nessuno) nelle fonti del personaggio. Con <paramref name="abilitySlots"/> (<c>combat.abilitySlots</c>), anche i
    /// posti delle abilità come li dice la configurazione di <paramref name="runClass"/> (SNZ-351, <see cref="ClassLoadouts"/>): un cambio fatto
    /// alla gilda vale dal passo dopo. Si chiama a ogni passo: se sono quelli di prima non fa niente.
    /// </summary>
    public static void Refresh(Combatant combatant, int level, EquipmentBonus equipment, ProgressionParameters progression, ClassDef? runClass = null, ClassBook? classes = null, Func<ClassId, ClassDef?>? classOf = null, int? abilitySlots = null)
    {
        ArgumentNullException.ThrowIfNull(combatant);
        var bonus = Progression.Bonus(level, progression);
        combatant.Stats.KeepSource(ModifierSources.Level,
            (StatId.MaxHealth, ModifierKind.Add, bonus.MaxHealth),
            (StatId.Damage, ModifierKind.Add, bonus.Damage));
        combatant.Stats.KeepSource(ModifierSources.Equipment,
            (StatId.Damage, ModifierKind.Add, equipment.Damage + equipment.Modifiers.DamageAdd),
            (StatId.DamageReduction, ModifierKind.Add, equipment.DamageReduction + equipment.Modifiers.DamageReductionAdd),
            (StatId.MaxHealth, ModifierKind.Add, equipment.Modifiers.MaxHealthAdd),
            (StatId.MaxHealth, ModifierKind.Multiply, equipment.Modifiers.MaxHealthMultiply),
            (StatId.Damage, ModifierKind.Multiply, equipment.Modifiers.DamageMultiply),
            (StatId.DamageReduction, ModifierKind.Multiply, equipment.Modifiers.DamageReductionMultiply));
        if (runClass is not null && abilitySlots is { } count)
        {
            Arrange(combatant.Abilities, classes ?? ClassBook.Empty, runClass, count);
        }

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

    // SNZ-351: i posti come li dice la configurazione della classe, toccati solo dove cambiano. Oltre i posti dei dati, vuoti. Non alloca niente.
    private static void Arrange(AbilitySlots slots, ClassBook book, ClassDef runClass, int slotCount)
    {
        for (var slot = 0; slot < Math.Max(slotCount, ClassDef.AbilitySlotCount); slot++)
        {
            var wanted = slot < slotCount ? ClassLoadouts.InSlot(book, runClass, slot) : null;
            if (slots.InSlot(slot) == wanted)
            {
                continue;
            }

            if (wanted is { } ability)
            {
                slots.SlotAt(slot, ability);
            }
            else
            {
                slots.ClearSlot(slot);
            }
        }
    }
}
