namespace Sanzen.Core.Save;

/// <summary>
/// Le righe di «Continua» (T-007, RF-01) dalle voci di <see cref="CampaignStore.List"/>, nello stesso
/// ordine: le partite col nome e il giorno raggiunto, poi i file che non si leggono, ognuno col suo
/// percorso e la chiave del motivo, così la persona sa quale file è rotto e le altre restano caricabili.
/// </summary>
public static class ContinueList
{
    public const string ErrorKeyPrefix = "error.";

    /// <summary>«Continua» è attivo se c'è almeno una voce, anche solo un file rotto, che così si vede.</summary>
    public static bool IsAvailable(IReadOnlyList<CampaignListEntry> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);
        return entries.Count > 0;
    }

    public static IReadOnlyList<ContinueEntry> From(IReadOnlyList<CampaignListEntry> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);
        return [.. entries.Select(Row)];
    }

    private static ContinueEntry Row(CampaignListEntry entry)
    {
        var path = $"{CampaignStore.CampaignsDirectory}/{entry.DirectoryName}/{CampaignStore.CampaignFile}";
        return entry.Campaign is { } campaign
            ? new ContinueEntry(path, campaign.CampaignId, campaign.Name, campaign.Time.GameDay, null)
            : new ContinueEntry(path, null, null, null, ErrorKeyPrefix + (entry.Error?.Code ?? SaveErrorCodes.SaveUnreadable));
    }
}
