namespace Sanzen.Core.Net.Protocol;

/// <summary>
/// Dall'ospite al client (SNZ-367): la risposta a una presa o a una consegna (<see cref="QuestRequest"/>). <paramref name="Code"/> <c>null</c> è il
/// sì; se no è il motivo (<c>GuildErrorCodes</c>, o il codice di chi non ha un personaggio). Per una consegna riuscita <paramref name="Coins"/> sono
/// le monete del premio, già messe nello zaino dall'ospite coi cambi dell'inventario; 0 altrimenti.
/// </summary>
public sealed record QuestAnswer(string Act, string Quest, string? Code, int Coins)
{
    /// <summary>Il numero di tipo stabile del messaggio.</summary>
    public const byte TypeId = 43;

    public byte[] ToBytes() => NetMessage.Write(TypeId, this);

    /// <summary>La risposta letta dai byte, o <c>null</c> se non si legge.</summary>
    public static QuestAnswer? FromBytes(byte[]? data) => NetMessage.Read<QuestAnswer>(TypeId, data);
}
