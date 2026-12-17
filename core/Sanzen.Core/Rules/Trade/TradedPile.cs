using Sanzen.Core.Rules.Inventory;

namespace Sanzen.Core.Rules.Trade;

/// <summary>Una pila tolta dal posto <paramref name="Slot"/> in una compravendita (SNZ-31): le monete pagate, o ciò che si è venduto.</summary>
public sealed record TradedPile(int Slot, ItemPile Pile);
