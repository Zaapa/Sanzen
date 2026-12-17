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

    /// <summary>La stamina di chi vuole usare l'abilità è finita, e l'abilità costa (SNZ-246): si aspetta che torni piena.</summary>
    public const string OutOfStamina = "combat_out_of_stamina";

    /// <summary>L'abilità si sta ancora ricaricando.</summary>
    public const string AbilityNotReady = "ability_not_ready";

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
}
