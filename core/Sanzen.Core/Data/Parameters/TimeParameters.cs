namespace Sanzen.Core.Data.Parameters;

/// <summary>Il tempo di gioco (<c>time</c> in <c>parametri.json</c>).</summary>
/// <param name="DayLengthRealMinutes">Quanti minuti reali dura un giorno di gioco (T-034); maggiore di 0.</param>
/// <param name="MorningHour">L'ora del mattino, da 0 a 23: ci comincia una partita nuova e ci si sveglia dopo aver dormito (SNZ-23).</param>
public sealed record TimeParameters(int DayLengthRealMinutes, int MorningHour);
