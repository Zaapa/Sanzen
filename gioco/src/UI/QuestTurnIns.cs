using System;
using System.Collections.Generic;
using System.Linq;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Net.Protocol;
using Sanzen.Core.Rules.Guild;
using Sanzen.Gameplay;
using Sanzen.Net;

namespace Sanzen.UI;

/// <summary>
/// <see cref="IQuestTurnIns"/> sulla bacheca in partita (SNZ-368): gli incarichi pronti dal diario che dice chi decide (<see cref="QuestSheet"/>,
/// con lo zaino per le raccolte), la consegna e la sua risposta da <see cref="MatchQuests"/>. Nessuna regola qui.
/// </summary>
public sealed class QuestTurnIns : IQuestTurnIns
{
    private readonly ContentDb _content;
    private readonly MatchQuests _quests;
    private readonly Func<ItemId, int> _held;

    public QuestTurnIns(ContentDb content, MatchQuests quests, Func<ItemId, int> held)
    {
        _content = content ?? throw new ArgumentNullException(nameof(content));
        _quests = quests ?? throw new ArgumentNullException(nameof(quests));
        _held = held ?? throw new ArgumentNullException(nameof(held));
        quests.Answered += OnAnswered;
        quests.JournalChanged += _ => Changed?.Invoke();
    }

    public event Action<QuestId, string?, int>? TurnedIn;

    public event Action? Changed;

    public IReadOnlyList<QuestNotice> Ready() => _quests.Journal is { } update
        ? [.. QuestSheet.Active(QuestDiaries.FromNet(update), _content, _quests.Difficulty, _held).Where(notice => notice.Standing == QuestStanding.Ready)]
        : [];

    public void TurnIn(QuestId quest) => _quests.RequestTurnIn(quest);

    /// <summary>Lo zaino è cambiato: le raccolte pronte possono essere altre.</summary>
    public void OnInventoryChanged() => Changed?.Invoke();

    private void OnAnswered(QuestAnswer answer)
    {
        if (answer.Act == QuestActs.TurnIn)
        {
            TurnedIn?.Invoke(new QuestId(answer.Quest), answer.Code, answer.Coins);
        }
    }
}
