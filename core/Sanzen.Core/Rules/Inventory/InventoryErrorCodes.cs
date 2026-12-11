namespace Sanzen.Core.Rules.Inventory;

/// <summary>
/// I codici degli esiti attesi dell'inventario (T-015): stabili, la UI li traduce con la chiave
/// <c>error.&lt;codice&gt;</c> (ARCHITETTURA §9.2).
/// </summary>
public static class InventoryErrorCodes
{
    /// <summary>«Inventario pieno»: nel contenitore di arrivo non entra niente.</summary>
    public const string InventoryFull = "inventory_full";

    /// <summary>«Non adatta alla tua classe»: l'oggetto chiede tags che la classe non ha.</summary>
    public const string WrongClass = "item_wrong_class";

    /// <summary>L'oggetto non è né un'arma né un'armatura.</summary>
    public const string NotEquippable = "item_not_equippable";

    /// <summary>Non c'è niente da togliere in quel posto dell'equipaggiamento.</summary>
    public const string NothingEquipped = "nothing_equipped";

    /// <summary>Il compagno è oltre la distanza del parametro <c>inventory.giveDistance</c>.</summary>
    public const string TooFar = "give_too_far";

    /// <summary>Il posto scelto è vuoto (per esempio l'ha appena svuotato un altro).</summary>
    public const string SlotEmpty = "slot_empty";

    /// <summary>La quantità non è fra 1 e quella della pila.</summary>
    public const string InvalidQuantity = "invalid_quantity";
}
