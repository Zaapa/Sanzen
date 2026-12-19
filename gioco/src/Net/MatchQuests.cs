using System;
using System.Collections.Generic;
using Godot;
using Sanzen.Core.Common;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Net.Protocol;
using Sanzen.Core.Rules.Guild;
using Sanzen.Core.Save;
using Sanzen.Core.Sim;
using Sanzen.Gameplay;
using CoreError = Sanzen.Core.Common.Error;

namespace Sanzen.Net;

/// <summary>
/// La bacheca della gilda in partita (SNZ-367, docs/BACHECA_QUEST.md §7 Q-4): guardare la bacheca e il diario, prendere un annuncio e consegnare una
/// quest. Chi gioca lo chiede (<see cref="RequestLook"/>, <see cref="RequestTake"/>, <see cref="RequestTurnIn"/>); decide chi decide, l'ospite o
/// questo PC da soli (<see cref="Decide"/>), con le regole di <c>Rules/Guild</c> e <c>Sim/QuestDesk</c> sul diario che il personaggio ha nella
/// simulazione dell'ospite, mai su ciò che dice il client. A una presa e a una consegna risponde (<see cref="QuestAnswer"/>, col motivo se è un no);
/// gli oggetti della consegna li muove <see cref="MatchItems.DecideQuestTurnIn"/>.
/// <para>La bacheca è personale (D1, commento 2727 di SNZ-359): il diario di un personaggio (<see cref="QuestJournalUpdate"/>) va solo al client
/// di quel personaggio, quando lo chiede e a ogni cambio; il conto che sale per un compagno nello stesso piano (D3) arriva così a ognuno di chi ha
/// la stessa quest (<see cref="OnCounted"/>, dagli eventi della simulazione). Su questo PC il proprio diario è <see cref="Journal"/>.</para>
/// <para>La settimana è quella del dungeon (<paramref name="week"/>): al reset gli annunci cambiano e le quest prese scadono alla prima lettura del
/// diario. Il livello di difficoltà del dungeon (RF-116) non c'è ancora: il premio è quello del primo. Nessuna RPC: le manda <see cref="MatchSync"/>.</para>
/// </summary>
/// <param name="match">La partita: chi c'è.</param>
/// <param name="simulation">La simulazione: i dati, i diari e la crescita dei personaggi.</param>
/// <param name="ownCharacter">Il personaggio di questo PC, se ne ha uno.</param>
/// <param name="classOf">La classe con cui un personaggio gioca, per i punti di classe del premio (D2).</param>
/// <param name="week">La settimana del dungeon adesso.</param>
/// <param name="save">Salva la partita di chi decide, coi diari di adesso.</param>
public sealed class MatchQuests(MatchSync match, Simulation simulation, Func<Guid?> ownCharacter, Func<Guid, ClassId?> classOf, Func<long> week, Func<Result<Campaign>> save)
{
    private const string Tag = "[Sanzen] bacheca:";

    // Il livello di difficoltà del dungeon finché non c'è (RF-116, SNZ-176): il primo, col premio scritto nei dati.
    private const int FirstDifficulty = 1;

    /// <summary>Il codice del no a chi non ha un personaggio in partita.</summary>
    public const string NoCharacterCode = MatchItems.NoCharacterCode;

    // Su chi decide: l'ultimo diario mandato a ogni personaggio, per mandare solo i cambi.
    private readonly Dictionary<Guid, QuestJournal> _told = [];

    /// <summary>Il livello di difficoltà del dungeon con cui il bancone paga adesso (SNZ-368: la bacheca mostra lo stesso premio).</summary>
    public int Difficulty => FirstDifficulty;

    /// <summary>Il diario del personaggio di questo PC come l'ha detto chi decide; <c>null</c> finché non lo dice.</summary>
    public QuestJournalUpdate? Journal { get; private set; }

    /// <summary>Il diario di questo PC è arrivato o è cambiato.</summary>
    public event Action<QuestJournalUpdate>? JournalChanged;

    /// <summary>La risposta di chi decide a una presa o a una consegna di questo PC.</summary>
    public event Action<QuestAnswer>? Answered;

    /// <summary>Il giocatore di questo PC guarda la bacheca e il suo diario.</summary>
    public void RequestLook() => match.RequestQuest(new QuestRequest(QuestActs.Look, string.Empty));

    /// <summary>Il giocatore di questo PC prende l'annuncio <paramref name="quest"/> della sua bacheca.</summary>
    public void RequestTake(QuestId quest) => match.RequestQuest(new QuestRequest(QuestActs.Take, quest.Value));

    /// <summary>Il giocatore di questo PC consegna al bancone la quest <paramref name="quest"/>.</summary>
    public void RequestTurnIn(QuestId quest) => match.RequestQuest(new QuestRequest(QuestActs.TurnIn, quest.Value));

    /// <summary>
    /// Chi decide: il peer <paramref name="peer"/> guarda, prende o consegna. Il personaggio è quello che il peer ha nella partita; una richiesta
    /// illeggibile (<c>null</c>) si scarta, una di chi non ha un personaggio ha il suo no.
    /// </summary>
    public void Decide(int peer, QuestRequest? request)
    {
        if (request is null)
        {
            match.LogRefusal(peer, $"{Tag} richiesta illeggibile dal peer {peer}: scartata");
            return;
        }

        if (CharacterOf(peer) is not { } characterId)
        {
            match.LogRefusal(peer, $"{Tag} il peer {peer} non ha un personaggio in partita");
            if (request.Act != QuestActs.Look)
            {
                Answer(peer, new QuestAnswer(request.Act, request.Quest, NoCharacterCode, 0));
            }

            return;
        }

        var now = week();
        var content = simulation.Content;
        var quests = simulation.State.Quests;
        var quest = new QuestId(request.Quest);
        switch (request.Act)
        {
            case QuestActs.Look:
                quests.Open(characterId, now, content);
                _told.Remove(characterId);
                break;
            case QuestActs.Take:
                var taken = quests.Take(characterId, quest, now, content);
                if (Refused(peer, request, taken.IsSuccess ? null : taken.Errors[0]))
                {
                    break;
                }

                GD.Print($"{Tag} il personaggio {characterId:D} del peer {peer} prende {request.Quest} (settimana {now})");
                Saved();
                Answer(peer, new QuestAnswer(request.Act, request.Quest, null, 0));
                break;
            default:
                var runClass = classOf(characterId);
                var items = match.Items;
                if (runClass is null || items is null)
                {
                    Refused(peer, request, new CoreError(NoCharacterCode, request.Quest));
                    break;
                }

                // Le monete e gli oggetti li muove chi tiene lo zaino, nello stesso passo; si salva lì, col diario cambiato.
                var paid = items.DecideQuestTurnIn(peer, held => QuestDesk.TurnIn(simulation.State, content, characterId, runClass.Value, quest, now, FirstDifficulty, held),
                    new ItemId(content.Parameters.Guild.CoinItem));
                if (!Refused(peer, request, paid.IsSuccess ? null : paid.Errors[0]))
                {
                    Answer(peer, new QuestAnswer(request.Act, request.Quest, null, paid.Value.Coins));
                }

                break;
        }

        Tell(characterId);
    }

    /// <summary>
    /// Chi decide: il conto delle quest può essere salito per i personaggi <paramref name="present"/> (un'uccisione, un piano, il boss, contati dalle
    /// regole). Ognuno di loro che ha il diario cambiato lo riceve: il conto del gruppo arriva a chi ha la stessa quest, e a nessun altro.
    /// </summary>
    public void OnCounted(IReadOnlyList<Guid> present)
    {
        ArgumentNullException.ThrowIfNull(present);
        if (match.IsClient)
        {
            return;
        }

        foreach (var characterId in present)
        {
            Tell(characterId);
        }
    }

    /// <summary>Sul client: il proprio diario detto dall'ospite; illeggibile, o di un altro personaggio, si scarta.</summary>
    public void Receive(QuestJournalUpdate? update)
    {
        if (update is null || update.CharacterId != ownCharacter())
        {
            match.LogRefusal(MatchSync.HostPeer, $"{Tag} diario illeggibile o non di questo personaggio dall'ospite: scartato");
            return;
        }

        Show(update);
    }

    /// <summary>Sul client: la risposta dell'ospite; illeggibile, si scarta.</summary>
    public void Receive(QuestAnswer? answer)
    {
        if (answer is null)
        {
            match.LogRefusal(MatchSync.HostPeer, $"{Tag} risposta illeggibile dall'ospite: scartata");
            return;
        }

        Answered?.Invoke(answer);
    }

    // Un no delle regole: nel registro e a chi l'ha chiesto. Falso se non è un no.
    private bool Refused(int peer, QuestRequest request, CoreError? refusal)
    {
        if (refusal is null)
        {
            return false;
        }

        match.LogRefusal(peer, $"{Tag} il peer {peer} non può «{request.Act}» {request.Quest}: {refusal}");
        Answer(peer, new QuestAnswer(request.Act, request.Quest, refusal.Code, 0));
        return true;
    }

    private void Saved()
    {
        if (save() is { IsSuccess: false } failed)
        {
            GD.PrintErr($"{Tag} diario cambiato ma partita NON salvata: {failed.Errors[0]}");
        }
    }

    // Il diario del personaggio, se è cambiato da quello già detto, solo a chi gioca quel personaggio: a questo PC subito, a un client per RPC.
    private void Tell(Guid characterId)
    {
        if (simulation.State.Quests.JournalOf(characterId) is not { } journal
            || (_told.TryGetValue(characterId, out var told) && ReferenceEquals(told, journal)))
        {
            return;
        }

        var update = QuestDiaries.ToNet(characterId, journal);
        if (characterId == ownCharacter())
        {
            _told[characterId] = journal;
            Show(update);
        }
        else if (PeerOf(characterId) is { } peer)
        {
            _told[characterId] = journal;
            match.SendQuestJournal(peer, update);
        }
    }

    private void Show(QuestJournalUpdate update)
    {
        Journal = update;
        JournalChanged?.Invoke(update);
    }

    private Guid? CharacterOf(int peer)
    {
        if (peer == match.OwnPeer)
        {
            return ownCharacter();
        }

        foreach (var seat in match.Session?.JoinedPlayers ?? [])
        {
            if (seat.PeerId == peer && match.Session!.IsInWorld(peer))
            {
                return match.Session.Characters?.CharacterOf(seat.MemberId)?.CharacterId;
            }
        }

        return null;
    }

    private int? PeerOf(Guid characterId)
    {
        foreach (var seat in match.Session?.JoinedPlayers ?? [])
        {
            if (match.Session!.IsInWorld(seat.PeerId) && match.Session.Characters?.CharacterOf(seat.MemberId)?.CharacterId == characterId)
            {
                return seat.PeerId;
            }
        }

        return null;
    }

    // Al client per RPC; a questo PC, se ha chiesto lui, subito.
    private void Answer(int peer, QuestAnswer answer)
    {
        if (peer == match.OwnPeer)
        {
            Answered?.Invoke(answer);
        }
        else
        {
            match.SendQuestAnswer(peer, answer);
        }
    }
}
