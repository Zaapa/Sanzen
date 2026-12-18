using System;
using System.Linq;
using Godot;
using Sanzen.Core.Common;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Net.Protocol;
using Sanzen.Core.Rules.Characters;
using Sanzen.Core.Save;

namespace Sanzen.Net;

/// <summary>
/// L'albero della classe in partita (SNZ-345, D-90): lo sblocco di un nodo, su ogni PC. Chi gioca lo chiede (<see cref="RequestUnlock"/>);
/// decide chi decide, l'ospite o questo PC da soli (<see cref="Decide"/>), con le regole di <see cref="ClassTrees"/> sul
/// <see cref="CharacterProgress"/> che il personaggio ha nella simulazione, mai su ciò che dice il client: se passa salva, e il libro nuovo
/// arriva al client col prossimo <see cref="ProgressUpdate"/>; in ogni caso risponde (<see cref="ClassNodeAnswer"/>), col motivo se è un no.
/// La risposta arriva a <see cref="Answered"/>. Nessuna regola qui e nessun ramo sugli ID di classi o nodi (E-1). Nessuna RPC: le manda
/// <see cref="MatchSync"/>.
/// </summary>
/// <param name="match">La partita: chi c'è.</param>
/// <param name="content">I dati: le classi coi loro alberi.</param>
/// <param name="progression">La crescita dei personaggi presenti.</param>
/// <param name="ownCharacter">Il personaggio di questo PC, se ne ha uno.</param>
/// <param name="save">Salva la partita di chi decide, con la crescita di adesso.</param>
public sealed class MatchClasses(MatchSync match, ContentDb content, CharacterProgression progression, Func<Guid?> ownCharacter, Func<Result<Campaign>> save)
{
    private const string Tag = "[Sanzen] albero della classe:";

    /// <summary>Il codice del no a chi non ha un personaggio in partita.</summary>
    public const string NoCharacterCode = MatchItems.NoCharacterCode;

    /// <summary>La risposta di chi decide alla richiesta di questo PC.</summary>
    public event Action<ClassNodeAnswer>? Answered;

    /// <summary>Il giocatore di questo PC chiede di sbloccare il nodo <paramref name="node"/> dell'albero di <paramref name="characterClass"/>.</summary>
    public void RequestUnlock(ClassId characterClass, ClassNodeId node) => match.RequestClassNode(new ClassNodeRequest(characterClass.Value, node.Value));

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
