namespace Sanzen.Core.Save;

/// <summary>
/// Un nodo di risorse consumato o un oggetto distruttibile rotto (SNZ-34, dalla versione 10 del salvataggio): chi è, con la chiave
/// del suo marcatore (<c>Levels/GatheringMarkers.KeyOf</c>), e il giorno di gioco in cui torna com'era.
/// </summary>
/// <param name="Key">Il luogo e il marcatore.</param>
/// <param name="ReadyDay">Il giorno di gioco (<see cref="CampaignTime.GameDay"/>) da cui è di nuovo intero.</param>
public sealed record CampaignSpentSpot(string Key, int ReadyDay);
