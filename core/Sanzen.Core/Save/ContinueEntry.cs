namespace Sanzen.Core.Save;

/// <summary>
/// Una riga di «Continua» come la mostra il menu (T-007): una partita col nome e il giorno raggiunto,
/// che si può caricare, o un file che non si legge, col suo percorso e la chiave del motivo.
/// </summary>
/// <param name="FilePath">Il file della partita, relativo alla cartella dei salvataggi.</param>
/// <param name="ErrorTextKey">La chiave delle traduzioni del motivo (<c>error.&lt;codice&gt;</c>); <c>null</c> se la partita si legge.</param>
public sealed record ContinueEntry(string FilePath, Guid? CampaignId, string? Name, int? GameDay, string? ErrorTextKey)
{
    public bool CanLoad => CampaignId is not null;
}
