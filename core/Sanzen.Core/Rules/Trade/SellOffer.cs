using Sanzen.Core.Rules.Inventory;

namespace Sanzen.Core.Rules.Trade;

/// <summary>
/// Una riga della lista di vendita a un mercante (SNZ-31): la pila del posto <paramref name="Slot"/>, che il mercante compra, e quante monete
/// paga per ogni oggetto, con la reputazione di adesso.
/// </summary>
public sealed record SellOffer(int Slot, ItemPile Pile, int UnitPrice);
