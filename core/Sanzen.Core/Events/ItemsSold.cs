using Sanzen.Core.Data.Ids;

namespace Sanzen.Core.Events;

/// <summary>
/// Degli oggetti sono stati venduti a un mercante (ARCHITETTURA §11.3, SNZ-31): a chi, che cosa, quanti e per quante monete. Lo pubblica
/// <c>Rules/Trade</c> solo a vendita riuscita; la reputazione del gruppo con quel mercante vi reagisce.
/// </summary>
/// <param name="Merchant">Il mercante, da <c>mercanti.json</c>.</param>
/// <param name="Item">L'oggetto venduto.</param>
/// <param name="Quantity">Quanti, da 1.</param>
/// <param name="Coins">Quante monete ha pagato il mercante, tutte.</param>
public sealed record ItemsSold(MerchantId Merchant, ItemId Item, int Quantity, int Coins) : IDomainEvent
{
    /// <summary>Il personaggio che ha venduto, se chi la chiama lo dice.</summary>
    public Guid? SellerId { get; init; }
}
