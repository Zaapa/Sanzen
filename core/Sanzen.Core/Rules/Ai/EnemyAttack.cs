using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Parameters;

namespace Sanzen.Core.Rules.Ai;

/// <summary>
/// I tempi e la strada dell'attacco di un nemico (SNZ-175), dall'abilità che usa: quando arriva il colpo, per quanto resta impegnato,
/// fin dove arriva e, se l'attacco ha lo spostamento (<see cref="LungeDef"/>), quanta strada fa. Vale per ogni specie: il codice non
/// ne conosce nessuna.
/// </summary>
public static class EnemyAttack
{
    /// <summary>Dopo quanti secondi dall'inizio del gesto arriva il colpo: quelli dell'abilità, o <c>enemies.windupSeconds</c>.</summary>
    public static double StrikeSeconds(AbilityDef attack, EnemyParameters parameters)
    {
        ArgumentNullException.ThrowIfNull(attack);
        ArgumentNullException.ThrowIfNull(parameters);
        return attack.WindupSeconds ?? parameters.WindupSeconds;
    }

    /// <summary>Per quanti secondi dall'inizio del gesto non fa altro: fino al colpo, o fino alla fine dello spostamento se dura di più.</summary>
    public static double BusySeconds(AbilityDef attack, EnemyParameters parameters) =>
        Math.Max(StrikeSeconds(attack, parameters), attack.Lunge?.EndSeconds ?? 0);

    /// <summary>Fin dove arriva, in metri: la portata dell'abilità e la strada che fa prima del colpo.</summary>
    public static double Reach(AbilityDef attack, EnemyParameters parameters) =>
        StrikeSeconds(attack, parameters) is var strike && attack.Lunge is { } lunge ? attack.Targeting.Range + lunge.MetresAt(strike) : attack.Targeting.Range;

    /// <summary>
    /// Quanta parte della strada fa, fra 0 e 1, se al distacco il bersaglio sta a <paramref name="distance"/> metri: tutta se basta
    /// appena, meno se il bersaglio è più vicino, così il colpo cade <see cref="LungeDef.StopShort"/> metri prima di lui.
    /// </summary>
    public static double LungeShare(LungeDef lunge, double strikeSeconds, double distance)
    {
        ArgumentNullException.ThrowIfNull(lunge);
        var way = lunge.MetresAt(strikeSeconds);
        return way > 0 ? Math.Clamp((distance - lunge.StopShort) / way, 0, 1) : 1;
    }

    /// <summary>I metri da fare fra <paramref name="from"/> e <paramref name="to"/> secondi dall'inizio del gesto, con la parte <paramref name="share"/>.</summary>
    public static double LungeMetres(LungeDef lunge, double share, double from, double to)
    {
        ArgumentNullException.ThrowIfNull(lunge);
        return (lunge.MetresAt(to) - lunge.MetresAt(from)) * share;
    }
}
