using System.Numerics;
using Sanzen.Core.Data.Definitions;

namespace Sanzen.Core.Rules.Ai;

/// <summary>
/// Le regole delle mosse di un boss (SNZ-40, <see cref="BossDef"/>): quale fa adesso, se la Giravolta andata a vuoto lo fa inciampare, dove riappare
/// dopo il buio. Le esegue e le mostra il gioco (<c>gioco/src/Gameplay/Enemies/BossFighter</c>), su chi decide; il caso lo dà lui, fra 0 e 1.
/// </summary>
public static class BossMoves
{
    /// <summary>
    /// La mossa che fa adesso, col suo numero in <see cref="BossDef.Moves"/>, quando il bersaglio sta a <paramref name="distance"/> metri: fra quelle
    /// la cui distanza lo comprende, coi pesi e il caso <paramref name="roll"/>. Il buio non segue il buio, e dopo il buio (<paramref name="afterDark"/>)
    /// vale solo una mossa che ha la sua riaccensione; l'Editto non chiama se ci sono già <see cref="BossSummonDef.MostAllies"/> dei suoi
    /// (<paramref name="allies"/>). −1 se nessuna va bene.
    /// </summary>
    public static int Choose(BossDef boss, double distance, double roll, BossMoveKind? last, int allies, bool afterDark = false)
    {
        ArgumentNullException.ThrowIfNull(boss);
        var total = 0.0;
        for (var index = 0; index < boss.Moves.Count; index++)
        {
            total += Fits(boss.Moves[index], distance, last, allies, afterDark) ? boss.Moves[index].Weight : 0;
        }

        if (total <= 0)
        {
            return -1;
        }

        var aim = Math.Clamp(roll, 0, 1) * total;
        var chosen = -1;
        for (var index = 0; index < boss.Moves.Count; index++)
        {
            if (!Fits(boss.Moves[index], distance, last, allies, afterDark))
            {
                continue;
            }

            chosen = index;
            aim -= boss.Moves[index].Weight;
            if (aim < 0)
            {
                break;
            }
        }

        return chosen;
    }

    private static bool Fits(BossMoveDef move, double distance, BossMoveKind? last, int allies, bool afterDark) =>
        distance >= move.MinMetres && distance <= move.MaxMetres
        && !(move.Kind == BossMoveKind.Darkness && (last == BossMoveKind.Darkness || afterDark))
        && !(afterDark && move.Relight is null)
        && !(move.Summon is { } summon && allies >= summon.MostAllies);

    /// <summary>
    /// Quanti ne chiama l'Editto (SNZ-394): <see cref="BossSummonDef.Count"/>, e <see cref="BossSummonDef.PerPlayer"/> in più per ogni giocatore oltre
    /// il primo (<paramref name="players"/>, almeno uno: chi lo vede); mai tanti che i suoi vivi (<paramref name="allies"/>) passino
    /// <see cref="BossSummonDef.MostAllies"/>.
    /// </summary>
    public static int Summoned(BossSummonDef summon, int players, int allies)
    {
        ArgumentNullException.ThrowIfNull(summon);
        var wanted = summon.Count + (summon.PerPlayer * (Math.Max(1, players) - 1));
        return Math.Clamp(wanted, 0, Math.Max(0, summon.MostAllies - allies));
    }

    /// <summary>Se la Giravolta che non ha colpito nessuno (<paramref name="hitAnyone"/> falso) lo fa inciampare, col caso <paramref name="roll"/>.</summary>
    public static bool Stumbles(BossMoveDef move, bool hitAnyone, double roll)
    {
        ArgumentNullException.ThrowIfNull(move);
        return !hitAnyone && move.Stumble is { } stumble && roll < stumble.Chance;
    }

    /// <summary>
    /// Dove riappare dopo il buio: fra i punti liberi <paramref name="free"/> (li trova il gioco), solo quelli ad almeno
    /// <see cref="BossDarkDef.AwayMetres"/> in piano da ogni giocatore, mai addosso a uno; fra questi lo sceglie il caso <paramref name="roll"/>.
    /// <c>null</c> se nessuno va bene: resta dov'è.
    /// </summary>
    public static Vector3? Reappear(BossDarkDef dark, IReadOnlyList<Vector3> free, IReadOnlyList<Vector3> players, double roll)
    {
        ArgumentNullException.ThrowIfNull(dark);
        ArgumentNullException.ThrowIfNull(free);
        ArgumentNullException.ThrowIfNull(players);
        var good = free.Where(spot => players.All(player => Flat(spot - player) >= dark.AwayMetres)).ToList();
        return good.Count == 0 ? null : good[Math.Min(good.Count - 1, (int)(Math.Clamp(roll, 0, 1) * good.Count))];
    }

    /// <summary>La lunghezza in piano di <paramref name="offset"/>, senza l'altezza.</summary>
    public static double Flat(Vector3 offset) => Math.Sqrt((offset.X * offset.X) + (offset.Z * offset.Z));
}
