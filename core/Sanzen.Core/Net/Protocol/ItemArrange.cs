namespace Sanzen.Core.Net.Protocol;

/// <summary>
/// Dal client all'ospite (SNZ-198): la richiesta di spostare una pila nella griglia del proprio inventario, dal posto
/// <paramref name="Slot"/> al posto <paramref name="To"/>. Decide l'ospite, con le regole della griglia: dove l'oggetto non entra, o su
/// celle occupate, la richiesta è respinta. Ogni richiesta ha la sua risposta, un <see cref="InventoryUpdate"/>, anche se è un no.
/// </summary>
/// <param name="Slot">Il posto della pila (la sua cella in alto a sinistra).</param>
/// <param name="ItemId">Che cosa c'è nel posto: se per l'ospite c'è altro, la richiesta non passa.</param>
/// <param name="Quantity">Quanti.</param>
/// <param name="To">Il posto di arrivo (la cella in alto a sinistra).</param>
public sealed record ItemArrange(int Slot, string ItemId, int Quantity, int To)
{
    /// <summary>Il numero di tipo stabile del messaggio (il 17 è di SNZ-43).</summary>
    public const byte TypeId = 18;

    public byte[] ToBytes() => NetMessage.Write(TypeId, this);

    /// <summary>La richiesta letta dai byte, o <c>null</c> se non si legge (l'ospite risponde di no).</summary>
    public static ItemArrange? FromBytes(byte[]? data) => NetMessage.Read<ItemArrange>(TypeId, data);
}
