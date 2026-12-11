using Sanzen.Core.Common;
using Sanzen.Core.Data.Registries;

namespace Sanzen.Core.Save;

/// <summary>
/// Le partite salvate su questo PC (ARCHITETTURA §8.2): una cartella per partita,
/// <c>campaigns/&lt;campaignId&gt;/campaign.json</c>, scritta con <see cref="AtomicFile"/>, così una
/// chiusura improvvisa lascia intatto il salvataggio precedente. Un file che non si legge non ferma
/// gli altri: la sua voce porta l'errore.
/// </summary>
public sealed class CampaignStore(ISaveStorage storage, ContentDb content)
{
    public const string CampaignsDirectory = "campaigns";
    public const string CampaignFile = "campaign.json";

    private readonly ISaveStorage _storage = storage;
    private readonly ContentDb _content = content;

    public static string PathOf(Guid campaignId) => $"{CampaignsDirectory}/{campaignId:D}/{CampaignFile}";

    /// <summary>
    /// Una partita nuova, al primo giorno, senza membri né personaggi, salvata subito: da qui compare
    /// in <see cref="List"/>. Il nome si scrive senza spazi in testa e in coda, e non è vuoto.
    /// </summary>
    public Result<Campaign> Create(Guid campaignId, string name, string gameVersion, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(name);
        var trimmed = name.Trim();
        if (trimmed.Length == 0)
        {
            return Result<Campaign>.Failure([new Error(SaveErrorCodes.CampaignNameEmpty, "il nome della partita è vuoto")]);
        }

        if (_storage.FileExists(PathOf(campaignId)))
        {
            throw new InvalidOperationException($"Esiste già una partita {campaignId:D}.");
        }

        var campaign = new Campaign(CampaignSchema.CurrentVersion, campaignId, trimmed, 0, now, gameVersion, CampaignTime.Start, [], []);
        return Save(campaign, now);
    }

    /// <summary>Scrive la partita con la revisione seguente e l'istante <paramref name="savedAt"/>, e la restituisce così.</summary>
    public Result<Campaign> Save(Campaign campaign, DateTimeOffset savedAt)
    {
        ArgumentNullException.ThrowIfNull(campaign);
        var saved = campaign with
        {
            SchemaVersion = CampaignSchema.CurrentVersion,
            Revision = campaign.Revision + 1,
            SavedAt = savedAt,
        };
        var path = PathOf(saved.CampaignId);
        try
        {
            AtomicFile.Write(_storage, path, CampaignCodec.Write(saved));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return Result<Campaign>.Failure([new Error(SaveErrorCodes.SaveWriteFailed, $"{path}: {exception.Message}")]);
        }

        return Result<Campaign>.Success(saved);
    }

    public Result<Campaign> Load(Guid campaignId) => Read(campaignId.ToString("D"));

    /// <summary>
    /// Le voci di «Continua»: le partite leggibili dalla più recente, poi quelle che non si aprono, con
    /// l'errore. Una cartella senza <c>campaign.json</c> (un primo salvataggio interrotto) non conta.
    /// </summary>
    public IReadOnlyList<CampaignListEntry> List()
    {
        var entries = new List<CampaignListEntry>();
        foreach (var directory in _storage.ListDirectories(CampaignsDirectory))
        {
            if (!_storage.FileExists($"{CampaignsDirectory}/{directory}/{CampaignFile}"))
            {
                continue;
            }

            var read = Read(directory);
            entries.Add(read.IsSuccess
                ? new CampaignListEntry(directory, read.Value, null)
                : new CampaignListEntry(directory, null, read.Errors[0]));
        }

        return
        [
            .. entries.Where(entry => entry.IsReadable).OrderByDescending(entry => entry.Campaign!.SavedAt),
            .. entries.Where(entry => !entry.IsReadable),
        ];
    }

    private Result<Campaign> Read(string directory)
    {
        var path = $"{CampaignsDirectory}/{directory}/{CampaignFile}";
        string text;
        try
        {
            text = _storage.ReadAllText(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return Unreadable(path, exception.Message);
        }

        var read = CampaignCodec.Read(text, _content);
        if (!read.IsSuccess)
        {
            return Result<Campaign>.Failure(read.Errors.Select(error => error with { Detail = $"{path}: {error.Detail}" }));
        }

        return string.Equals(read.Value.CampaignId.ToString("D"), directory, StringComparison.OrdinalIgnoreCase)
            ? read
            : Unreadable(path, $"campaignId {read.Value.CampaignId:D} diverso dalla cartella");
    }

    private static Result<Campaign> Unreadable(string path, string reason) =>
        Result<Campaign>.Failure([new Error(SaveErrorCodes.SaveUnreadable, $"{path}: {reason}")]);
}
