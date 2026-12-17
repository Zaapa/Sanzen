namespace Sanzen.Core.Rules.Inventory;

/// <summary>
/// I codici degli esiti attesi dell'inventario (T-015): stabili, la UI li traduce con la chiave
/// <c>error.&lt;codice&gt;</c> (ARCHITETTURA §9.2).
/// </summary>
public static class InventoryErrorCodes
{
    /// <summary>«Lo zaino è pieno» (SNZ-262; prima «Inventario pieno»): nel contenitore di arrivo non entra niente.</summary>
    public const string InventoryFull = "inventory_full";

    /// <summary>«Non adatta alla tua classe»: l'oggetto chiede tags che la classe non ha.</summary>
    public const string WrongClass = "item_wrong_class";

    /// <summary>«Non va in questo posto» (SNZ-209): l'oggetto si indossa in un altro posto dell'equipaggiamento, quello dei suoi dati.</summary>
    public const string WrongSlot = "item_wrong_slot";

    /// <summary>L'oggetto non è né un'arma né un'armatura.</summary>
    public const string NotEquippable = "item_not_equippable";

    /// <summary>Non c'è niente da togliere in quel posto dell'equipaggiamento.</summary>
    public const string NothingEquipped = "nothing_equipped";

    /// <summary>Il compagno è oltre la distanza del parametro <c>inventory.giveDistance</c>.</summary>
    public const string TooFar = "give_too_far";

    /// <summary>L'oggetto a terra è oltre la distanza del parametro <c>inventory.pickUpDistance</c>.</summary>
    public const string PickUpTooFar = "pickup_too_far";

    /// <summary>Nell'inventario del compagno non entra niente, o non entra tutto: il resto resta a chi dà.</summary>
    public const string CompanionFull = "companion_full";

    /// <summary>Il compagno non è più in partita.</summary>
    public const string CompanionGone = "companion_gone";

    /// <summary>L'ospite sta ancora decidendo la richiesta di prima: fino alla risposta l'inventario non si tocca.</summary>
    public const string Busy = "items_busy";

    /// <summary>Da morto ciò che si ha addosso non si tocca.</summary>
    public const string Dead = "items_dead";

    /// <summary>L'ospite non è ancora nella scena di gioco: non può decidere.</summary>
    public const string HostNotInWorld = "host_not_in_world";

    /// <summary>Un rapporto del client che non torna coi cambi decisi dall'ospite (non si mostra: si scarta).</summary>
    public const string ReportMismatch = "inventory_report_mismatch";

    /// <summary>Il posto scelto è vuoto (per esempio l'ha appena svuotato un altro).</summary>
    public const string SlotEmpty = "slot_empty";

    /// <summary>«Lì non entra»: le celle sono occupate, l'oggetto esce dalla griglia, o la pila di arrivo è piena (SNZ-198).</summary>
    public const string DoesNotFit = "item_does_not_fit";

    /// <summary>La quantità non è fra 1 e quella della pila.</summary>
    public const string InvalidQuantity = "invalid_quantity";

    /// <summary>Nel rombo delle scorciatoie va solo un consumabile (SNZ-220).</summary>
    public const string NotQuickItem = "not_quick_item";
}
