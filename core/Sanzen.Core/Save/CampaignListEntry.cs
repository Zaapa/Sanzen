using Sanzen.Core.Common;

namespace Sanzen.Core.Save;

/// <summary>
/// Una voce di «Continua»: la partita letta, o l'errore che la rende non caricabile (le altre voci
/// restano caricabili).
/// </summary>
public sealed record CampaignListEntry(string DirectoryName, Campaign? Campaign, Error? Error)
{
    public bool IsReadable => Campaign is not null;
}
