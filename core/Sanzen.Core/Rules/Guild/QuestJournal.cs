using Sanzen.Core.Data.Ids;

namespace Sanzen.Core.Rules.Guild;

/// <summary>Una quest presa e non consegnata (SNZ-366): quale, e il suo conto (uccisioni, o 1 per il piano raggiunto e il boss vinto).</summary>
public sealed record ActiveQuest(QuestId Quest, int Count);

/// <summary>
/// Il diario delle quest di un giocatore (SNZ-366, docs/BACHECA_QUEST.md §1): la bacheca è personale (la persona, 18/12/2026, D1), quindi ognuno
/// ha la sua settimana (<see cref="Week"/>), i suoi annunci (<see cref="Board"/>, dal seme del giocatore e della settimana, <see cref="QuestBoard"/>),
/// le quest prese col loro conto (<see cref="Active"/>, nell'ordine in cui si sono prese) e quelle consegnate nella settimana (<see cref="Done"/>).
/// Non cambia: le regole (<see cref="QuestJournals"/>) ne fanno uno nuovo. Si salva in <c>characters[].quests</c>.
/// </summary>
public sealed record QuestJournal(long Week, IReadOnlyList<QuestId> Board, IReadOnlyList<ActiveQuest> Active, IReadOnlyList<QuestId> Done)
{
    /// <summary>La quest presa <paramref name="quest"/>, se c'è.</summary>
    public ActiveQuest? ActiveOf(QuestId quest) => Active.FirstOrDefault(each => each.Quest == quest);
}
