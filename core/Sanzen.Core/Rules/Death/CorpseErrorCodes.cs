namespace Sanzen.Core.Rules.Death;

/// <summary>
/// I codici degli esiti attesi di chi prende da un corpo (SNZ-43): stabili, la UI li traduce con la chiave <c>error.&lt;codice&gt;</c>
/// (ARCHITETTURA §9.2). Il corpo lontano è <see cref="Inventory.InventoryErrorCodes.PickUpTooFar"/>, l'inventario pieno
/// <see cref="Inventory.InventoryErrorCodes.InventoryFull"/>, come per gli oggetti a terra.
/// </summary>
public static class CorpseErrorCodes
{
    /// <summary>«Qualcuno l'ha già preso»: il corpo non c'è più, o non porta più ciò che si chiedeva.</summary>
    public const string Changed = "corpse_changed";

    /// <summary>«Non puoi raggiungere il tuo corpo»: il luogo del proprio corpo è chiuso (T-044).</summary>
    public const string Unreachable = "corpse_unreachable";
}
