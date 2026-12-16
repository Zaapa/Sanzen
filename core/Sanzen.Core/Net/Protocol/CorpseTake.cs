namespace Sanzen.Core.Net.Protocol;

/// <summary>
/// Dal client all'ospite (SNZ-43): la richiesta di prendere dal corpo che è l'entità <paramref name="EntityId"/> la pila
/// <paramref name="Slot"/>, vista come <paramref name="Quantity"/> oggetti <paramref name="ItemId"/>, o tutto (<paramref name="All"/>). Ogni
/// volta che un corpo cambia, l'ospite lo fa rinascere con un numero nuovo: una richiesta partita prima trova un corpo che non c'è più e ha
/// il suo no. La risposta è un <see cref="InventoryUpdate"/>, uno per pila presa, anche se è un no.
/// </summary>
/// <param name="EntityId">Il numero dell'entità del corpo.</param>
/// <param name="Slot">La pila del corpo, nell'ordine in cui la porta; con <paramref name="All"/> non conta.</param>
/// <param name="ItemId">Che cosa c'è nella pila: se per l'ospite c'è altro, la richiesta non passa.</param>
/// <param name="Quantity">Quanti ne ha visti.</param>
/// <param name="All">Tutto ciò che entra, invece di una pila.</param>
public sealed record CorpseTake(int EntityId, int Slot, string ItemId, int Quantity, bool All)
{
    /// <summary>Il numero di tipo stabile del messaggio.</summary>
    public const byte TypeId = 17;

    public byte[] ToBytes() => NetMessage.Write(TypeId, this);

    /// <summary>La richiesta letta dai byte, o <c>null</c> se non si legge (l'ospite risponde di no).</summary>
    public static CorpseTake? FromBytes(byte[]? data) => NetMessage.Read<CorpseTake>(TypeId, data);
}
