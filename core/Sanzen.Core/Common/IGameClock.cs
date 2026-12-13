namespace Sanzen.Core.Common;

/// <summary>Il tempo di gioco trascorso (ARCHITETTURA §8.2, §9.2): i timer delle regole scrivono le loro scadenze in questi minuti.</summary>
public interface IGameClock
{
    /// <summary>I minuti di gioco dall'inizio del primo giorno; non tornano mai indietro.</summary>
    long TotalGameMinutes { get; }
}
