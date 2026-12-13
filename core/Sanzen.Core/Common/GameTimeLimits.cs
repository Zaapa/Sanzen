namespace Sanzen.Core.Common;

/// <summary>Fin dove arriva il tempo di gioco (SNZ-23), uguale per il calendario, per i salvataggi e per l'ora detta ai client.</summary>
public static class GameTimeLimits
{
    public const int MinutesPerDay = 1440;

    /// <summary>L'ultimo giorno: a 20 minuti l'uno sono quasi 40 anni di gioco. Il calendario si ferma al suo ultimo minuto.</summary>
    public const int MaxDay = 1_000_000;

    /// <summary>Il tempo trascorso a quel minuto di quel giorno: al giorno 1, minuto 0, è zero.</summary>
    public static long ElapsedAt(int day, int minuteOfDay) => ((day - 1) * (long)MinutesPerDay) + minuteOfDay;
}
