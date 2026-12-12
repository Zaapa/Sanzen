namespace Sanzen.Core.Rules.Combat;

/// <summary>I codici degli esiti attesi del combattimento (T-018): stabili, come quelli dell'inventario.</summary>
public static class CombatErrorCodes
{
    /// <summary>Chi vuole usare l'abilità è morto.</summary>
    public const string CasterDead = "combat_caster_dead";

    /// <summary>L'abilità si sta ancora ricaricando.</summary>
    public const string AbilityNotReady = "ability_not_ready";

    /// <summary>Nell'inventario non c'è una pozione da bere.</summary>
    public const string NoPotion = "no_potion";

    /// <summary>La vita è già piena: la pozione non si beve.</summary>
    public const string HealthFull = "health_full";
}
