using Sanzen.Core.Data.Ids;
using Sanzen.Core.Rules.Inventory;

namespace Sanzen.Core.Rules.World;

/// <summary>
/// Una cassa che si apre (SNZ-241): la sua chiave, la voce di <c>raccolta.json</c> da cui ha la griglia, la settimana del dungeon in cui si
/// è riempita (<c>null</c> fuori dal dungeon) e ciò che c'è dentro, ogni pila al suo posto.
/// </summary>
/// <param name="Key">Il luogo e il marcatore (<c>Levels/GatheringMarkers.KeyOf</c>), uguale su ogni PC.</param>
/// <param name="Definition">La voce della cassa.</param>
/// <param name="Week">Il seme della settimana del piano in cui si è riempita; <c>null</c> fuori dal dungeon, dove non si azzera.</param>
/// <param name="Items">Le pile, nella griglia della cassa.</param>
public sealed record Chest(string Key, GatheringId Definition, long? Week, CharacterInventory Items);
