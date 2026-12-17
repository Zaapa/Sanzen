namespace Sanzen.Core.Save;

/// <summary>
/// La mappa del gruppo in un dungeon (ARCHITETTURA §8.2, dalla versione 14, SNZ-243): il dungeon (l'id del bioma), la settimana del seme con
/// cui è scritta e i piani. Col seme nuovo del reset non vale più: la regola è <see cref="Rules.Dungeon.DungeonCharts"/>.
/// </summary>
public sealed record CampaignDungeonMap(string Dungeon, long Week, IReadOnlyList<CampaignFloorMap> Floors);

/// <summary>Le zone scritte nella mappa di un piano, coi numeri della forma della sua mappa (<see cref="Rules.Dungeon.FloorChart"/>).</summary>
public sealed record CampaignFloorMap(int Floor, IReadOnlyList<int> Areas);
