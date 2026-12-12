namespace Sanzen.Core.Rules.Inventory;

/// <summary>
/// Quanto del cambio <paramref name="Number"/> (una pila aggiunta) non è entrato nell'inventario del client,
/// perché nel frattempo l'ha riempito lui: l'ospite lo mette a terra accanto al personaggio.
/// </summary>
public sealed record InventorySpill(int Number, int Quantity);
