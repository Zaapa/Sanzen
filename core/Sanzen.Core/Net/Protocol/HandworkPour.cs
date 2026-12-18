namespace Sanzen.Core.Net.Protocol;

/// <summary>
/// Dal client all'ospite (SNZ-275, §6, passo 2): la prima fase del lavoro a mano è finita, ed è la colata. L'ospite calcola il punteggio dai
/// gesti, controlla col suo orologio che la fase sia durata almeno il suo minimo e toglie i materiali meno il risparmio; risponde con
/// <see cref="HandworkAnswer"/>. Il client comincia la fase dopo alla risposta.
/// </summary>
/// <param name="Phase">La prima fase, come l'ha giocata.</param>
public sealed record HandworkPour(NetHandworkPhase Phase)
{
    /// <summary>Il numero di tipo stabile del messaggio.</summary>
    public const byte TypeId = 33;

    public byte[] ToBytes() => NetMessage.Write(TypeId, this);

    /// <summary>La colata letta dai byte, o <c>null</c> se non si legge o ha troppi gesti.</summary>
    public static HandworkPour? FromBytes(byte[]? data) =>
        NetMessage.Read<HandworkPour>(TypeId, data) is { Phase.IsReadable: true } pour ? pour : null;
}
