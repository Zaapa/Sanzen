namespace Sanzen.Core.Rules.Combat;

/// <summary>I codici degli esiti attesi del combattimento (T-018): stabili, come quelli dell'inventario.</summary>
public static class CombatErrorCodes
{
    /// <summary>Chi vuole usare l'abilità è morto.</summary>
    public const string CasterDead = "combat_caster_dead";

    /// <summary>Chi vuole usare l'abilità o bere è KO (SNZ-203): da KO non si attacca e non si usano oggetti.</summary>
    public const string CasterDown = "combat_caster_down";

    /// <summary>Chi vuole usare l'abilità barcolla: una sua botta è stata parata alla perfezione (SNZ-190).</summary>
    public const string Staggered = "combat_caster_staggered";

    /// <summary>Chi vuole usare l'abilità è congelato (SNZ-298, <see cref="CombatStatuses.IsFrozen"/>): non si muove e non attacca.</summary>
    public const string Frozen = "combat_caster_frozen";

    /// <summary>Chi vuole usare l'abilità, o bere ancora, sta bevendo una pozione (SNZ-383, <see cref="CombatStatuses.IsDrinking"/>).</summary>
    public const string Drinking = "combat_caster_drinking";

    /// <summary>L'abilità si sta ancora ricaricando.</summary>
    public const string AbilityNotReady = "ability_not_ready";

    /// <summary>
    /// Un'abilità di un posto della classe senza la stamina che costa, o con la stamina finita (SNZ-297, la persona il 18/12: senza stamina le abilità
    /// non partono). A schermo ha il suo segno; l'attacco base invece parte lo stesso, più piano (SNZ-246).
    /// </summary>
    public const string NotEnoughStamina = "combat_not_enough_stamina";

    /// <summary>Chi la chiede non ha quell'abilità (non è della sua classe, o del suo livello).</summary>
    public const string AbilityUnknown = "ability_unknown";

    /// <summary>La direzione della mira non è fatta di numeri finiti.</summary>
    public const string InvalidAim = "invalid_aim";

    /// <summary>La richiesta non si legge, è già arrivata, o chi la manda non ha un personaggio in partita.</summary>
    public const string InvalidRequest = "invalid_request";

    /// <summary>Nell'inventario non c'è una pozione da bere.</summary>
    public const string NoPotion = "no_potion";

    /// <summary>La vita è già piena: la pozione non si beve.</summary>
    public const string HealthFull = "health_full";

    /// <summary>Il posto del rombo delle scorciatoie è vuoto (SNZ-220).</summary>
    public const string QuickSlotEmpty = "quick_slot_empty";

    /// <summary>Chi vuole usare l'abilità tiene in mano la pergamena con la mappa del dungeon (SNZ-243): con lei non si attacca.</summary>
    public const string MapInHand = "combat_map_in_hand";

    /// <summary>
    /// Chi vuole attaccare sta girando nel turbine (SNZ-299, un'abilità a colpi in corso): l'attacco normale aspetta che il giro finisca. Lo rifiuta
    /// l'ospite, e il client non lo manda.
    /// </summary>
    public const string Spinning = "combat_caster_spinning";
}
