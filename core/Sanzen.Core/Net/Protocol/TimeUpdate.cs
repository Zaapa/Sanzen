using Sanzen.Core.Common;

namespace Sanzen.Core.Net.Protocol;

/// <summary>
/// Dall'ospite a un client: che giorno è e che ora fa nella partita (SNZ-23, ARCHITETTURA §6.4). Parte quando il client entra nel
/// mondo, a ogni salto dell'ora e ogni <see cref="NetTiming.TimeIntervalSec"/> secondi; in mezzo il client va avanti da sé.
/// </summary>
/// <param name="Day">Il giorno, da 1 a <see cref="GameTimeLimits.MaxDay"/>.</param>
/// <param name="MinuteOfDay">Il minuto del giorno, da 0 a 1439.</param>
/// <param name="PartOfMinute">La parte già passata del minuto in corso, da 0 a 1 escluso.</param>
/// <param name="TotalGameMinutes">Il tempo di gioco trascorso, in minuti.</param>
/// <param name="IsPassing">Falso se l'ospite è in pausa: il client si ferma su quest'ora.</param>
public sealed record TimeUpdate(int Day, int MinuteOfDay, double PartOfMinute, long TotalGameMinutes, bool IsPassing)
{
    /// <summary>Il numero di tipo stabile del messaggio.</summary>
    public const byte TypeId = 14;

    public byte[] ToBytes() => NetMessage.Write(TypeId, this);

    /// <summary>L'ora letta dai byte, o <c>null</c> se non si legge o non esiste.</summary>
    public static TimeUpdate? FromBytes(byte[]? data) =>
        NetMessage.Read<TimeUpdate>(TypeId, data) is
        {
            Day: >= 1 and <= GameTimeLimits.MaxDay,
            MinuteOfDay: >= 0 and < GameTimeLimits.MinutesPerDay,
            PartOfMinute: >= 0 and < 1,
            TotalGameMinutes: >= 0 and <= (long)GameTimeLimits.MaxDay * GameTimeLimits.MinutesPerDay,
        } update ? update : null;
}
