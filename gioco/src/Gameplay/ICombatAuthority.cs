using Sanzen.Core.Common;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Rules.Characters;
using Sanzen.Core.Rules.Combat;

namespace Sanzen.Gameplay;

/// <summary>
/// Chi decide i colpi e le pozioni del personaggio di questo PC (SNZ-92, ARCHITETTURA §6.1): da soli e sull'ospite
/// questo PC, subito; sul client l'ospite, e qui partono solo il gesto e la ricarica. In partita è <c>MatchCombat</c>
/// della rete.
/// </summary>
public interface ICombatAuthority
{
    /// <summary>
    /// Il personaggio di <paramref name="caster"/> usa un'abilità verso <paramref name="aim"/>. Sul client l'esito
    /// riuscito dice che il gesto è partito, senza bersagli: li trova l'ospite.
    /// </summary>
    Result<AbilityUse>? Use(AbilityCaster caster, AbilityId abilityId, AimDirection aim);

    /// <summary>
    /// <paramref name="drinker"/>, il personaggio di questo PC, beve una <paramref name="potion"/> (SNZ-220: quella del posto del
    /// rombo); <c>null</c> se la richiesta è partita e decide l'ospite.
    /// </summary>
    Result<ItemId>? Drink(Combatant drinker, ItemId potion);
}
