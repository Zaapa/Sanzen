using Sanzen.Core.Data.Definitions;

namespace Sanzen.Core.Rules.Ai;

/// <summary>Come si vede la sala durante il buio del boss (SNZ-394), su ogni schermo.</summary>
public enum BossShade
{
    /// <summary>Come sempre: le luci accese, niente nero.</summary>
    Lit,

    /// <summary>Tutto nero: niente luci, niente ambiente, niente sagome; restano solo gli occhi del boss.</summary>
    Black,

    /// <summary>Il lampo breve prima dell'attacco: la sala si vede per un attimo.</summary>
    Flash,
}

/// <summary>
/// Il buio del boss nel tempo (SNZ-394): nero dall'istante in cui il lampione si spegne (<see cref="BossMoveDef.AtSeconds"/>) fino alla luce della
/// riaccensione (<see cref="BossDarkDef.LitSeconds"/>), col lampo (<see cref="BossDarkDef.FlashSeconds"/>) che finisce
/// <see cref="BossDarkDef.FlashLeadSeconds"/> prima della riaccensione. Ogni PC lo conta dal gesto che gli arriva (<see cref="BossShow"/>), quindi
/// tutti vedono il buio insieme, come lo decide chi decide: la riaccensione è un gesto suo, e fino ad allora resta nero.
/// </summary>
public static class BossDarkness
{
    /// <summary>Come si vede a <paramref name="seconds"/> dall'inizio della mossa <paramref name="move"/>; per una mossa senza buio sempre acceso.</summary>
    public static BossShade During(BossMoveDef move, double seconds)
    {
        ArgumentNullException.ThrowIfNull(move);
        if (move.Dark is not { } dark || seconds < move.AtSeconds)
        {
            return BossShade.Lit;
        }

        var flashEnds = move.Seconds + dark.DarkSeconds - dark.FlashLeadSeconds;
        return dark.FlashSeconds > 0 && seconds >= flashEnds - dark.FlashSeconds && seconds < flashEnds ? BossShade.Flash : BossShade.Black;
    }

    /// <summary>Come si vede a <paramref name="seconds"/> dall'inizio della riaccensione: nero finché la luce non torna.</summary>
    public static BossShade Relighting(BossDarkDef dark, double seconds)
    {
        ArgumentNullException.ThrowIfNull(dark);
        return seconds < dark.LitSeconds ? BossShade.Black : BossShade.Lit;
    }
}
