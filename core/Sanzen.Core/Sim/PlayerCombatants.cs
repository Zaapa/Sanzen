using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Parameters;
using Sanzen.Core.Rules.Characters;
using Sanzen.Core.Rules.Combat;
using Sanzen.Core.Rules.Inventory;
using Sanzen.Core.Rules.Stats;

namespace Sanzen.Core.Sim;

/// <summary>
/// Il personaggio di un giocatore come combattente (T-018, E-2): le basi da <c>player</c> di <c>parametri.json</c> e i modificatori delle sue
/// fonti, la classe e l'equipaggiamento (T-015), e dalla SNZ-345 i potenziamenti sbloccati nell'albero della classe, solo di quella con cui si
/// gioca (la fonte <see cref="ModifierSources.ClassTree"/>). Il livello non c'è più (SNZ-348, ND-05): vita e danno vengono solo da qui. Le
/// abilità dei posti della classe ci sono se il personaggio le ha sbloccate (<see cref="ClassTrees.IsAbilityUnlocked"/>). Sta qui perché unisce
/// aree di funzione diverse (personaggi e combattimento), e il punto di composizione è Sim (ARCHITETTURA §11.4). La razza e le mutazioni si
/// aggiungono come fonti con le loro card.
/// </summary>
public static class PlayerCombatants
{
    /// <summary>
    /// Il combattente del personaggio <paramref name="characterId"/>, con l'attacco base della classe, le abilità sbloccate dei suoi posti
    /// (SNZ-297, SNZ-348), la sua stamina se ne ha (SNZ-246), il suo scudo se para (SNZ-190) e la vita piena.
    /// </summary>
    public static Combatant Create(Guid characterId, ClassDef characterClass, EquipmentBonus equipment, GameParameters parameters, ClassBook? classes = null, Func<ClassId, ClassDef?>? classOf = null)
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
        Refresh(combatant, equipment, characterClass, classes, classOf);
        combatant.Health.Restore(combatant.Health.Max);
        return combatant;
    }

    /// <summary>
    /// L'equipaggiamento e i potenziamenti sbloccati nell'albero di <paramref name="runClass"/> (SNZ-345: solo di quella classe; senza classe o
    /// senza libro, nessuno) nelle fonti del personaggio, e nei posti le abilità di <paramref name="runClass"/> che il libro ha sbloccato
    /// (SNZ-348: un nodo sbloccato durante la partita la mette nel suo posto al passo dopo). Si chiama a ogni passo: se sono quelli di prima non
    /// fa niente.
    /// </summary>
    public static void Refresh(Combatant combatant, EquipmentBonus equipment, ClassDef? runClass = null, ClassBook? classes = null, Func<ClassId, ClassDef?>? classOf = null)
    {
        ArgumentNullException.ThrowIfNull(combatant);
        combatant.Stats.KeepSource(ModifierSources.Equipment,
            (StatId.Damage, ModifierKind.Add, equipment.Damage),
            (StatId.DamageReduction, ModifierKind.Add, equipment.DamageReduction));
        var tree = default(ClassTreeBonus);
        if (runClass is not null)
        {
            SlotUnlocked(combatant, runClass, classes ?? ClassBook.Empty);
            if (classes is not null)
            {
                ClassTrees.AddModifiers(classes, runClass, classOf, ref tree);
            }
        }

        combatant.Stats.KeepSource(ModifierSources.ClassTree,
            (StatId.MaxHealth, ModifierKind.Add, tree.MaxHealthAdd),
            (StatId.MaxHealth, ModifierKind.Multiply, tree.MaxHealthMultiply),
            (StatId.Damage, ModifierKind.Add, tree.DamageAdd),
            (StatId.Damage, ModifierKind.Multiply, tree.DamageMultiply),
            (StatId.DamageReduction, ModifierKind.Add, tree.DamageReductionAdd),
            (StatId.DamageReduction, ModifierKind.Multiply, tree.DamageReductionMultiply));
    }

    // SNZ-348: ogni abilità della classe nel suo posto, se è sbloccata e non c'è già; una che non lo è lascia il posto vuoto.
    private static void SlotUnlocked(Combatant combatant, ClassDef runClass, ClassBook classes)
    {
        for (var index = 0; index < runClass.Abilities.Count; index++)
        {
            var ability = runClass.Abilities[index];
            if (combatant.Abilities.InSlot(index) != ability && ClassTrees.IsAbilityUnlocked(classes, runClass, ability))
            {
                combatant.Abilities.SlotAt(index, ability);
            }
        }
    }
}
