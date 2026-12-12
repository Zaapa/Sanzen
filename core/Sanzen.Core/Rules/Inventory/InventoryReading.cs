namespace Sanzen.Core.Rules.Inventory;

/// <summary>L'esito di <see cref="InventoryLedger.Read"/>: un rapporto del client messo in pari coi cambi dell'ospite.</summary>
/// <param name="Inventory">L'inventario del membro com'è per l'ospite.</param>
/// <param name="Applied">Fin dove il client ha applicato i cambi.</param>
/// <param name="Spilled">Le pile che al client non sono entrate, e che vanno a terra.</param>
/// <param name="Unplaced">Le pile dei cambi ancora in viaggio che, per come sta l'inventario, al client non entreranno.</param>
public sealed record InventoryReading(CharacterInventory Inventory, int Applied, IReadOnlyList<ItemPile> Spilled, IReadOnlyList<ItemPile> Unplaced);
