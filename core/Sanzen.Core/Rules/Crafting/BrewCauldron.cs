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
/// Il calderone (SNZ-281, MINIGIOCO_ALCHIMISTA §3.2): il termometro, da 0 a 1, sale di <c>heatPerPress</c> a ogni pressione e scende da solo
/// di <c>heatLossPerSecond</c> al secondo, come il mantice della fusione (<see cref="SmeltBellows"/>); gli stadi della fase passano uno dopo
/// l'altro, <c>stageSeconds</c> ciascuno, e ognuno ha la sua fascia di calore. Conta il tempo col calore nella fascia dello stadio e quello
/// con la mescolata fra i giri al secondo giusti (<c>stirTurnsPerSecond</c>). Il conto è esatto qualunque sia il passo: il termometro scende
/// in linea retta fra due pressioni, e un passo che scavalca il cambio di stadio si divide lì.
/// </summary>
public sealed class BrewCauldron
{
    // Un passo a virgola mobile che arriva a meno di questo dalla fine dello stadio lo chiude: la somma di tanti passi piccoli non lo tiene
    // aperto per un niente.
    private const double Tolerance = 1e-9;

    private readonly HandworkBrewParameters _brew;
    private readonly IReadOnlyList<BrewHeat> _stages;
    private int _stage;
    private double _stageElapsed;

    internal BrewCauldron(HandworkBrewParameters brew, BrewPhaseDef phase)
    {
        _brew = brew;
        _stages = phase.Heat;
    }

    /// <summary>Il termometro, da 0 a 1.</summary>
    public double Heat { get; private set; }

    /// <summary>Lo stadio in corso, dal primo (0); a calderone finito, l'ultimo.</summary>
    public int Stage => Math.Min(_stage, _stages.Count - 1);

    /// <summary>Quanti stadi ha la fase.</summary>
    public int StageCount => _stages.Count;

    /// <summary>La fascia di calore dello stadio in corso.</summary>
    public BrewHeat StageHeat => _stages[Stage];

    /// <summary>Quanto è passato del calderone, al più tutti i suoi stadi.</summary>
    public double ElapsedSeconds => (_stage * _brew.StageSeconds) + _stageElapsed;

    /// <summary>Quanto il calore è stato nella fascia del suo stadio.</summary>
    public double SecondsHeatInBand { get; private set; }

    /// <summary>Quanto la mescolata è stata nella sua fascia.</summary>
    public double SecondsStirInBand { get; private set; }

    /// <summary>Vero quando tutti gli stadi sono passati.</summary>
    public bool IsOver => _stage >= _stages.Count;

    /// <summary>Dove sta il termometro rispetto alla fascia dello stadio in corso.</summary>
    public BellowsHeat State
    {
        get
        {
            var band = _brew.Bands.Of(StageHeat);
            return Heat < band[0] ? BellowsHeat.Cold : Heat > band[1] ? BellowsHeat.Hot : BellowsHeat.Right;
        }
    }

    /// <summary>Com'è una mescolata di <paramref name="turnsPerSecond"/> giri al secondo rispetto alla fascia giusta.</summary>
    public BrewStir StirOf(double turnsPerSecond)
    {
        var range = _brew.StirTurnsPerSecond;
        return !(turnsPerSecond >= range[0]) ? BrewStir.Slow : turnsPerSecond > range[1] ? BrewStir.Fast : BrewStir.Right;
    }

    /// <summary>Una pressione di Lavora (il soffietto, un ciocco): il termometro sale, al più fino a 1. A calderone finito non fa niente.</summary>
    public void Press()
    {
        if (!IsOver)
        {
            Heat = Math.Min(1, Heat + _brew.HeatPerPress);
        }
    }

    /// <summary>
    /// Passano <paramref name="seconds"/> mescolando a <paramref name="turnsPerSecond"/> giri al secondo: il termometro scende, mai sotto 0, e si
    /// contano il tempo col calore nella fascia dello stadio e quello con la mescolata nella sua. Al cambio di stadio la fascia si sposta.
    /// </summary>
    public void Advance(double seconds, double turnsPerSecond)
    {
        var left = seconds;
        var stirring = StirOf(turnsPerSecond) == BrewStir.Right;
        while (left > 0 && !IsOver)
        {
            var step = Math.Min(left, _brew.StageSeconds - _stageElapsed);
            if (step > 0)
            {
                Cool(step, _brew.Bands.Of(_stages[_stage]));
                SecondsStirInBand += stirring ? step : 0;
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

    // Il termometro scende per «step» secondi nella fascia [low, high]: è dentro da quando scende sotto «high» a quando scende sotto «low»
    // (sempre, se «low» è 0: a 0 si ferma).
    private void Cool(double step, IReadOnlyList<double> band)
    {
        var loss = _brew.HeatLossPerSecond;
        var (low, high) = (band[0], band[1]);
        var enters = Math.Max(0, (Heat - high) / loss);
        var leaves = low <= 0 ? step : Math.Max(0, (Heat - low) / loss);
        SecondsHeatInBand += Math.Max(0, Math.Min(leaves, step) - Math.Min(enters, step));
        Heat = Math.Max(0, Heat - (loss * step));
    }
}
