namespace Sanzen.Core.Net.Protocol;

/// <summary>
/// Dal client all'ospite: la richiesta di cedere una pila del proprio inventario, a un compagno
/// (<paramref name="To"/>, il suo personaggio) o a terra (<c>null</c>). L'oggetto resta del client finché
/// l'ospite non risponde con un <see cref="InventoryUpdate"/>; ogni richiesta ha una risposta, anche se è un no.
/// </summary>
/// <param name="Slot">Il posto dell'inventario.</param>
/// <param name="ItemId">Che cosa c'è nel posto: se per l'ospite c'è altro, la richiesta non passa.</param>
/// <param name="Quantity">Quanti.</param>
/// <param name="To">Il personaggio che riceve, o <c>null</c> per lasciare a terra.</param>
public sealed record ItemOffer(int Slot, string ItemId, int Quantity, Guid? To)
{
    /// <summary>Il numero di tipo stabile del messaggio.</summary>
    public const byte TypeId = 6;

    public byte[] ToBytes() => NetMessage.Write(TypeId, this);

    /// <summary>La richiesta letta dai byte, o <c>null</c> se non si legge (l'ospite risponde di no).</summary>
    public static ItemOffer? FromBytes(byte[]? data) => NetMessage.Read<ItemOffer>(TypeId, data);
}
