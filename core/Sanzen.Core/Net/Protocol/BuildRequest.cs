namespace Sanzen.Core.Net.Protocol;

/// <summary>
/// Dal client all'ospite (SNZ-26): il suo personaggio costruisce la struttura <paramref name="StructureId"/> sul lotto
/// <paramref name="PlotId"/> del campo base, pagando con il suo inventario. Decide l'ospite, con <c>Rules/Building</c>: toglie il costo,
/// mette la struttura e salva, poi manda i cambi e la risposta (<see cref="InventoryUpdate"/>, anche se è un no) e a tutti il campo
/// (<see cref="BaseCampUpdate"/>).
/// </summary>
/// <param name="PlotId">Il lotto, col suo nome (<c>&lt;x&gt;_&lt;z&gt;</c>).</param>
/// <param name="StructureId">La struttura, come in <c>strutture.json</c>.</param>
public sealed record BuildRequest(string PlotId, string StructureId)
{
    /// <summary>Il numero di tipo stabile del messaggio (il 20 è di un altro ramo).</summary>
    public const byte TypeId = 24;

    public byte[] ToBytes() => NetMessage.Write(TypeId, this);

    /// <summary>La richiesta letta dai byte, o <c>null</c> se non si legge o non nomina un lotto e una struttura (l'ospite risponde di no).</summary>
    public static BuildRequest? FromBytes(byte[]? data) =>
        NetMessage.Read<BuildRequest>(TypeId, data) is { PlotId.Length: > 0, StructureId.Length: > 0 } request ? request : null;
}
