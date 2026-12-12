namespace Sanzen.Core.Net.Protocol;

/// <summary>
/// Dall'ospite ai client nella scena di gioco: i personaggi presenti, uno per pedina, a ogni ingresso e uscita.
/// Serve a «Dai a …»: la posizione è quella della pedina, il nome e il personaggio stanno qui.
/// </summary>
public sealed record PresentCharacters(IReadOnlyList<PresentCharacter> Characters)
{
    /// <summary>Il numero di tipo stabile del messaggio.</summary>
    public const byte TypeId = 8;

    public byte[] ToBytes() => NetMessage.Write(TypeId, this);

    /// <summary>L'elenco letto dai byte, o <c>null</c> se non si legge (il client tiene quello di prima).</summary>
    public static PresentCharacters? FromBytes(byte[]? data) => NetMessage.Read<PresentCharacters>(TypeId, data);
}
