namespace Sanzen.Core.Net.Protocol;

/// <summary>
/// Dal client all'ospite (T-011, T-013): le scelte della creazione del personaggio, con razza, classe e job
/// come ID di testo. Decide l'ospite, con le regole della creazione, e risponde con un <see cref="CharacterOffer"/>.
/// </summary>
public sealed record CharacterCreateRequest(string Name, string Race, string CharacterClass, string Job)
{
    /// <summary>Il numero di tipo stabile del messaggio.</summary>
    public const byte TypeId = 4;

    public byte[] ToBytes() => NetMessage.Write(TypeId, this);

    /// <summary>La richiesta letta dai byte, o <c>null</c> se non si legge (l'ospite la scarta).</summary>
    public static CharacterCreateRequest? FromBytes(byte[]? data) => NetMessage.Read<CharacterCreateRequest>(TypeId, data);
}
