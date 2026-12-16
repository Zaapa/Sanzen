namespace Sanzen.Core.Net.Protocol;

/// <summary>Una pila nella griglia dell'inventario come viaggia (SNZ-198): la colonna e la riga della sua cella in alto a sinistra, e la pila.</summary>
public sealed record NetPlacedItem(int X, int Y, NetItem Item);
