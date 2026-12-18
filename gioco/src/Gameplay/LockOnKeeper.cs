using System.Collections.Generic;
using Godot;
using Sanzen.Core.Data.Parameters;
using Sanzen.Core.Rules.Combat;
using Sanzen.Gameplay.Enemies;
using Sanzen.UI;
using Sanzen.World;
using CoreVector3 = System.Numerics.Vector3;

namespace Sanzen.Gameplay;

/// <summary>
/// L'aggancio del personaggio di questo PC (SNZ-267): finché chi colpisce da vicino tiene premuto l'attacco (<see cref="PlayerCombat.WantsLockOn"/>),
/// a ogni passo chiede a Sanzen.Core (<see cref="LockOn"/>) a quale nemico del luogo è agganciato, dice alla camera dove guardare
/// (<see cref="ThirdPersonCamera.LockedAt"/>) e mostra sul nemico il segno di <see cref="LockOnPainter"/>, nello stile «Forgia». Solo sul PC che
/// gioca: niente viaggia in rete. Niente si crea per passo: la lista dei nemici si svuota e si riempie.
/// </summary>
public partial class LockOnKeeper : CanvasLayer
{
    /// <summary>La scena dell'aggancio.</summary>
    public const string Scene = "res://scenes/gameplay/lock_on.tscn";

    /// <summary>Il nome del nodo nella scena del luogo.</summary>
    public const string NodeName = "LockOn";

    // A che parte dell'altezza degli occhi del nemico si guarda e sta il segno: il busto alto. Solo aspetto.
    private const float ChestShare = 0.85f;

    private readonly List<LockOnCandidate> _candidates = [];
    private LockOn? _rule;
    private float _maxDown;
    private LockOnPainter? _painter;

    /// <summary>La camera del luogo.</summary>
    public ThirdPersonCamera? Camera { get; set; }

    /// <summary>Il personaggio di questo PC.</summary>
    public PlayerController? Player { get; set; }

    /// <summary>I nemici del luogo.</summary>
    public EnemyPack? Pack { get; set; }

    /// <summary>Il nemico agganciato adesso, o <c>null</c>.</summary>
    public Enemy? Target { get; private set; }

    /// <summary>Chi disegna il segno.</summary>
    public LockOnPainter Painter => _painter ??= GetNode<LockOnPainter>("Painter");

    /// <summary>Da ora si aggancia coi numeri di <paramref name="parameters"/> (<c>combat.lockOn*</c>).</summary>
    public void Bind(CombatParameters parameters)
    {
        _rule = new LockOn(parameters);
        _maxDown = (float)parameters.LockOnMaxDownDegrees;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_rule is null || Player is not { } player || !IsInstanceValid(player) || Pack is not { } pack || Camera is not { } camera || !IsInstanceValid(camera))
        {
            return;
        }

        _candidates.Clear();
        var enemies = pack.Enemies;
        for (var index = 0; index < enemies.Count; index++)
        {
            var enemy = enemies[index];
            if (IsInstanceValid(enemy) && enemy.Combatant is { } combatant)
            {
                _candidates.Add(new LockOnCandidate(combatant.Id, ToCore(enemy.GlobalPosition), !enemy.IsDying && !combatant.Health.IsDead));
            }
        }

        var target = _rule.Step(player.Combat.WantsLockOn, ToCore(player.GlobalPosition), camera.LookYaw, _candidates);
        Target = null;
        for (var index = 0; target is not null && index < enemies.Count; index++)
        {
            if (IsInstanceValid(enemies[index]) && enemies[index].Combatant?.Id == target)
            {
                Target = enemies[index];
            }
        }

        camera.LockMaxDownDegrees = _maxDown;
        camera.LockedAt = Target is { } locked ? Chest(locked) : null;
        player.Combat.IsLockedOn = Target is not null;
    }

    public override void _Process(double delta)
    {
        var shown = Target is { } target && IsInstanceValid(target) && Camera is { } camera && IsInstanceValid(camera) && !camera.IsPositionBehind(Chest(target));
        if (shown)
        {
            Painter.At = Camera!.UnprojectPosition(Chest(Target!));
        }

        if (shown || Painter.Shown)
        {
            Painter.Shown = shown;
            Painter.QueueRedraw();
        }
    }

    public override void _ExitTree()
    {
        if (Camera is { } camera && IsInstanceValid(camera))
        {
            camera.LockedAt = null;
        }
    }

    private static Vector3 Chest(Enemy enemy) => enemy.GlobalPosition + (Vector3.Up * (enemy.EyeHeight * ChestShare));

    private static CoreVector3 ToCore(Vector3 vector) => new(vector.X, vector.Y, vector.Z);
}
