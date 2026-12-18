namespace Sanzen.Core.Net.Protocol;

/// <summary>
/// Dal client all'ospite (SNZ-275, §6, passo 3): le fasi dopo la colata sono finite, una per fase e in ordine. L'ospite calcola i punteggi, il
/// grado e l'esperienza, controlla col suo orologio che le fasi siano durate almeno i loro minimi, mette il prodotto col suo grado nel deposito
/// e libera la struttura; risponde con <see cref="HandworkAnswer"/>.
/// </summary>
/// <param name="Phases">Le fasi dopo la colata, come le ha giocate.</param>
public sealed record HandworkFinish(IReadOnlyList<NetHandworkPhase> Phases)
{
    /// <summary>Il numero di tipo stabile del messaggio.</summary>
    public const byte TypeId = 34;

    /// <summary>Le fasi dopo la colata, al più: quelle di un lavoro (<c>HandworkDef.MostPhases</c>, 6) meno la prima.</summary>
    public const int MostPhases = 5;

    public byte[] ToBytes() => NetMessage.Write(TypeId, this);

    /// <summary>La fine letta dai byte, o <c>null</c> se non si legge, ha più fasi di un lavoro o una fase con troppi gesti.</summary>
    public static HandworkFinish? FromBytes(byte[]? data) =>
        NetMessage.Read<HandworkFinish>(TypeId, data) is { Phases: { Count: <= MostPhases } phases } finish
        && phases.All(phase => phase is { IsReadable: true })
            ? finish
            : null;
}
