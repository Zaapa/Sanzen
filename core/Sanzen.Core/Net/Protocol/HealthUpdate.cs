using Sanzen.Core.Common;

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
/// <param name="Guard">Che cosa ha fatto lo scudo del colpito (SNZ-190): parato, e <paramref name="Lost"/> è ciò che resta, o parato alla perfezione.</param>
/// <param name="Down">
/// Se è KO (SNZ-203), i secondi che gli restano prima di morire, più di 0 e solo a vita zero; 0 se non è KO. A vita zero e 0 qui, è morto.
/// </param>
/// <param name="RescuedBy">Da KO, chi lo sta rianimando secondo l'ospite (SNZ-203): tutti lo vedono in ginocchio su di lui; se no <c>null</c>.</param>
/// <param name="Burn">Il colpo è della bruciatura (SNZ-298): si vede col suo numero, e non fa trasalire nessuno.</param>
public sealed record HealthUpdate(Guid CombatantId, int Health, int Max, Guid? HitBy, int Lost, bool Dodged = false, GuardOutcome Guard = GuardOutcome.None, double Down = 0, Guid? RescuedBy = null, bool Burn = false)
{
    /// <summary>Il numero di tipo stabile del messaggio.</summary>
    public const byte TypeId = 11;

    public byte[] ToBytes() => NetMessage.Write(TypeId, this);

    /// <summary>
    /// La vita letta dai byte, o <c>null</c> se non si legge o non sta in piedi (sotto zero, senza una massima, uno scudo che non c'è, o un KO
    /// con della vita, o che non è un numero di secondi, o chi rianima uno che non è KO).
    /// </summary>
    public static HealthUpdate? FromBytes(byte[]? data) =>
        NetMessage.Read<HealthUpdate>(TypeId, data) is { Health: >= 0, Max: >= 1 } update && Enum.IsDefined(update.Guard)
            && double.IsFinite(update.Down) && update.Down >= 0 && (update.Down == 0 || update.Health == 0) && (update.RescuedBy is null || update.Down > 0)
            ? update : null;

    /// <summary>Se è KO (SNZ-203).</summary>
    public bool IsDown => Down > 0;
}
