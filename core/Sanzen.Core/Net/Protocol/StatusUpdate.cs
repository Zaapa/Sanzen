namespace Sanzen.Core.Net.Protocol;

/// <summary>
/// Dall'ospite a tutti (SNZ-298): gli stati di chi combatte, personaggio o nemico, ogni volta che uno è messo, rinnovato, finito o tolto, e tutti quelli
/// che ci sono a chi entra. I secondi sono quelli che restano: chi lo riceve li lascia scendere da sé (<c>CombatStatuses.Show</c>).
/// </summary>
/// <param name="CombatantId">Chi: il <c>characterId</c> di un personaggio, o l'identità nata col nemico.</param>
/// <param name="Taunt">I secondi di provocazione.</param>
/// <param name="Burn">I secondi di bruciatura.</param>
/// <param name="Frozen">I secondi di congelamento.</param>
/// <param name="Tempered">I secondi in cui è temprato.</param>
/// <param name="Slowed">I secondi di rallentamento da temprato.</param>
/// <param name="Chill">Le cariche del gelo (il boss).</param>
/// <param name="Chilled">I secondi del gelo.</param>
/// <param name="Sheltered">I secondi in cui un compagno lo protegge.</param>
/// <param name="ShelteredBy">Chi lo protegge; <c>null</c> se nessuno.</param>
/// <param name="Drinking">I secondi che restano al bere una pozione (SNZ-383, protocollo 47).</param>
public sealed record StatusUpdate(Guid CombatantId, double Taunt, double Burn, double Frozen, double Tempered, double Slowed, int Chill, double Chilled, double Sheltered, Guid? ShelteredBy, double Drinking = 0)
{
    /// <summary>Il numero di tipo stabile del messaggio.</summary>
    public const byte TypeId = 38;

    // Più di così uno stato non dura: un numero più grande non viene dall'ospite.
    private const double MostSeconds = 3600;

    // Più cariche del gelo di così non ne vengono dall'ospite.
    private const int MostStacks = 100;

    public byte[] ToBytes() => NetMessage.Write(TypeId, this);

    /// <summary>
    /// Gli stati letti dai byte, o <c>null</c> se non si leggono o non stanno in piedi: un tempo che non è un numero, negativo o troppo lungo, le cariche
    /// fuori misura, o chi protegge senza la protezione.
    /// </summary>
    public static StatusUpdate? FromBytes(byte[]? data) =>
        NetMessage.Read<StatusUpdate>(TypeId, data) is { } update
        && IsTime(update.Taunt) && IsTime(update.Burn) && IsTime(update.Frozen) && IsTime(update.Tempered) && IsTime(update.Slowed) && IsTime(update.Chilled)
        && IsTime(update.Sheltered) && IsTime(update.Drinking) && update.Chill is >= 0 and <= MostStacks && (update.ShelteredBy is null || update.Sheltered > 0)
            ? update
            : null;

    private static bool IsTime(double seconds) => double.IsFinite(seconds) && seconds is >= 0 and <= MostSeconds;
}
