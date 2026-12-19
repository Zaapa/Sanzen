using System;
using System.Linq;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Common;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Events;
using Sanzen.Core.Net.Protocol;
using Sanzen.Core.Rules.Characters;
using Sanzen.Core.Save;

namespace Sanzen.Net;

/// <summary>
/// L'albero della classe in partita (SNZ-345, D-90): lo sblocco di un nodo, su ogni PC. Chi gioca lo chiede (<see cref="RequestUnlock"/>);
/// decide chi decide, l'ospite o questo PC da soli (<see cref="Decide"/>), con le regole di <see cref="ClassTrees"/> sul
/// <see cref="CharacterProgress"/> che il personaggio ha nella simulazione, mai su ciò che dice il client: se passa salva, e il libro nuovo
/// arriva al client col prossimo <see cref="ProgressUpdate"/>; in ogni caso risponde (<see cref="ClassNodeAnswer"/>), col motivo se è un no.
/// La risposta arriva a <see cref="Answered"/>.
/// <para>I punti a fine run (SNZ-347): la run finisce sulla simulazione di chi decide (<see cref="ClassRunEnded"/>, coi punti già dati alla classe
/// della run); qui chi decide salva, e dice i punti a chi gioca quel personaggio: a questo PC subito, a un client con <see cref="ClassRunNotice"/>.
/// L'avviso arriva a <see cref="RunEnded"/>, una volta per run.</para>
/// <para>La configurazione della classe (SNZ-351): i posti delle abilità li cambia chi decide per il personaggio di questo PC
/// (<see cref="RequestSlot"/>, da soli o sull'ospite), e salva; un client per ora no, perché la richiesta all'ospite non c'è ancora (è della
/// rete): la risposta arriva a <see cref="SlotAnswered"/>.</para>
/// <para>La classe della run (SNZ-350, ND-08): all'altare chi gioca la sceglie (<see cref="RequestRunClass"/>); decide chi decide
/// (<see cref="DecideRunClass"/>) con <see cref="RunClassChoice.WhyNot"/> sulle classi sbloccate che il personaggio ha nella simulazione, e solo fuori dal
/// dungeon (<see cref="InDungeon"/>). Per il personaggio di un client il sì cambia subito la classe nella partita di chi decide
/// (<see cref="StoreRunClass"/>); la risposta arriva a <see cref="RunClassAnswered"/>, su ogni PC per il suo personaggio, e lì chi gioca prende la classe
/// e il suo equipaggiamento di base.</para>
/// Nessuna regola qui e nessun ramo sugli ID di classi o nodi (E-1). Nessuna RPC: le manda <see cref="MatchSync"/>.
/// </summary>
/// <param name="match">La partita: chi c'è.</param>
/// <param name="events">I fatti della simulazione: la fine delle run.</param>
/// <param name="content">I dati: le classi coi loro alberi.</param>
/// <param name="progression">La crescita dei personaggi presenti.</param>
/// <param name="ownCharacter">Il personaggio di questo PC, se ne ha uno.</param>
/// <param name="save">Salva la partita di chi decide, con la crescita di adesso.</param>
public sealed class MatchClasses(MatchSync match, GameEvents events, ContentDb content, CharacterProgression progression, Func<Guid?> ownCharacter, Func<Result<Campaign>> save)
{
    private const string Tag = "[Sanzen] albero della classe:";
    private const string RunTag = "[Sanzen] fine della run:";
    private const string RunClassTag = "[Sanzen] classe della run:";

    private const string CallTag = "[Sanzen] chiamata all'altare:";

    private readonly AltarCall _call = new();
    private Action? _enter;
    private int _announcedSeconds = -1;
    private bool _isOpen;

    /// <summary>Il codice del no a chi non ha un personaggio in partita.</summary>
    public const string NoCharacterCode = MatchItems.NoCharacterCode;

    /// <summary>La risposta di chi decide alla richiesta di questo PC.</summary>
    public event Action<ClassNodeAnswer>? Answered;

    /// <summary>La risposta a un cambio dei posti chiesto da questo PC (SNZ-351): <c>null</c> se è fatto, se no il codice del no.</summary>
    public event Action<string?>? SlotAnswered;

    /// <summary>La run del personaggio di questo PC è finita: i punti dati alla classe della run (SNZ-347).</summary>
    public event Action<ClassRunNotice>? RunEnded;

    /// <summary>La risposta di chi decide alla classe della run chiesta da questo PC (SNZ-350): col codice <c>null</c> il personaggio la prende.</summary>
    public event Action<RunClassAnswer>? RunClassAnswered;

    /// <summary>
    /// La chiamata all'altare è cambiata (SNZ-409), su ogni PC: chi si aspetta ancora e i secondi al tempo massimo; senza nessuno, è chiusa.
    /// </summary>
    public event Action<AltarCallUpdate>? AltarCallChanged;

    /// <summary>Chi decide: se la chiamata all'altare è aperta, cioè il portale è stato usato e il gruppo sceglie ancora la classe.</summary>
    public bool IsAltarCallOpen => _call.IsOpen;

    /// <summary>Chi decide: se il personaggio è nel dungeon, o in una run aperta (SNZ-350); lì la classe non cambia. Senza, mai.</summary>
    public Func<Guid, bool>? InDungeon { get; set; }

    /// <summary>
    /// Chi decide: mette la classe nel personaggio di un client, nella partita che tiene, e la salva (SNZ-350); <c>null</c> se è fatto, se no il codice
    /// del no. Il personaggio di questo PC la prende da sé, con la risposta.
    /// </summary>
    public Func<Guid, ClassId, string?>? StoreRunClass { get; set; }

    /// <summary>La scena è pronta: chi decide segue la fine delle run.</summary>
    public void Open()
    {
        if (match.IsClient || _isOpen)
        {
            return;
        }

        _isOpen = true;
        events.ClassRunEnded += OnClassRunEnded;
    }

    /// <summary>La scena si chiude.</summary>
    public void Close()
    {
        if (_isOpen)
        {
            _isOpen = false;
            events.ClassRunEnded -= OnClassRunEnded;
        }
    }

    /// <summary>Sul client: l'ospite dice che la run del personaggio di questo PC è finita; illeggibile, o di un altro personaggio, si scarta.</summary>
    public void Receive(ClassRunNotice? notice)
    {
        if (notice is null || notice.Points < 0 || notice.CharacterId != ownCharacter() || !content.Classes.TryGet(new ClassId(notice.Class ?? string.Empty), out _))
        {
            match.LogRefusal(MatchSync.HostPeer, $"{RunTag} avviso illeggibile o di un altro personaggio dall'ospite: scartato");
            return;
        }

        RunEnded?.Invoke(notice);
    }

    /// <summary>Il giocatore di questo PC chiede di sbloccare il nodo <paramref name="node"/> dell'albero di <paramref name="characterClass"/>.</summary>
    public void RequestUnlock(ClassId characterClass, ClassNodeId node) => match.RequestClassNode(new ClassNodeRequest(characterClass.Value, node.Value));

    /// <summary>
    /// Il giocatore di questo PC mette <paramref name="ability"/> (o niente) nel posto <paramref name="slot"/> della configurazione di
    /// <paramref name="characterClass"/> (SNZ-351). Da soli o sull'ospite si decide qui, con <see cref="CharacterProgression.AssignSlot"/>, e si
    /// salva; su un client è un no (<see cref="ClassLoadoutErrorCodes.NotInNetwork"/>) finché la rete non porta la richiesta all'ospite.
    /// </summary>
    public void RequestSlot(ClassId characterClass, int slot, AbilityId? ability)
    {
        if (match.IsClient)
        {
            SlotAnswered?.Invoke(ClassLoadoutErrorCodes.NotInNetwork);
            return;
        }

        if (ownCharacter() is not { } id || !progression.Characters.Contains(id))
        {
            SlotAnswered?.Invoke(NoCharacterCode);
            return;
        }

        if (!content.Classes.TryGet(characterClass, out var definition))
        {
            SlotAnswered?.Invoke(ClassTreeErrorCodes.UnknownNode);
            return;
        }

        var assigned = progression.AssignSlot(id, definition, slot, ability, content.Parameters.Combat.AbilitySlots);
        if (!assigned.IsSuccess)
        {
            GD.Print($"{Tag} posto {slot} di {characterClass.Value} non cambiato: {assigned.Errors[0]}");
            SlotAnswered?.Invoke(assigned.Errors[0].Code);
            return;
        }

        GD.Print($"{Tag} il personaggio {id:D} mette {ability?.Value ?? "niente"} nel posto {slot} di {characterClass.Value}");
        var saved = save();
        if (!saved.IsSuccess)
        {
            GD.PrintErr($"{Tag} posti cambiati ma partita NON salvata: {saved.Errors[0]}");
        }

        SlotAnswered?.Invoke(null);
    }

    /// <summary>All'altare il giocatore di questo PC sceglie <paramref name="characterClass"/> per la prossima run (SNZ-350); decide chi decide.</summary>
    public void RequestRunClass(ClassId characterClass) => match.RequestRunClass(new RunClassRequest(characterClass.Value));

    /// <summary>
    /// Chi decide: il peer <paramref name="peer"/> sceglie la classe della prossima run per il personaggio che ha nella partita (SNZ-350). Una richiesta
    /// illeggibile, di chi non ha un personaggio, di una classe che non ha sbloccato o nel dungeon ha il suo no; il sì per un client cambia la classe nella
    /// partita (<see cref="StoreRunClass"/>). In ogni caso risponde.
    /// </summary>
    public void DecideRunClass(int peer, RunClassRequest? request)
    {
        if (request is null)
        {
            match.LogRefusal(peer, $"{RunClassTag} richiesta illeggibile dal peer {peer}");
            AnswerRunClass(peer, new RunClassAnswer(string.Empty, RunClassErrorCodes.UnknownClass));
            return;
        }

        if (CharacterOf(peer) is not { } id || !progression.Characters.Contains(id))
        {
            match.LogRefusal(peer, $"{RunClassTag} il peer {peer} non ha un personaggio in partita");
            AnswerRunClass(peer, new RunClassAnswer(request.Class, NoCharacterCode));
            return;
        }

        var wanted = new ClassId(request.Class);
        var code = RunClassChoice.WhyNot(progression.ProgressOf(id).Book, content.Classes.All, wanted, InDungeon?.Invoke(id) ?? false);
        if (code is null && peer != match.OwnPeer)
        {
            code = StoreRunClass?.Invoke(id, wanted);
        }

        if (code is null)
        {
            GD.Print($"{RunClassTag} il personaggio {id:D} del peer {peer} sceglie la classe {request.Class}");
            if (_call.Confirm(id))
            {
                GD.Print($"{CallTag} il personaggio {id:D} ha scelto; ne mancano {_call.Waiting.Count}");
                AnnounceCall();
            }
        }
        else
        {
            match.LogRefusal(peer, $"{RunClassTag} il peer {peer} non sceglie la classe {request.Class}: {code}");
        }

        AnswerRunClass(peer, new RunClassAnswer(request.Class, code));
    }

    /// <summary>
    /// Chi decide: il peer <paramref name="caller"/>, che ha già scelto la sua classe, usa il portale della città (SNZ-409). Da soli, o se nel gruppo
    /// non c'è nessun altro, <paramref name="enter"/> porta subito nel dungeon; se no si apre la chiamata all'altare: ogni altro personaggio presente
    /// sceglie la sua classe, e <paramref name="enter"/> parte quando tutti hanno confermato o passato <c>dungeon.altarWaitSeconds</c>
    /// (<see cref="Step"/>). Con una chiamata già aperta non fa niente.
    /// </summary>
    public void CallToAltar(int caller, Action enter)
    {
        ArgumentNullException.ThrowIfNull(enter);
        if (!match.IsHost)
        {
            enter();
            return;
        }

        if (_call.IsOpen)
        {
            return;
        }

        var members = match.Present.Select(present => present.CharacterId).ToList();
        if (!_call.Open(members, CharacterOf(caller), Now, content.Parameters.Dungeon.AltarWaitSeconds))
        {
            enter();
            return;
        }

        _enter = enter;
        GD.Print($"{CallTag} il peer {caller} ha usato il portale; si aspetta la classe di {_call.Waiting.Count} personaggi, al più {content.Parameters.Dungeon.AltarWaitSeconds} s");
        AnnounceCall();
    }

    /// <summary>
    /// Chi decide, a ogni passo: chi è uscito dalla partita non si aspetta più, i secondi che mancano vanno a tutti, e quando tutti hanno scelto, o il
    /// tempo è finito, la chiamata si chiude e la discesa parte; chi non ha scelto entra con la classe che ha.
    /// </summary>
    public void Step()
    {
        if (!_call.IsOpen)
        {
            return;
        }

        // A ogni passo di fisica, mentre la chiamata è aperta: cicli senza LINQ né allocazioni (§9.2).
        var now = Now;
        var changed = false;
        var waiting = _call.Waiting;
        var present = match.Present;
        for (var i = waiting.Count - 1; i >= 0; i--)
        {
            var id = waiting[i];
            var here = false;
            for (var j = 0; j < present.Count && !here; j++)
            {
                here = present[j].CharacterId == id;
            }

            if (!here)
            {
                changed |= _call.Drop(id);
            }
        }

        if (_call.IsDue(now))
        {
            var late = _call.Waiting.Count;
            var enter = _enter;
            (_enter, _announcedSeconds) = (null, -1);
            _call.Close();
            GD.Print(late == 0
                ? $"{CallTag} tutti hanno scelto la classe: la discesa parte"
                : $"{CallTag} tempo finito, {late} personaggi entrano con la classe proposta: la discesa parte");
            Announce(AltarCallUpdate.Closed);
            enter?.Invoke();
            return;
        }

        if (changed || _call.SecondsLeft(now) != _announcedSeconds)
        {
            AnnounceCall();
        }
    }

    /// <summary>Sul client: la chiamata all'altare dall'ospite; illeggibile, si scarta.</summary>
    public void Receive(AltarCallUpdate? update)
    {
        if (update is null)
        {
            match.LogRefusal(MatchSync.HostPeer, $"{CallTag} stato illeggibile dall'ospite: scartato");
            return;
        }

        AltarCallChanged?.Invoke(update);
    }

    /// <summary>Sul client: la risposta dell'ospite alla classe della run; illeggibile, si scarta.</summary>
    public void Receive(RunClassAnswer? answer)
    {
        if (answer is null)
        {
            match.LogRefusal(MatchSync.HostPeer, $"{RunClassTag} risposta illeggibile dall'ospite: scartata");
            return;
        }

        RunClassAnswered?.Invoke(answer);
    }

    /// <summary>
    /// Chi decide: il peer <paramref name="peer"/> vuole sbloccare un nodo. Il personaggio è quello che il peer ha nella partita; una richiesta
    /// illeggibile (<c>null</c>), di una classe che i dati non hanno, o di chi non ha un personaggio, ha il suo no.
    /// </summary>
    public void Decide(int peer, ClassNodeRequest? request)
    {
        if (request is null)
        {
            Answer(peer, new ClassNodeAnswer(string.Empty, string.Empty, ClassTreeErrorCodes.UnknownNode, null));
            return;
        }

        var characterId = CharacterOf(peer);
        if (characterId is not { } id || !progression.Characters.Contains(id))
        {
            match.LogRefusal(peer, $"{Tag} il peer {peer} non ha un personaggio in partita");
            Answer(peer, new ClassNodeAnswer(request.Class, request.Node, NoCharacterCode, null));
            return;
        }

        if (!content.Classes.TryGet(new ClassId(request.Class), out var characterClass))
        {
            match.LogRefusal(peer, $"{Tag} il peer {peer} chiede la classe {request.Class}, che i dati non hanno");
            Answer(peer, new ClassNodeAnswer(request.Class, request.Node, ClassTreeErrorCodes.UnknownNode, request.Node));
            return;
        }

        var unlocked = progression.UnlockNode(id, characterClass, new ClassNodeId(request.Node));
        if (!unlocked.IsSuccess)
        {
            var refusal = unlocked.Errors[0];
            match.LogRefusal(peer, $"{Tag} il peer {peer} non sblocca {request.Class}/{request.Node}: {refusal}");
            Answer(peer, new ClassNodeAnswer(request.Class, request.Node, refusal.Code, refusal.Detail));
            return;
        }

        var standing = unlocked.Value.Of(characterClass.Id);
        GD.Print($"{Tag} il personaggio {id:D} del peer {peer} sblocca {request.Class}/{request.Node}: restano {standing.Points} punti");
        var saved = save();
        if (!saved.IsSuccess)
        {
            GD.PrintErr($"{Tag} sbloccato ma partita NON salvata: {saved.Errors[0]}");
        }

        Answer(peer, new ClassNodeAnswer(request.Class, request.Node, null, null));
    }

    /// <summary>Sul client: la risposta dell'ospite; illeggibile, si scarta.</summary>
    public void Receive(ClassNodeAnswer? answer)
    {
        if (answer is null)
        {
            match.LogRefusal(MatchSync.HostPeer, $"{Tag} risposta illeggibile dall'ospite: scartata");
            return;
        }

        Answered?.Invoke(answer);
    }

    // Chi decide: la run è finita e i punti sono già nella crescita. Si salva, poi lo si dice a chi gioca quel personaggio.
    private void OnClassRunEnded(ClassRunEnded ended)
    {
        GD.Print($"{RunTag} il personaggio {ended.CharacterId:D} ({ended.Ending}) dà {ended.Points} punti a {ended.Class.Value}");
        var saved = save();
        if (!saved.IsSuccess)
        {
            GD.PrintErr($"{RunTag} punti dati ma partita NON salvata: {saved.Errors[0]}");
        }

        var notice = new ClassRunNotice(ended.CharacterId, ended.Class.Value, ended.Points, ended.Ending != RunEnding.Exit);
        if (ended.CharacterId == ownCharacter())
        {
            RunEnded?.Invoke(notice);
        }
        else if (PeerOf(ended.CharacterId) is { } peer)
        {
            match.SendClassRunNotice(peer, notice);
        }
    }

    // Il peer che gioca il personaggio, fra quelli entrati; null se non c'è.
    private int? PeerOf(Guid characterId)
    {
        foreach (var seat in match.Session?.JoinedPlayers ?? [])
        {
            if (match.Session?.Characters?.CharacterOf(seat.MemberId)?.CharacterId == characterId)
            {
                return seat.PeerId;
            }
        }

        return null;
    }

    private Guid? CharacterOf(int peer)
    {
        if (peer == match.OwnPeer)
        {
            return ownCharacter();
        }

        foreach (var seat in match.Session?.JoinedPlayers ?? [])
        {
            if (seat.PeerId == peer)
            {
                return match.Session?.Characters?.CharacterOf(seat.MemberId)?.CharacterId;
            }
        }

        return null;
    }

    private static double Now => Time.GetTicksMsec() / 1000.0;

    private void AnnounceCall()
    {
        _announcedSeconds = _call.SecondsLeft(Now);
        Announce(new AltarCallUpdate([.. _call.Waiting], _announcedSeconds));
    }

    // A questo PC subito, e ai client per RPC.
    private void Announce(AltarCallUpdate update)
    {
        AltarCallChanged?.Invoke(update);
        match.SendAltarCall(update);
    }

    private void AnswerRunClass(int peer, RunClassAnswer answer)
    {
        if (peer == match.OwnPeer)
        {
            RunClassAnswered?.Invoke(answer);
        }
        else
        {
            match.SendRunClassAnswer(peer, answer);
        }
    }

    // Al client per RPC; a questo PC, se ha chiesto lui, subito.
    private void Answer(int peer, ClassNodeAnswer answer)
    {
        if (peer == match.OwnPeer)
        {
            Answered?.Invoke(answer);
        }
        else
        {
            match.SendClassNodeAnswer(peer, answer);
        }
    }
}
