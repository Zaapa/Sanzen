using Sanzen.Core.Rules.Inventory;

namespace Sanzen.Core.Rules.Crafting;

/// <summary>Una pila tolta dal posto <paramref name="Slot"/> di un contenitore: che cosa e quanti.</summary>
public sealed record TakenPile(int Slot, ItemPile Pile);
