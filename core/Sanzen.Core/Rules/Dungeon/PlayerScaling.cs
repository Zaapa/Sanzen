using Sanzen.Core.Data.Parameters;

namespace Sanzen.Core.Rules.Dungeon;

/// <summary>
/// I nemici secondo il numero di giocatori collegati (SNZ-22, RF-07), dalla tabella di <c>difficolta_giocatori.json</c>
/// (<see cref="PlayerDifficulty"/>). Si legge alla nascita di ogni nemico: chi è già nato non cambia quando un giocatore entra o esce.
/// <list type="bullet">
/// <item>La riga: quella dei giocatori collegati; con nessuno (il server dedicato vuoto) quella di 1, oltre l'ultima l'ultima.</item>
/// <item>La vita: la vita massima della specie per <see cref="PlayerRow.HealthMultiplier"/>. Il danno dei nemici non cambia.</item>
/// <item>Quanti nemici nascono da un punto <c>nemico</c> pieno: un numero fra <c>[min, max]</c> della fascia del piano, per
/// <see cref="PlayerRow.EnemyCountMultiplier"/>, arrotondato al più vicino (il mezzo in su), almeno 1. Fuori dalle fasce, e fuori dal
/// dungeon, 1 per il moltiplicatore.</item>
/// <item>La probabilità che un punto sia pieno: quella della fascia; fuori, <c>dungeon.floor.enemyChance</c>.</item>
/// </list>
/// </summary>
public static class PlayerScaling
{
    /// <summary>La riga per <paramref name="players"/> giocatori collegati.</summary>
    public static PlayerRow RowFor(PlayerDifficulty table, int players)
    {
        ArgumentNullException.ThrowIfNull(table);
        var rows = table.PerPlayers;
        return rows.Count == 0 ? PlayerDifficulty.Neutral.PerPlayers[0] : rows[Math.Clamp(players, 1, rows.Count) - 1];
    }

    /// <summary>La fascia del piano <paramref name="floor"/>; <c>null</c> se non ce n'è.</summary>
    public static DensityBand? BandOn(PlayerDifficulty table, int floor)
    {
        ArgumentNullException.ThrowIfNull(table);
        return table.Density.FirstOrDefault(band => band.IsOn(floor));
    }

    /// <summary>La probabilità che un punto <c>nemico</c> del piano sia pieno: quella della fascia, o <paramref name="fallback"/>.</summary>
    public static double EnemyChanceOn(PlayerDifficulty table, int floor, double fallback) => BandOn(table, floor)?.EnemyChance ?? fallback;

    /// <summary>Per quanto si moltiplica la vita massima di un nemico che nasce con <paramref name="players"/> giocatori collegati.</summary>
    public static double HealthMultiplier(PlayerDifficulty table, int players) => RowFor(table, players).HealthMultiplier;

    /// <summary>La vita massima di un nemico che nasce: quella della specie per il moltiplicatore, almeno 1.</summary>
    public static double MaxHealth(double speciesMaxHealth, double multiplier) => Math.Max(1, speciesMaxHealth * multiplier);

    /// <summary>
    /// Quanti nemici fa nascere un punto <c>nemico</c> pieno del piano <paramref name="floor"/> (0 fuori dal dungeon) con
    /// <paramref name="players"/> giocatori collegati; <paramref name="fraction"/> è il caso, fra 0 (compreso) e 1, che sceglie nell'intervallo.
    /// </summary>
    public static int EnemiesAt(PlayerDifficulty table, int floor, int players, double fraction)
    {
        var band = BandOn(table, floor);
        var (fewest, most) = band is null ? (1, 1) : (band.Fewest, band.Most);
        var drawn = fewest + Math.Min(most - fewest, (int)Math.Floor(Math.Clamp(fraction, 0, 1) * (most - fewest + 1)));
        var scaled = (int)Math.Round(drawn * RowFor(table, players).EnemyCountMultiplier, MidpointRounding.AwayFromZero);
        return Math.Max(1, scaled);
    }
}
