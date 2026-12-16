namespace Sanzen.Core.Rules.Inventory;

/// <summary>Una pila nella griglia dell'inventario (SNZ-198): la colonna e la riga della sua cella in alto a sinistra, e la pila.</summary>
public sealed record PlacedPile(int X, int Y, ItemPile Pile);
