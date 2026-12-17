using Sanzen.Core.Data.Parameters;

namespace Sanzen.Core.Rules.Crafting;

/// <summary>Dove sta il termometro della fusione rispetto alla fascia giusta (§3.1).</summary>
public enum BellowsHeat
{
    /// <summary>Sotto la fascia: il minerale non fonde.</summary>
    Cold,

    /// <summary>Nella fascia.</summary>
    Right,

    /// <summary>Sopra la fascia: il minerale brucia.</summary>
    Hot,
}

/// <summary>
/// Il mantice della fusione (SNZ-274, MINIGIOCO_FABBRO §3.1): il termometro, da 0 a 1, sale di <c>heatPerPress</c> a ogni pressione e scende
/// da solo di <c>heatLossPerSecond</c> al secondo; conta il tempo passato nella fascia giusta, finché dura il mantice (<c>bellowsSeconds</c>).
/// Il conto è esatto qualunque sia il passo: il termometro scende in linea retta fra due pressioni.
/// </summary>
public sealed class SmeltBellows
{
    private readonly HandworkSmeltParameters _smelt;

    internal SmeltBellows(HandworkSmeltParameters smelt) => _smelt = smelt;

    /// <summary>Il termometro, da 0 a 1.</summary>
    public double Heat { get; private set; }

    /// <summary>Quanto è passato del mantice, al più <c>bellowsSeconds</c>.</summary>
    public double ElapsedSeconds { get; private set; }

    /// <summary>Quanto il termometro è stato nella fascia giusta.</summary>
    public double SecondsInBand { get; private set; }

    /// <summary>Vero quando il mantice è finito e comincia la colata.</summary>
    public bool IsOver => ElapsedSeconds >= _smelt.BellowsSeconds;

    /// <summary>Dove sta il termometro rispetto alla fascia.</summary>
    public BellowsHeat State => Heat < _smelt.Band[0] ? BellowsHeat.Cold : Heat > _smelt.Band[1] ? BellowsHeat.Hot : BellowsHeat.Right;

    /// <summary>Una pressione del mantice: il termometro sale, al più fino a 1. A mantice finito non fa niente.</summary>
    public void Press()
    {
        if (!IsOver)
        {
            Heat = Math.Min(1, Heat + _smelt.HeatPerPress);
        }
    }

    /// <summary>Passano <paramref name="seconds"/>: il termometro scende, mai sotto 0, e si conta il tempo nella fascia.</summary>
    public void Advance(double seconds)
    {
        var step = Math.Min(seconds, _smelt.BellowsSeconds - ElapsedSeconds);
        if (!(step > 0))
        {
            return;
        }

        var loss = _smelt.HeatLossPerSecond;
        var (low, high) = (_smelt.Band[0], _smelt.Band[1]);
        // Il termometro è nella fascia da quando scende sotto «high» a quando scende sotto «low» (mai, se «low» è 0: a 0 si ferma).
        var enters = Math.Max(0, (Heat - high) / loss);
        var leaves = low <= 0 ? step : Math.Max(0, (Heat - low) / loss);
        SecondsInBand += Math.Max(0, Math.Min(leaves, step) - Math.Min(enters, step));
        Heat = Math.Max(0, Heat - (loss * step));
        ElapsedSeconds += step;
    }
}
