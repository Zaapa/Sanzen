using Sanzen.Core.Rules.Inventory;

namespace Sanzen.Core.Rules.Building;

/// <summary>Una pila tolta dal posto <paramref name="Slot"/> per pagare una struttura: che cosa e quanti.</summary>
public sealed record PaidPile(int Slot, ItemPile Pile);
