namespace Sanzen.Core.Net.Protocol;

/// <summary>
/// Dall'ospite a tutti: la faccia di un giocatore, di un NPC o di un nemico (SNZ-147). Dolore e morte non passano di qui: ognuno li
/// ricava dalla vita che riceve già.
/// </summary>
/// <param name="Peer">Il giocatore; 0 se è un'entità.</param>
/// <param name="Entity">Il numero dell'entità; 0 se è un giocatore.</param>
/// <param name="Face">La faccia.</param>
public sealed record FaceShown(int Peer, int Entity, FaceRequest Face)
{
    /// <summary>Il numero di tipo stabile del messaggio.</summary>
    public const byte TypeId = 16;

    public byte[] ToBytes() => NetMessage.Write(TypeId, this);

    /// <summary>La faccia letta dai byte, o <c>null</c> se non si legge.</summary>
    public static FaceShown? FromBytes(byte[]? data) => NetMessage.Read<FaceShown>(TypeId, data);
}
