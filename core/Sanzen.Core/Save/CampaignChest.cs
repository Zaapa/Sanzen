using Sanzen.Core.Data.Ids;

namespace Sanzen.Core.Save;

/// <summary>
/// Una cassa salvata (ARCHITETTURA §8.2, SNZ-241, dalla versione 15 dello schema): la chiave del suo marcatore (<c>Levels/GatheringMarkers.KeyOf</c>),
/// la voce di <c>raccolta.json</c> da cui ha la griglia, la settimana del dungeon in cui si è riempita (<c>null</c> fuori dal dungeon) e le sue
/// pile coi loro posti, come quelle dell'inventario. Una pila senza un posto giusto la rimette a posto la lettura (<see cref="CampaignCodec.Read"/>).
/// </summary>
/// <param name="Key">Il luogo e il marcatore.</param>
/// <param name="GatheringId">La voce della cassa.</param>
/// <param name="Week">Il seme della settimana del piano; <c>null</c> fuori dal dungeon.</param>
/// <param name="Items">Le pile della cassa coi loro posti.</param>
public sealed record CampaignChest(string Key, GatheringId GatheringId, long? Week, IReadOnlyList<PlacedStack> Items);
