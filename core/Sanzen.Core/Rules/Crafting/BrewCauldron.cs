using Sanzen.Core.Data.Definitions.Handwork;
using Sanzen.Core.Data.Parameters;

namespace Sanzen.Core.Rules.Crafting;

/// <summary>Com'è la mescolata del calderone rispetto alla sua fascia (SNZ-281, MINIGIOCO_ALCHIMISTA §3.2).</summary>
public enum BrewStir
{
    /// <summary>Troppo piano: il fondo si attacca.</summary>
    Slow,

    /// <summary>Nella fascia.</summary>
    Right,

    /// <summary>Troppo forte: trabocca.</summary>
    Fast,
}

/// <summary>
/// Il calderone (SNZ-281, MINIGIOCO_ALCHIMISTA §3.2): gli stadi della fase passano uno dopo l'altro, <c>stageSeconds</c> ciascuno, e ognuno ha il
/// suo fuoco (dolce, vivo, forte). Dalla SNZ-377 il gesto è uno solo, la mescolata: il fuoco si tiene da sé al centro della fascia dello stadio
/// (il termometro lo mostra), e la mescolata giusta lo segue, più piano col fuoco dolce e più svelta col forte (<see cref="StirBand"/>). Conta il
/// tempo con la mescolata nella fascia del suo stadio; il calore, che è sempre nella fascia, pesa per <c>heatShare</c>. Il conto è esatto
/// qualunque sia il passo: un passo che scavalca il cambio di stadio si divide lì.
/// </summary>
public sealed class BrewCauldron
{
    // Un passo a virgola mobile che arriva a meno di questo dalla fine dello stadio lo chiude: la somma di tanti passi piccoli non lo tiene
    // aperto per un niente.
    private const double Tolerance = 1e-9;

    private readonly HandworkBrewParameters _brew;
    private readonly IReadOnlyList<BrewHeat> _stages;
    private readonly double[][] _stirBands;
    private int _stage;
    private double _stageElapsed;

    internal BrewCauldron(HandworkBrewParameters brew, BrewPhaseDef phase)
    {
        _brew = brew;
        _stages = phase.Heat;
        _stirBands = [.. new[] { BrewHeat.Low, BrewHeat.Medium, BrewHeat.High }.Select(BandOf)];
    }

    /// <summary>Il termometro, da 0 a 1: il centro della fascia dello stadio in corso.</summary>
    public double Heat => Centre(_brew.Bands.Of(StageHeat));

    /// <summary>Lo stadio in corso, dal primo (0); a calderone finito, l'ultimo.</summary>
    public int Stage => Math.Min(_stage, _stages.Count - 1);

    /// <summary>Quanti stadi ha la fase.</summary>
    public int StageCount => _stages.Count;

    /// <summary>La fascia di calore dello stadio in corso.</summary>
    public BrewHeat StageHeat => _stages[Stage];

    /// <summary>Quanto è passato del calderone, al più tutti i suoi stadi.</summary>
    public double ElapsedSeconds => (_stage * _brew.StageSeconds) + _stageElapsed;

    /// <summary>Quanto il calore è stato nella fascia del suo stadio: col fuoco che si tiene da sé, tutto il tempo passato.</summary>
    public double SecondsHeatInBand { get; private set; }

    /// <summary>Quanto la mescolata è stata nella fascia del suo stadio.</summary>
    public double SecondsStirInBand { get; private set; }

    /// <summary>Vero quando tutti gli stadi sono passati.</summary>
    public bool IsOver => _stage >= _stages.Count;

    /// <summary>Dove sta il termometro rispetto alla fascia dello stadio in corso: sempre dentro, il fuoco si tiene da sé.</summary>
    public BellowsHeat State => BellowsHeat.Right;

    /// <summary>
    /// La mescolata giusta dello stadio in corso, [da, a] giri al secondo: <c>stirTurnsPerSecond</c> col fuoco vivo, e col fuoco dolce o forte
    /// la stessa fascia nella misura del centro della sua fascia di calore rispetto al centro del vivo.
    /// </summary>
    public IReadOnlyList<double> StirBand => _stirBands[(int)StageHeat];

    /// <summary>Com'è una mescolata di <paramref name="turnsPerSecond"/> giri al secondo rispetto alla fascia giusta dello stadio in corso.</summary>
    public BrewStir StirOf(double turnsPerSecond) => StirOf(turnsPerSecond, StirBand);

    /// <summary>
    /// Passano <paramref name="seconds"/> mescolando a <paramref name="turnsPerSecond"/> giri al secondo: si conta il tempo con la mescolata nella
    /// fascia del suo stadio. Al cambio di stadio la fascia si sposta.
    /// </summary>
    public void Advance(double seconds, double turnsPerSecond)
    {
        var left = seconds;
        while (left > 0 && !IsOver)
        {
            var step = Math.Min(left, _brew.StageSeconds - _stageElapsed);
            if (step > 0)
            {
                SecondsHeatInBand += step;
                SecondsStirInBand += StirOf(turnsPerSecond, _stirBands[(int)_stages[_stage]]) == BrewStir.Right ? step : 0;
                _stageElapsed += step;
                left -= step;
            }

            if (!(step > 0) || _stageElapsed >= _brew.StageSeconds - Tolerance)
            {
                _stage++;
                _stageElapsed = 0;
            }
        }
    }

    private static double Centre(IReadOnlyList<double> band) => (band[0] + band[1]) / 2;

    private static BrewStir StirOf(double turnsPerSecond, IReadOnlyList<double> range) =>
        !(turnsPerSecond >= range[0]) ? BrewStir.Slow : turnsPerSecond > range[1] ? BrewStir.Fast : BrewStir.Right;

    /// <summary>La mescolata giusta col fuoco <paramref name="heat"/>, [da, a] giri al secondo (<see cref="StirBand"/>).</summary>
    public static double[] StirBandOf(HandworkBrewParameters brew, BrewHeat heat)
    {
        ArgumentNullException.ThrowIfNull(brew);
        var share = Centre(brew.Bands.Of(heat)) / Centre(brew.Bands.Medium);
        return [brew.StirTurnsPerSecond[0] * share, brew.StirTurnsPerSecond[1] * share];
    }

    private double[] BandOf(BrewHeat heat) => StirBandOf(_brew, heat);
}
