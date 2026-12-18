using Sanzen.Core.Data.Ids;

namespace Sanzen.Core.Save;

/// <summary>
/// Le quest di un personaggio salvato (SNZ-366, dalla versione 20), la sua bacheca personale:
/// <c>{ "week": 3, "board": [ "hunt_pit_grub", … ], "active": [ { "quest": "hunt_pit_grub", "count": 5 } ], "done": [ "depth_3" ] }</c>, la
/// settimana dei suoi annunci (<c>null</c> se non ha mai guardato la bacheca), gli annunci, le quest prese col loro conto e quelle consegnate nella
/// settimana. Le regole sono in <c>Rules/Guild</c> (<c>QuestJournal</c>); il passaggio fra le due forme sta in Godot, perché <c>Save</c> non usa
/// <c>Rules</c> (§11.4).
/// </summary>
public sealed record CampaignQuests(long? Week, IReadOnlyList<QuestId> Board, IReadOnlyList<CampaignActiveQuest> Active, IReadOnlyList<QuestId> Done)
{
    /// <summary>Nessuna bacheca ancora: il personaggio appena creato, o di una partita di prima della versione 20.</summary>
    public static CampaignQuests None { get; } = new(null, [], [], []);
}

/// <summary>Una quest presa e non consegnata nel salvataggio (SNZ-366): l'annuncio e il suo conto, da 0.</summary>
public sealed record CampaignActiveQuest(QuestId Quest, int Count);
