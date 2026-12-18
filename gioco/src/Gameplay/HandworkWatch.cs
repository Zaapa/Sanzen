using System;
using System.Collections.Generic;
using System.Linq;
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
/// termometro, l'anello e i segni non si vedono: solo il corpo. Dalla SNZ-334 anche gli attrezzi della sua Fucina si muovono come per lui
/// (<see cref="HandworkTools.Watch"/>: il martello appoggiato nascosto, la mola, il mantice e il fuoco, l'acqua), dal primo gesto visto fino
/// alla chiusura del lavoro.
/// <para>SNZ-284, il Laboratorio: le pose del pestello, del mestolo col soffietto, della boccetta; e a ogni stadio del calderone
/// (<see cref="IHandwork.StageSeen"/>) il liquido prende il colore che dice chi decide, col vapore.</para>
/// </summary>
public sealed class HandworkWatch
{
    private readonly IHandwork _work;
    private readonly ContentDb _content;
    private readonly Func<int, Node3D?> _avatarOf;
    private readonly Dictionary<int, (StructureId Structure, RecipeDef Recipe)> _workers = [];
    private readonly Dictionary<int, HandworkTools> _tools = [];
    private readonly Func<StructureId, Vector3, string, HandworkTools?>? _takeTools;

    /// <summary>
    /// Guarda i lavori di <paramref name="work"/>; <paramref name="avatarOf"/> dà la pedina di un peer (una <see cref="PlayerAvatar"/>), o
    /// <c>null</c>; <paramref name="takeTools"/> prende gli attrezzi della struttura vicino a un punto, in un nodo col nome dato.
    /// </summary>
    public HandworkWatch(IHandwork work, ContentDb content, Func<int, Node3D?> avatarOf, Func<StructureId, Vector3, string, HandworkTools?>? takeTools = null)
    {
        _takeTools = takeTools;
        _work = work ?? throw new ArgumentNullException(nameof(work));
        _content = content ?? throw new ArgumentNullException(nameof(content));
        _avatarOf = avatarOf ?? throw new ArgumentNullException(nameof(avatarOf));
        _work.WorkChanged += OnWorkChanged;
        _work.GestureSeen += OnGesture;
        _work.StageSeen += OnStage;
    }

    /// <summary>Smette di guardare.</summary>
    public void Stop()
    {
        foreach (var peer in new List<int>(_tools.Keys))
        {
            Release(peer);
        }

        _work.WorkChanged -= OnWorkChanged;
        _work.GestureSeen -= OnGesture;
        _work.StageSeen -= OnStage;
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
        if (!_workers.TryGetValue(peer, out var work))
        {
            return;
        }

        var avatar = _avatarOf(peer) as PlayerAvatar;
        var seen = avatar is not null && GodotObject.IsInstanceValid(avatar);
        var pose = HandworkLook.PoseOf(gesture, SequencePose(work.Recipe), IsLaboratory(work.Recipe));
        var tools = ToolsOf(peer, work.Structure, seen ? avatar!.GlobalPosition : Vector3.Zero);
        if (tools is not null)
        {
            tools.Watch(pose, gesture);
        }

        if (!seen || avatar is null)
        {
            return;
        }

        var body = HandworkBody.Attach(avatar.GetNode<Node3D>("Body"));
        body.Prepare(work.Recipe.Product.ItemId);
        body.Show(pose, PieceOf(pose), false);
        if (gesture != HandworkGesture.Dip)
        {
            body.Steam(false);
        }

        HandworkLook.Gesture(avatar.Animator, body, gesture, hit, pose);
    }

    // Il calderone di chi lavora è passato a uno stadio: il liquido del suo colore, e il vapore.
    private void OnStage(int peer, int stage, string color)
    {
        if (!_workers.TryGetValue(peer, out var work) || !Color.HtmlIsValid(color))
        {
            return;
        }

        var avatar = _avatarOf(peer);
        var near = avatar is not null && GodotObject.IsInstanceValid(avatar) ? avatar.GlobalPosition : Vector3.Zero;
        if (ToolsOf(peer, work.Structure, near) is { } tools)
        {
            tools.Liquid(color);
            tools.Watch(HandworkPose.Stir, HandworkGesture.Bellows);
        }
    }

    // Gli attrezzi della struttura di chi lavora, presi la prima volta.
    private HandworkTools? ToolsOf(int peer, StructureId structure, Vector3 near)
    {
        if ((!_tools.TryGetValue(peer, out var tools) || !GodotObject.IsInstanceValid(tools)) && _takeTools is not null
            && _takeTools(structure, near, $"{HandworkTools.NodeName}_{peer}") is { } taken)
        {
            _tools[peer] = tools = taken;
        }

        return tools is not null && GodotObject.IsInstanceValid(tools) ? tools : null;
    }

    // Un lavoro col calderone è del Laboratorio: il soffietto e il versamento sono i suoi.
    private static bool IsLaboratory(RecipeDef recipe) => recipe.Handwork!.Phases.Any(phase => phase is BrewPhaseDef or GrindPhaseDef or DistillPhaseDef);

    private void Release(int peer)
    {
        if (_tools.Remove(peer, out var tools) && GodotObject.IsInstanceValid(tools))
        {
            tools.Release();
            tools.QueueFree();
        }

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
        HandworkPose.Pestle or HandworkPose.Stir or HandworkPose.Distill or HandworkPose.Cork => HandworkPiece.None,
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
