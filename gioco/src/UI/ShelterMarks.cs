using System;
using System.Collections.Generic;
using Godot;
using Sanzen.Core.Rules.Characters;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Rules.Combat;
using Sanzen.Gameplay;
using Sanzen.Net;
using Sanzen.World;

namespace Sanzen.UI;

/// <summary>
/// I segni del balzo del protettore (SNZ-300, docs/ABILITA_CLASSE.md §2.1 e §2.5), su ogni PC: a ogni fotogramma, per ogni personaggio presente che
/// un compagno protegge (lo stato «protetto», deciso da chi decide e detto dall'ospite), il filo dorato fra i due e lo scudo sopra di lui; e, solo per
/// il personaggio di questo PC, finché il balzo è pronto, lo scudo vuoto sopra il compagno che sceglierebbe (<see cref="LeapScout"/>,
/// <see cref="GuardianLeap.Plan"/>). Li disegna <see cref="ShelterPainter"/> nello stile «Forgia». Solo presentazione; niente si crea per fotogramma.
/// </summary>
public partial class ShelterMarks : CanvasLayer
{
    /// <summary>Il nome del nodo nella scena del luogo.</summary>
    public const string NodeName = "ShelterMarks";

    // Il filo va da petto a petto, lo scudo sta sopra la testa: solo aspetto, in metri sopra i piedi.
    private const float ChestHeight = 1.1f;
    private const float AboveHead = 2.3f;

    private static readonly NodePath MatchPath = "../Match";

    private readonly List<ShelterThread> _threads = [];
    private ShelterPainter? _painter;
    private AbilityCaster? _caster;
    private bool _hadPreview;

    /// <summary>La camera del luogo.</summary>
    public ThirdPersonCamera? Camera { get; set; }

    /// <summary>Il personaggio di questo PC.</summary>
    public PlayerController? Player { get; set; }

    /// <summary>I fili come si vedono adesso.</summary>
    public IReadOnlyList<ShelterThread> Threads => _threads;

    /// <summary>Dove sta adesso, sullo schermo, lo scudo vuoto sul compagno che il balzo sceglierebbe; <c>null</c> se non c'è.</summary>
    public Vector2? Preview => Painter.Preview;

    /// <summary>Il compagno che il balzo sceglierebbe adesso; <c>null</c> se nessuno o se il balzo non è pronto.</summary>
    public Guid? Chosen { get; private set; }

    /// <summary>Chi li disegna.</summary>
    public ShelterPainter Painter => _painter ??= CreatePainter();

    public override void _Ready() => Painter.Threads = _threads;

    public override void _Process(double delta) => Refresh();

    /// <summary>I segni di adesso.</summary>
    public void Refresh()
    {
        var had = _threads.Count;
        _threads.Clear();
        Chosen = null;
        Vector2? preview = null;
        if (Camera is { } camera && IsInstanceValid(camera) && Player is { } player && IsInstanceValid(player))
        {
            if (GetNodeOrNull<MatchSync>(MatchPath) is { } match)
            {
                FindThreads(camera, player, match);
            }

            preview = PreviewOf(camera, player);
        }

        Painter.Preview = preview;
        if (had > 0 || _threads.Count > 0 || preview is not null || _hadPreview)
        {
            Painter.QueueRedraw();
        }

        _hadPreview = preview is not null;
    }

    // Chi è protetto da un compagno: il filo da lui al compagno, e lo scudo sopra il compagno.
    private void FindThreads(Camera3D camera, PlayerController player, MatchSync match)
    {
        var own = player.Combat.Combatant;
        var present = match.Present;
        for (var index = 0; index < present.Count; index++)
        {
            var id = present[index].CharacterId;
            var statuses = own?.Id == id ? own.Statuses : match.Combat?.StatusesOf(id);
            if (statuses is not { IsSheltered: true, ShelteredBy: { } guardian } || guardian == id
                || BodyOf(match, player, id) is not { } sheltered || BodyOf(match, player, guardian) is not { } warding)
            {
                continue;
            }

            var (from, to, above) = (warding + (Vector3.Up * ChestHeight), sheltered + (Vector3.Up * ChestHeight), sheltered + (Vector3.Up * AboveHead));
            if (!camera.IsPositionBehind(from) && !camera.IsPositionBehind(to) && !camera.IsPositionBehind(above))
            {
                _threads.Add(new ShelterThread(camera.UnprojectPosition(from), camera.UnprojectPosition(to), camera.UnprojectPosition(above)));
            }
        }
    }

    // Solo per chi gioca qui: il balzo pronto e il compagno che sceglierebbe adesso, verso la mira della camera.
    private Vector2? PreviewOf(ThirdPersonCamera camera, PlayerController player)
    {
        if (player.Combat.Combatant is not { Health.IsDead: false, Health.IsDown: false } own || own.Pulses.IsOn || player.IsLeaping)
        {
            return null;
        }

        _caster ??= player.Combat.Caster;
        for (var slot = 0; slot < ClassDef.AbilitySlotCount; slot++)
        {
            if (own.Abilities.InSlot(slot) is not { } ability || _caster.LeapOf(ability) is not { } leap || !own.Abilities.IsReady(ability)
                || (own.Stamina is { } pool && leap.StaminaCost > 0 && !pool.Affords(leap.StaminaCost)))
            {
                continue;
            }

            if (_caster.PlanLeap(ability, new AimDirection(camera.LookYaw, 0f)) is { Ally: { } ally } plan)
            {
                Chosen = ally;
                var above = new Vector3(plan.AllyAt.X, plan.AllyAt.Y, plan.AllyAt.Z) + (Vector3.Up * AboveHead);
                return camera.IsPositionBehind(above) ? null : camera.UnprojectPosition(above);
            }
        }

        return null;
    }

    // Dove stanno i piedi di un personaggio presente: quello di qui, o la sua pedina.
    private static Vector3? BodyOf(MatchSync match, PlayerController player, Guid id)
    {
        if (player.Combat.Combatant?.Id == id)
        {
            return player.GlobalPosition;
        }

        var present = match.Present;
        for (var index = 0; index < present.Count; index++)
        {
            if (present[index].CharacterId == id && match.Avatars.TryGetValue(present[index].Peer, out var pawn) && pawn.Visible)
            {
                return pawn.GlobalPosition;
            }
        }

        return null;
    }

    private ShelterPainter CreatePainter()
    {
        var painter = new ShelterPainter { Name = "Painter", MouseFilter = Control.MouseFilterEnum.Ignore };
        painter.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(painter);
        return painter;
    }
}
