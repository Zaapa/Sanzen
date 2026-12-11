namespace Sanzen.Core.Data.Parameters;

/// <summary>Il tempo di gioco (<c>time</c> in <c>parametri.json</c>).</summary>
/// <param name="DayLengthRealMinutes">Quanti minuti reali dura un giorno di gioco (T-034); maggiore di 0.</param>
public sealed record TimeParameters(int DayLengthRealMinutes);
