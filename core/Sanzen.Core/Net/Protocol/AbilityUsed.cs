namespace Sanzen.Core.Net.Protocol;

/// <summary>
/// Dall'ospite agli altri client: un giocatore ha usato un'abilità, accettata (SNZ-92). Serve solo a mostrare il gesto: i
/// colpi li dice <see cref="HealthUpdate"/>. A chi l'ha chiesta non arriva, perché il suo gesto è già partito.
/// </summary>
/// <param name="CharacterId">Il personaggio che l'ha usata.</param>
/// <param name="AbilityId">L'abilità, come testo.</param>
public sealed record AbilityUsed(Guid CharacterId, string AbilityId)
{
    /// <summary>Il numero di tipo stabile del messaggio.</summary>
    public const byte TypeId = 13;

    public byte[] ToBytes() => NetMessage.Write(TypeId, this);

    /// <summary>Il gesto letto dai byte, o <c>null</c> se non si legge.</summary>
    public static AbilityUsed? FromBytes(byte[]? data) => NetMessage.Read<AbilityUsed>(TypeId, data);
}
