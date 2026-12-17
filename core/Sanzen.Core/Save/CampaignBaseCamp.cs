namespace Sanzen.Core.Save;

/// <summary>
/// Il campo base del gruppo (ARCHITETTURA §8.2, dalla versione 9): le strutture costruite sui lotti (SNZ-26), nell'ordine in cui sono
/// nate. Il baule condiviso arriverà con la sua card (T-025).
/// </summary>
public sealed record CampaignBaseCamp(IReadOnlyList<CampaignPlot> Plots)
{
    /// <summary>Il campo di una partita nuova: niente costruito.</summary>
    public static CampaignBaseCamp Empty { get; } = new([]);
}
