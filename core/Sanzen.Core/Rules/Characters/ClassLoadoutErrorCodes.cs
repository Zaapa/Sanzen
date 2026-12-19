namespace Sanzen.Core.Rules.Characters;

/// <summary>
/// I codici dei no alla configurazione della classe (SNZ-351, <see cref="ClassLoadouts.Assign"/>): stabili, e a schermo con
/// <c>error.&lt;codice&gt;</c>.
/// </summary>
public static class ClassLoadoutErrorCodes
{
    /// <summary>Il posto non c'è: oltre quelli di <c>combat.abilitySlots</c>. Il dettaglio è il posto chiesto.</summary>
    public const string UnknownSlot = "class_loadout_unknown_slot";

    /// <summary>L'abilità non è sbloccata per la classe: il dettaglio è il suo ID.</summary>
    public const string NotUnlocked = "class_loadout_not_unlocked";

    /// <summary>
    /// Un client chiede di cambiare i posti: in rete la richiesta all'ospite non c'è ancora (la porta una card del Developer rete), quindi per
    /// ora i posti si scelgono da soli o sull'ospite.
    /// </summary>
    public const string NotInNetwork = "class_loadout_not_in_network";
}
