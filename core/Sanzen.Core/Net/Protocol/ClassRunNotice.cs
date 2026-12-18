namespace Sanzen.Core.Net.Protocol;

/// <summary>
/// Dall'ospite al client (SNZ-347): la run del suo personaggio nel dungeon è finita, e <paramref name="Points"/> punti sono andati alla classe
/// <paramref name="Class"/>, quella della run; <paramref name="Died"/> se è finita con la morte (anche divorati dal reset). Il client lo mostra
/// («‹Classe›: +N punti»); i punti nuovi arrivano come sempre con <see cref="ProgressUpdate.Classes"/>.
/// </summary>
public sealed record ClassRunNotice(Guid CharacterId, string Class, int Points, bool Died)
{
    /// <summary>Il numero di tipo stabile del messaggio.</summary>
    public const byte TypeId = 41;

    public byte[] ToBytes() => NetMessage.Write(TypeId, this);

    /// <summary>L'avviso letto dai byte, o <c>null</c> se non si legge.</summary>
    public static ClassRunNotice? FromBytes(byte[]? data) => NetMessage.Read<ClassRunNotice>(TypeId, data);
}
