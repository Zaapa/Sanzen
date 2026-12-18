using System;
using System.Collections.Generic;
using Godot;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Definitions.Handwork;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Rules.Crafting;

namespace Sanzen.Gameplay;

/// <summary>
/// Chi guarda un altro che lavora a mano (SNZ-276, MINIGIOCO_FABBRO §6, «Gli altri vedono»): finché quel peer ha un lavoro aperto
/// (<see cref="IHandwork.WorkChanged"/>), ogni suo gesto (<see cref="IHandwork.GestureSeen"/>) fa sulla sua pedina la posa della Fucina, con
/// martello, pinza e pezzo, le scintille e il vapore (<see cref="HandworkLook"/>); a lavoro chiuso la posa esce e le mani si vuotano. Il
/// termometro, l'anello e i segni non si vedono: solo il corpo.
/// </summary>
public sealed class HandworkWatch
{
    private readonly IHandwork _work;
    private readonly ContentDb _content;
    private readonly Func<int, Node3D?> _avatarOf;
    private readonly Dictionary<int, (StructureId Structure, RecipeDef Recipe)> _workers = [];

    /// <summary>Guarda i lavori di <paramref name="work"/>; <paramref name="avatarOf"/> dà la pedina di un peer (una <see cref="PlayerAvatar"/>), o <c>null</c>.</summary>
    public HandworkWatch(IHandwork work, ContentDb content, Func<int, Node3D?> avatarOf)
    {
        _work = work ?? throw new ArgumentNullException(nameof(work));
        _content = content ?? throw new ArgumentNullException(nameof(content));
        _avatarOf = avatarOf ?? throw new ArgumentNullException(nameof(avatarOf));
        _work.WorkChanged += OnWorkChanged;
        _work.GestureSeen += OnGesture;
    }

    /// <summary>Smette di guardare.</summary>
    public void Stop()
    {
        _work.WorkChanged -= OnWorkChanged;
        _work.GestureSeen -= OnGesture;
    }

    private void OnWorkChanged(StructureId structure)
    {
        var turn = _work.WorkAt(structure);
        foreach (var (peer, work) in new List<KeyValuePair<int, (StructureId Structure, RecipeDef Recipe)>>(_workers))
        {
            if (work.Structure == structure && turn?.Peer != peer)
            {
                _workers.Remove(peer);
                Release(peer);
            }
        }

        if (turn is { IsOwn: false } other && _content.Recipes.TryGet(other.Recipe, out var recipe) && recipe.Handwork is not null)
        {
            _workers[other.Peer] = (structure, recipe);
        }
    }

    private void OnGesture(int peer, HandworkGesture gesture, HandworkHit hit)
    {
        if (!_workers.TryGetValue(peer, out var work) || _avatarOf(peer) is not PlayerAvatar avatar || !GodotObject.IsInstanceValid(avatar))
        {
            return;
        }

        var body = HandworkBody.Attach(avatar.GetNode<Node3D>("Body"));
        body.Prepare(work.Recipe.Product.ItemId);
        var pose = HandworkLook.PoseOf(gesture, SequencePose(work.Recipe));
        body.Show(pose, PieceOf(pose), false);
        if (gesture != HandworkGesture.Dip)
        {
            body.Steam(false);
        }

        HandworkLook.Gesture(avatar.Animator, body, gesture, hit, pose);
    }

    private void Release(int peer)
    {
        if (_avatarOf(peer) is PlayerAvatar avatar && GodotObject.IsInstanceValid(avatar))
        {
            avatar.Animator.StopForge();
            avatar.GetNode<Node3D>("Body").GetNodeOrNull<HandworkBody>("Model/Skeleton3D/" + HandworkBody.NodeName)?.Clear();
        }
    }

    // Da fuori lo stadio del pezzo non si sa: quello tipico della posa.
    private static HandworkPiece PieceOf(HandworkPose pose) => pose switch
    {
        HandworkPose.Bellows or HandworkPose.Pour => HandworkPiece.None,
        HandworkPose.Hammer => HandworkPiece.Hot,
        HandworkPose.Quench => HandworkPiece.Straw,
        _ => HandworkPiece.Tempered,
    };

    private static HandworkPose SequencePose(RecipeDef recipe)
    {
        foreach (var phase in recipe.Handwork!.Phases)
        {
            if (phase is SequencePhaseDef sequence)
            {
                return sequence.Tool switch
                {
                    SequenceTool.Rivets => HandworkPose.Rivet,
                    SequenceTool.String => HandworkPose.String,
                    _ => HandworkPose.Grind,
                };
            }
        }

        return HandworkPose.Grind;
    }
}
