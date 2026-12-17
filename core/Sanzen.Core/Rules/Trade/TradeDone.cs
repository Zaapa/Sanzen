using Sanzen.Core.Data.Ids;
using Sanzen.Core.Rules.Inventory;

namespace Sanzen.Core.Rules.Trade;

/// <summary>
/// Che cosa ha fatto una compravendita (SNZ-31): le pile tolte dal contenitore, posto per posto e nell'ordine in cui si sono tolte (le monete
/// di un acquisto, ciò che si è venduto), e la pila entrata dopo, come una raccolta (l'oggetto comprato, le monete della vendita). Chi decide
/// per un membro (l'ospite) ripete nel registro del membro le stesse mosse, nello stesso ordine: <c>Took</c> per ognuna di
/// <see cref="Taken"/>, poi <c>Added</c> per <see cref="Received"/>.
/// </summary>
/// <param name="Merchant">Il mercante.</param>
/// <param name="Taken">Le pile tolte, coi loro posti.</param>
/// <param name="Received">La pila entrata, tutta.</param>
public sealed record TradeDone(MerchantId Merchant, IReadOnlyList<TradedPile> Taken, ItemPile Received);
