namespace Sanzen.Core.Net.Protocol;

/// <summary>
/// Dall'ospite a tutti: la vita di chi combatte, personaggio o nemico, ogni volta che cambia, e tutte a chi entra
/// (SNZ-92). È il solo modo in cui sul client cambia la vita di qualcuno.
/// </summary>
/// <param name="CombatantId">Chi: il <c>characterId</c> di un personaggio, o l'identità nata col nemico.</param>
/// <param name="Health">La vita di adesso; 0 se è morto.</param>
/// <param name="Max">La vita massima di adesso, almeno 1: serve alla barra sopra i compagni (SNZ-94).</param>
/// <param name="HitBy">Chi l'ha colpito, se cambia per un colpo; se no <c>null</c> (una cura, chi entra).</param>
/// <param name="Lost">I punti persi col colpo.</param>
/// <param name="Dodged">Il colpo di <paramref name="HitBy"/> l'ha schivato (SNZ-113): la vita è quella di prima, e si vede il segno della schivata.</param>
public sealed record HealthUpdate(Guid CombatantId, int Health, int Max, Guid? HitBy, int Lost, bool Dodged = false)
{
    /// <summary>Il numero di tipo stabile del messaggio.</summary>
    public const byte TypeId = 11;

    public byte[] ToBytes() => NetMessage.Write(TypeId, this);

    /// <summary>La vita letta dai byte, o <c>null</c> se non si legge o non sta in piedi (sotto zero, o senza una massima).</summary>
    public static HealthUpdate? FromBytes(byte[]? data) =>
        NetMessage.Read<HealthUpdate>(TypeId, data) is { Health: >= 0, Max: >= 1 } update ? update : null;
}
