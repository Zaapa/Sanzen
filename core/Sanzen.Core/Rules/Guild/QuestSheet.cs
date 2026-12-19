using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Registries;

namespace Sanzen.Core.Rules.Guild;

/// <summary>A che punto è un annuncio per chi lo guarda (SNZ-368).</summary>
public enum QuestStanding
{
    /// <summary>Sulla bacheca, non preso.</summary>
    Free,

    /// <summary>Preso, col conto non ancora pieno.</summary>
    Taken,

    /// <summary>Preso e pronto da consegnare al bancone.</summary>
    Ready,

    /// <summary>Consegnato questa settimana.</summary>
    Done,
}

/// <summary>
/// Un annuncio come lo mostrano la bacheca, il bancone e il diario dell'HUD (SNZ-368): l'annuncio dei dati, a che punto è, il conto e quanto chiede
/// (per una raccolta, gli oggetti dello zaino fino a quanti ne chiede), le monete del premio al livello di difficoltà del dungeon e se si può prendere.
/// </summary>
public sealed record QuestNotice(QuestDef Quest, QuestStanding Standing, int Count, int Goal, int Coins, bool CanTake);

/// <summary>
/// Che cosa si mostra di un diario delle quest (SNZ-368, docs/BACHECA_QUEST.md §7 Q-5): gli annunci della bacheca (<see cref="Board"/>) e le quest
/// prese (<see cref="Active"/>, per il bancone e il diario dell'HUD), con le stesse regole di <see cref="QuestJournals"/>. Non decide niente: la
/// presa e la consegna le decide chi decide; qui si sa soltanto che cosa mostrare e quale tasto accendere.
/// </summary>
public static class QuestSheet
{
    /// <summary>
    /// Gli annunci della bacheca di <paramref name="journal"/>, nel suo ordine: liberi (e prendibili finché le quest prese non sono
    /// <c>guild.activePerPlayer</c>), presi, pronti o consegnati. Un annuncio che i dati non hanno più non si mostra.
    /// </summary>
    /// <param name="journal">Il diario, com'è arrivato da chi decide.</param>
    /// <param name="content">I dati, con gli annunci e i parametri <c>guild</c>.</param>
    /// <param name="difficulty">Il livello di difficoltà del dungeon, da 1: le monete crescono come al bancone.</param>
    /// <param name="held">Quanti oggetti di un tipo ha lo zaino, per le raccolte.</param>
    public static IReadOnlyList<QuestNotice> Board(QuestJournal journal, ContentDb content, int difficulty, Func<ItemId, int> held)
    {
        ArgumentNullException.ThrowIfNull(journal);
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(held);
        var room = journal.Active.Count < content.Parameters.Guild.ActivePerPlayer;
        var notices = new List<QuestNotice>(journal.Board.Count);
        foreach (var id in journal.Board)
        {
            if (!content.Quests.TryGet(id, out var quest))
            {
                continue;
            }

            var coins = QuestJournals.CoinsOf(quest.Reward, content.Parameters.Guild, difficulty);
            if (journal.ActiveOf(id) is { } active)
            {
                notices.Add(Taken(quest, active, coins, held));
            }
            else
            {
                var done = journal.Done.Contains(id);
                notices.Add(new QuestNotice(quest, done ? QuestStanding.Done : QuestStanding.Free, 0, QuestJournals.GoalOf(quest), coins, !done && room));
            }
        }

        return notices;
    }

    /// <summary>
    /// Le quest prese di <paramref name="journal"/>, nell'ordine in cui si sono prese, prese o pronte: il bancone e il diario dell'HUD. Una raccolta
    /// conta gli oggetti dello zaino (<paramref name="held"/>) fino a quanti ne chiede, ed è pronta quando ci sono tutti, come la giudica il bancone.
    /// </summary>
    public static IReadOnlyList<QuestNotice> Active(QuestJournal journal, ContentDb content, int difficulty, Func<ItemId, int> held)
    {
        ArgumentNullException.ThrowIfNull(journal);
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(held);
        var notices = new List<QuestNotice>(journal.Active.Count);
        foreach (var active in journal.Active)
        {
            if (content.Quests.TryGet(active.Quest, out var quest))
            {
                notices.Add(Taken(quest, active, QuestJournals.CoinsOf(quest.Reward, content.Parameters.Guild, difficulty), held));
            }
        }

        return notices;
    }

    private static QuestNotice Taken(QuestDef quest, ActiveQuest active, int coins, Func<ItemId, int> held)
    {
        var goal = QuestJournals.GoalOf(quest);
        var count = quest.Kind == QuestKind.Deliver && quest.Goal.ItemId is { } item ? Math.Min(held(item), goal) : active.Count;
        var ready = quest.Kind == QuestKind.Deliver ? count >= goal : QuestJournals.IsReady(quest, active);
        return new QuestNotice(quest, ready ? QuestStanding.Ready : QuestStanding.Taken, count, goal, coins, false);
    }
}
