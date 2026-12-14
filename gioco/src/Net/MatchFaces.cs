using System;
using System.Collections.Generic;
using Sanzen.Core.Common;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Net.Protocol;
using Sanzen.Core.Rules.Characters;
using Sanzen.Gameplay;

namespace Sanzen.Net;

/// <summary>
/// Le espressioni uguali per tutti (SNZ-147, ARCHITETTURA §6.1): chi decide (l'ospite, o questo PC da solo) le dice a tutti i PC, per
/// un giocatore, un NPC o un nemico. Un client chiede solo per il suo personaggio, e passa da <see cref="FaceRequests"/>. Dolore e
/// morte non passano di qui: ogni PC li ricava dalla vita che riceve già. Nessuna RPC: le manda <see cref="MatchSync"/>.
/// </summary>
/// <param name="match">La partita: chi c'è, le pedine e le entità.</param>
/// <param name="content">Le espressioni e i limiti.</param>
public sealed class MatchFaces(MatchSync match, ContentDb content)
{
    private const string Tag = "[Sanzen] facce:";

    // Una faccia può arrivare prima di chi la fa: la si tiene per un po'.
    private const double WaitSeconds = 10;

    private readonly FaceRequests _requests = new(content);
    private readonly List<(FaceShown Shown, double Left)> _waiting = [];

    /// <summary>Il personaggio di questo PC fa una faccia, e tutti la vedono; su un client decide l'ospite.</summary>
    /// <param name="expression">L'espressione; <c>null</c> per parlare soltanto.</param>
    /// <param name="seconds">Per quanto; 0 finché non ne arriva un'altra.</param>
    /// <param name="look">Dove guarda.</param>
    /// <param name="talkSeconds">Per quanto parla.</param>
    public void Request(ExpressionId? expression, double seconds = 0, FaceLook look = FaceLook.Ahead, double talkSeconds = 0)
    {
        var request = new FaceRequest(expression?.Value, seconds, look, talkSeconds);
        if (match.IsClient)
        {
            match.RequestFace(request);
        }
        else
        {
            ShowPlayer(MatchSync.HostPeer, request);
        }
    }

    /// <summary>Da chi decide: la faccia di un giocatore, per tutti. Falso se non si può mostrare.</summary>
    public bool ShowPlayer(int peer, FaceRequest face) => Show(new FaceShown(peer, 0, face));

    /// <summary>Da chi decide: la faccia di un NPC o di un nemico, per tutti. Falso se non si può mostrare.</summary>
    public bool ShowEntity(int entity, FaceRequest face) => Show(new FaceShown(0, entity, face));

    /// <summary>Sull'ospite: il client <paramref name="peer"/> chiede una faccia per il suo personaggio.</summary>
    public void Decide(int peer, FaceRequest? request)
    {
        var why = request is null ? "illeggibile" : _requests.WhyNot(peer, request.Expression, request.Seconds, request.Look, request.TalkSeconds, ReplicatedBody.Now);
        if (why is not null)
        {
            match.LogRefusal(peer, $"{Tag} richiesta del peer {peer} rifiutata ({why})");
            return;
        }

        ShowPlayer(peer, request!);
    }

    /// <summary>Sul client: la faccia detta dall'ospite.</summary>
    public void Receive(FaceShown? shown)
    {
        if (shown is { Face: not null } && IsAllowed(shown.Face))
        {
            Apply(shown);
        }
    }

    /// <summary>Sull'ospite: il client <paramref name="peer"/> ha la scena pronta, e vede le facce che ci sono adesso.</summary>
    public void Welcome(int peer)
    {
        foreach (var other in match.Avatars.Keys)
        {
            Tell(peer, match.FaceOf(other), other, 0);
        }

        foreach (var (id, entity) in match.Entities)
        {
            Tell(peer, CharacterFace.Of(entity), 0, id);
        }
    }

    /// <summary>Il peer è uscito.</summary>
    public void Forget(int peer)
    {
        _requests.Forget(peer);
        _waiting.RemoveAll(waiting => waiting.Shown.Peer == peer);
    }

    /// <summary>Su ogni PC: il peer ha raccolto un'entità (SNZ-152), come dice già <see cref="MatchSync.ItemPickedUp"/>.</summary>
    public void ShowPickUp(int entity, string kind, int peer)
    {
        if (kind == GroundItem.Kind)
        {
            match.FaceOf(peer)?.Actions?.PickUp();
        }
    }

    /// <summary>Un passo di fisica.</summary>
    public void Step(double delta)
    {
        for (var index = 0; index < _waiting.Count; index++)
        {
            var (shown, left) = _waiting[index];
            if (TryApply(shown) || left <= delta)
            {
                _waiting.RemoveAt(index--);
            }
            else
            {
                _waiting[index] = (shown, left - delta);
            }
        }
    }

    private bool IsAllowed(FaceRequest face) => _requests.Problem(face.Expression, face.Seconds, face.Look, face.TalkSeconds) is null;

    private bool Show(FaceShown shown)
    {
        if (match.IsClient || !IsAllowed(shown.Face))
        {
            return false;
        }

        Apply(shown);
        if (match.IsHost)
        {
            foreach (var peer in match.Session!.PeersInWorld)
            {
                match.SendFace(peer, shown);
            }
        }

        return true;
    }

    private void Tell(int peer, CharacterFace? face, int ofPeer, int ofEntity)
    {
        if (face?.Motion is not { } motion)
        {
            return;
        }

        var most = content.Parameters.Face.MaxSeconds;
        var running = motion.Running(out var talk);
        foreach (var (expression, seconds, look) in running)
        {
            match.SendFace(peer, new FaceShown(ofPeer, ofEntity, new FaceRequest(expression.Value, Math.Min(seconds, most), look, 0)));
        }

        if (talk > 0)
        {
            match.SendFace(peer, new FaceShown(ofPeer, ofEntity, new FaceRequest(null, 0, FaceLook.Ahead, Math.Min(talk, most))));
        }
    }

    // Nell'ordine in cui arrivano: se una aspetta chi la deve fare, aspettano anche le sue seguenti.
    private void Apply(FaceShown shown)
    {
        if (_waiting.Exists(waiting => waiting.Shown.Peer == shown.Peer && waiting.Shown.Entity == shown.Entity) || !TryApply(shown))
        {
            _waiting.Add((shown, WaitSeconds));
        }
    }

    // Falso se chi la deve fare non c'è ancora. Un giocatore la faccia l'avrà appena vestito; un'entità senza non l'avrà mai.
    private bool TryApply(FaceShown shown)
    {
        CharacterFace? face;
        if (shown.Entity == 0)
        {
            face = match.FaceOf(shown.Peer);
            if (face?.Motion is null)
            {
                return false;
            }
        }
        else if (match.Entities.TryGetValue(shown.Entity, out var entity))
        {
            face = CharacterFace.Of(entity);
        }
        else
        {
            return false;
        }

        if (shown.Face.Expression is { } expression)
        {
            face?.ShowExpression(expression, shown.Face.Seconds, shown.Face.Look);
        }

        if (shown.Face.TalkSeconds > 0)
        {
            face?.Talk(shown.Face.TalkSeconds);
        }

        return true;
    }
}
