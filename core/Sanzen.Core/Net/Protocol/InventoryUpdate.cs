namespace Sanzen.Core.Net.Protocol;

/// <summary>
/// Dall'ospite a un client: un cambio del suo inventario già deciso (una pila tolta, aggiunta o spostata nella griglia), la risposta
/// alla sua richiesta (<see cref="ItemOffer"/>, <see cref="ItemArrange"/> o raccolta), o tutte e due le cose. Il client lo applica così
/// com'è e lo dice nel rapporto seguente (<see cref="CharacterReport.Applied"/>).
/// </summary>
/// <param name="Number">Il numero d'ordine del cambio per quel membro, da 1; 0 se l'inventario non cambia.</param>
/// <param name="TakenFrom">Il posto da cui si toglie la pila; <c>null</c> se si aggiunge.</param>
/// <param name="Item">La pila; <c>null</c> se l'inventario non cambia.</param>
/// <param name="Answer">Vero se risponde alla richiesta in corso del client.</param>
/// <param name="PutAt">Con <paramref name="TakenFrom"/>, il posto in cui la pila si sposta nella griglia (SNZ-198); se no <c>null</c>.</param>
/// <param name="Code">Il motivo del no, o di ciò che non è passato, da tradurre con <c>error.&lt;codice&gt;</c>; <c>null</c> se non c'è niente da dire.</param>
public sealed record InventoryUpdate(int Number, int? TakenFrom, NetItem? Item, bool Answer, string? Code, int? PutAt = null)
{
    /// <summary>Il numero di tipo stabile del messaggio.</summary>
    public const byte TypeId = 7;

    public byte[] ToBytes() => NetMessage.Write(TypeId, this);

    /// <summary>Il cambio letto dai byte, o <c>null</c> se non si legge.</summary>
    public static InventoryUpdate? FromBytes(byte[]? data) => NetMessage.Read<InventoryUpdate>(TypeId, data);
}
