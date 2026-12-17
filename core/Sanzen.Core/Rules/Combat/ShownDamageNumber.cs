namespace Sanzen.Core.Rules.Combat;

/// <summary>
/// Un numero del danno a schermo (SNZ-225, <see cref="DamageNumberBoard"/>): sopra chi, quale, in quale corsia, da quanto c'è e per quanto.
/// Da 0 a 1 della sua durata sale (<see cref="Rise"/>, svelto all'inizio e piano alla fine) e, dall'ultima parte, svanisce (<see cref="Alpha"/>).
/// </summary>
/// <param name="Target">Sopra chi.</param>
/// <param name="Number">Quale numero.</param>
/// <param name="Lane">La corsia, 0 la prima (<see cref="DamageNumberBoard.LaneOffset"/>).</param>
/// <param name="Age">Da quanti secondi c'è.</param>
/// <param name="Seconds">Quanti secondi dura; 0 per un posto vuoto.</param>
public readonly record struct ShownDamageNumber(Guid Target, DamageNumber Number, int Lane, double Age, double Seconds)
{
    // Da quale parte della durata comincia a svanire.
    private const double FadeFrom = 0.4;

    /// <summary>Se è a schermo.</summary>
    public bool IsLive => Seconds > 0 && Age < Seconds;

    /// <summary>Quanto è salito, da 0 a 1.</summary>
    public float Rise => (float)(1 - ((1 - Progress) * (1 - Progress)));

    /// <summary>Quanto si vede, da 1 a 0.</summary>
    public float Alpha => Progress <= FadeFrom ? 1f : (float)((1 - Progress) / (1 - FadeFrom));

    private double Progress => Seconds > 0 ? Math.Clamp(Age / Seconds, 0, 1) : 1;
}
