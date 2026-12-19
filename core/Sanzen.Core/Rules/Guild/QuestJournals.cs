using Sanzen.Core.Common;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Parameters;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Events;

namespace Sanzen.Core.Rules.Guild;

/// <summary>
/// Le regole della bacheca della gilda (SNZ-366, docs/BACHECA_QUEST.md §1, Q-3), coi diari di tutti i giocatori della partita
/// (<see cref="QuestJournal"/>). La bacheca è personale (la persona, 18/12/2026, D1): ognuno ha i suoi annunci per la settimana
/// (<see cref="QuestBoard"/>), ne prende al più <c>guild.activePerPlayer</c> (<see cref="Take"/>) e ognuno si finisce una volta a settimana.
/// <para>Il conto è del gruppo per ciò che succede nel dungeon (D3): un'uccisione, un piano raggiunto dalla scala o il boss vinto contano per
/// ognuno di chi era in quel piano che ha la quest (<see cref="OnEnemyKilledOnFloor"/>, <see cref="OnFloorReached"/>,
/// <see cref="OnBossDefeated"/>, dagli eventi di <c>Sim/DungeonDeeds</c>); le raccolte restano personali e si chiudono al bancone, con gli oggetti
/// dello zaino (<see cref="TurnIn"/>). Al reset settimanale (una settimana diversa da quella del diario, <see cref="Open"/> e
/// <see cref="ResetTo"/>) gli annunci cambiano e le quest prese e non consegnate scadono, senza penalità. Il conto non sta sul corpo: la morte non
/// lo tocca.</para>
/// <para>Decide chi decide (ARCHITETTURA §6.1): le chiamate le fa l'ospite, coi parametri <c>guild</c> e gli annunci di <c>quest.json</c>.</para>
/// </summary>
public sealed class QuestJournals
{
    private readonly Dictionary<Guid, QuestJournal> _journals = [];

    /// <summary>I giocatori che hanno un diario, in ordine di ID.</summary>
    public IReadOnlyList<Guid> Characters => [.. _journals.Keys.Order()];

    /// <summary>Il diario di <paramref name="characterId"/> com'è, anche di una settimana passata; <c>null</c> se non ne ha.</summary>
    public QuestJournal? JournalOf(Guid characterId) => _journals.GetValueOrDefault(characterId);

    /// <summary>Il diario di <paramref name="characterId"/> letto dal salvataggio, com'è.</summary>
    public void Load(Guid characterId, QuestJournal journal)
    {
        ArgumentNullException.ThrowIfNull(journal);
        _journals[characterId] = journal;
    }

    /// <summary>
    /// Il diario di <paramref name="characterId"/> nella settimana <paramref name="week"/>: se non ne ha, o è di un'altra settimana, uno nuovo con
    /// gli annunci della settimana e niente di preso né di consegnato (le quest della settimana prima scadono).
    /// </summary>
    public QuestJournal Open(Guid characterId, long week, ContentDb content)
    {
        ArgumentNullException.ThrowIfNull(content);
        if (_journals.TryGetValue(characterId, out var journal) && journal.Week == week)
        {
            return journal;
        }

        var fresh = new QuestJournal(week, QuestBoard.Draw(content.Quests.All, content.Parameters.Guild, characterId, week), [], []);
        _journals[characterId] = fresh;
        return fresh;
    }

    /// <summary>Il reset settimanale: ogni diario di un'altra settimana passa a <paramref name="week"/>, come con <see cref="Open"/>.</summary>
    public void ResetTo(long week, ContentDb content)
    {
        foreach (var characterId in Characters)
        {
            Open(characterId, week, content);
        }
    }

    /// <summary>
    /// <paramref name="characterId"/> prende l'annuncio <paramref name="quest"/> della sua bacheca nella settimana <paramref name="week"/>, col conto a
    /// zero. No se non è sulla sua bacheca, se è già presa, se l'ha già consegnata questa settimana o se ha già <c>guild.activePerPlayer</c> quest.
    /// </summary>
    public Result<QuestJournal> Take(Guid characterId, QuestId quest, long week, ContentDb content)
    {
        var journal = Open(characterId, week, content);
        var refusal = !journal.Board.Contains(quest) ? GuildErrorCodes.NotOnBoard
            : journal.ActiveOf(quest) is not null ? GuildErrorCodes.AlreadyActive
            : journal.Done.Contains(quest) ? GuildErrorCodes.AlreadyDone
            : journal.Active.Count >= content.Parameters.Guild.ActivePerPlayer ? GuildErrorCodes.TooManyActive
            : null;
        if (refusal is not null)
        {
            return Refuse<QuestJournal>(refusal, quest);
        }

        var taken = journal with { Active = [.. journal.Active, new ActiveQuest(quest, 0)] };
        _journals[characterId] = taken;
        return Result<QuestJournal>.Success(taken);
    }

    /// <summary>Un nemico ucciso in un piano: +1 alle cacce di quella specie (e di quel piano, se la caccia li dice) di ognuno di chi era nel piano.</summary>
    public void OnEnemyKilledOnFloor(EnemyKilledOnFloor kill, ContentDb content)
    {
        ArgumentNullException.ThrowIfNull(kill);
        if (kill.Species is not { } species)
        {
            return;
        }

        Advance(kill.Present, content, (quest, count) =>
            quest.Kind == QuestKind.Hunt && quest.Goal.SpeciesId == species && (quest.Floors is not { Count: 2 } floors || (kill.Floor >= floors[0] && kill.Floor <= floors[1]))
                ? count + 1
                : count);
    }

    /// <summary>Un piano raggiunto dalla scala: le profondità fino a quel piano sono finite per ognuno di chi è sceso.</summary>
    public void OnFloorReached(FloorReached reached, ContentDb content)
    {
        ArgumentNullException.ThrowIfNull(reached);
        Advance(reached.Present, content, (quest, count) => quest.Kind == QuestKind.ReachFloor && reached.Floor >= quest.Goal.Floor ? 1 : count);
    }

    /// <summary>Un boss vinto: le quest del capo di quella specie sono finite per ognuno di chi era nel piano.</summary>
    public void OnBossDefeated(BossDefeated defeated, ContentDb content)
    {
        ArgumentNullException.ThrowIfNull(defeated);
        Advance(defeated.Present, content, (quest, count) => quest.Kind == QuestKind.DefeatBoss && defeated.Species is { } species && quest.Goal.SpeciesId == species ? 1 : count);
    }

    /// <summary>
    /// Se la quest presa è pronta da consegnare: il conto pieno per caccia, profondità e capo; una raccolta si giudica al bancone, con lo zaino.
    /// </summary>
    public static bool IsReady(QuestDef quest, ActiveQuest active)
    {
        ArgumentNullException.ThrowIfNull(quest);
        ArgumentNullException.ThrowIfNull(active);
        return quest.Kind != QuestKind.Deliver && active.Count >= GoalOf(quest);
    }

    /// <summary>
    /// <paramref name="characterId"/> consegna al bancone la quest <paramref name="quest"/> nella settimana <paramref name="week"/>: il premio, con le
    /// monete cresciute di <c>guild.coinsPerDifficultyLevel</c> per ogni livello di <paramref name="difficulty"/> oltre il primo, e per una raccolta
    /// gli oggetti da togliere dallo zaino (<paramref name="held"/> dice quanti ne ha). La quest passa fra le consegnate della settimana. No se non è
    /// presa (o è scaduta al reset), se il conto non è pieno o se lo zaino non ha gli oggetti.
    /// </summary>
    public Result<QuestPayout> TurnIn(Guid characterId, QuestId quest, long week, int difficulty, Func<ItemId, int> held, ContentDb content)
    {
        ArgumentNullException.ThrowIfNull(held);
        ArgumentOutOfRangeException.ThrowIfLessThan(difficulty, 1);
        var journal = Open(characterId, week, content);
        if (journal.ActiveOf(quest) is not { } active || !content.Quests.TryGet(quest, out var definition))
        {
            return Refuse<QuestPayout>(GuildErrorCodes.NotActive, quest);
        }

        QuestItemDef? taken = null;
        if (definition.Kind == QuestKind.Deliver)
        {
            taken = new QuestItemDef(definition.Goal.ItemId!.Value, definition.Goal.Count);
            if (held(taken.ItemId) < taken.Count)
            {
                return Refuse<QuestPayout>(GuildErrorCodes.MissingItems, quest);
            }
        }
        else if (!IsReady(definition, active))
        {
            return Refuse<QuestPayout>(GuildErrorCodes.NotReady, quest);
        }

        _journals[characterId] = journal with { Active = [.. journal.Active.Where(each => each.Quest != quest)], Done = [.. journal.Done, quest] };
        var reward = definition.Reward;
        return Result<QuestPayout>.Success(new QuestPayout(definition, CoinsOf(reward, content.Parameters.Guild, difficulty), reward.ClassPoints, reward.Items, taken));
    }

    /// <summary>
    /// Le monete del premio <paramref name="reward"/> al livello di difficoltà <paramref name="difficulty"/> del dungeon: cresciute di
    /// <c>guild.coinsPerDifficultyLevel</c> per ogni livello oltre il primo. Pubblico dalla SNZ-368, perché la bacheca mostri quanto paga il bancone.
    /// </summary>
    public static int CoinsOf(QuestRewardDef reward, GuildParameters guild, int difficulty)
    {
        ArgumentNullException.ThrowIfNull(reward);
        ArgumentNullException.ThrowIfNull(guild);
        ArgumentOutOfRangeException.ThrowIfLessThan(difficulty, 1);
        return (int)Math.Round(reward.Coins * (1 + (guild.CoinsPerDifficultyLevel * (difficulty - 1))), MidpointRounding.AwayFromZero);
    }

    /// <summary>
    /// Quanto chiede il conto: le uccisioni della caccia, gli oggetti della raccolta, 1 per il piano raggiunto e per il boss. Pubblico dalla SNZ-367,
    /// per chi mostra il diario («Larve 3/8»).
    /// </summary>
    public static int GoalOf(QuestDef quest)
    {
        ArgumentNullException.ThrowIfNull(quest);
        return quest.Kind is QuestKind.Hunt or QuestKind.Deliver ? quest.Goal.Count : 1;
    }

    // Il conto nuovo di ogni quest presa da chi è in present, fino a quanto chiede.
    private void Advance(IReadOnlyList<Guid> present, ContentDb content, Func<QuestDef, int, int> next)
    {
        ArgumentNullException.ThrowIfNull(content);
        foreach (var characterId in present)
        {
            if (!_journals.TryGetValue(characterId, out var journal) || journal.Active.Count == 0)
            {
                continue;
            }

            var changed = false;
            var active = new List<ActiveQuest>(journal.Active.Count);
            foreach (var quest in journal.Active)
            {
                var count = content.Quests.TryGet(quest.Quest, out var definition) ? Math.Min(next(definition, quest.Count), GoalOf(definition)) : quest.Count;
                changed |= count != quest.Count;
                active.Add(count == quest.Count ? quest : quest with { Count = count });
            }

            if (changed)
            {
                _journals[characterId] = journal with { Active = active };
            }
        }
    }

    private static Result<T> Refuse<T>(string code, QuestId quest) => Result<T>.Failure([new Error(code, quest.Value)]);
}
