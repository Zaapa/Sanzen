using System;
using System.Linq;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Net.Protocol;
using Sanzen.Core.Rules.Guild;
using Sanzen.Core.Save;

namespace Sanzen.Gameplay;

/// <summary>
/// Il passaggio di forma del diario delle quest di un personaggio (SNZ-367) fra le regole (<see cref="QuestJournal"/>), il salvataggio
/// (<see cref="CampaignQuests"/>, <c>characters[].quests</c>, dalla versione 20) e la rete (<see cref="QuestJournalUpdate"/>): sta qui perché in
/// Sanzen.Core né <c>Save</c> né <c>Net</c> usano <c>Rules</c> (ARCHITETTURA §11.4). Nessuna regola.
/// </summary>
public static class QuestDiaries
{
    /// <summary>Il diario salvato come lo usano le regole; <c>null</c> se il personaggio non ha mai guardato la bacheca (nessuna settimana).</summary>
    public static QuestJournal? Of(CampaignQuests? quests) =>
        quests?.Week is { } week
            ? new QuestJournal(week, [.. quests.Board], [.. quests.Active.Select(active => new ActiveQuest(active.Quest, active.Count))], [.. quests.Done])
            : null;

    /// <summary>Il diario come si salva.</summary>
    public static CampaignQuests ToSave(QuestJournal journal)
    {
        ArgumentNullException.ThrowIfNull(journal);
        return new CampaignQuests(journal.Week, [.. journal.Board], [.. journal.Active.Select(active => new CampaignActiveQuest(active.Quest, active.Count))], [.. journal.Done]);
    }

    /// <summary>Il diario arrivato da chi decide come lo usano le regole, per mostrarlo (SNZ-368: la bacheca, il bancone e il diario dell'HUD).</summary>
    public static QuestJournal FromNet(QuestJournalUpdate update)
    {
        ArgumentNullException.ThrowIfNull(update);
        return new QuestJournal(update.Week, [.. update.Board.Select(quest => new QuestId(quest))],
            [.. update.Active.Select(active => new ActiveQuest(new QuestId(active.Quest), active.Count))], [.. update.Done.Select(quest => new QuestId(quest))]);
    }

    /// <summary>Il diario di <paramref name="characterId"/> come viaggia, solo verso il suo client.</summary>
    public static QuestJournalUpdate ToNet(Guid characterId, QuestJournal journal)
    {
        ArgumentNullException.ThrowIfNull(journal);
        return new QuestJournalUpdate(characterId, journal.Week, [.. journal.Board.Select(quest => quest.Value)],
            [.. journal.Active.Select(active => new NetActiveQuest(active.Quest.Value, active.Count))], [.. journal.Done.Select(quest => quest.Value)]);
    }
}
