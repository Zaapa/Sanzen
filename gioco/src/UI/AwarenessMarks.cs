using System;
using System.Collections.Generic;
using Godot;
using Sanzen.Core.Data.Parameters;
using Sanzen.Core.Rules.Combat;
using Sanzen.Gameplay.Enemies;

namespace Sanzen.UI;

/// <summary>
/// Le icone sopra i nemici che stanno per notarci (SNZ-222): a ogni fotogramma, per ogni nemico vivo del luogo che ha un'icona
/// (<see cref="Enemy.Awareness"/>, decisa da chi lo fa pensare con Sanzen.Core) ed è entro <c>enemies.awareness.showDistance</c> dal personaggio
/// di questo PC, il punto sopra la sua testa sullo schermo; <see cref="AwarenessPainter"/> le disegna nello stile «Forgia». Solo presentazione:
/// il segno e quanto è piena li dice <see cref="Core.Rules.Ai.Awareness"/>. Accanto, le icone dei suoi stati (SNZ-302, <see cref="StatusDial"/>), entro la
/// stessa distanza, disegnate da <see cref="StatusPainter"/>: in fila e centrate sopra la testa; da provocato lo scudo rosso sta al posto dell'icona
/// dell'attenzione. Niente si crea per fotogramma: le liste si svuotano e si riempiono.
/// </summary>
public partial class AwarenessMarks : CanvasLayer
{
    /// <summary>La scena delle icone.</summary>
    public const string Scene = "res://scenes/ui/awareness_marks.tscn";

    /// <summary>Il nome del nodo nella scena del luogo.</summary>
    public const string NodeName = "AwarenessMarks";

    // Quanto sopra gli occhi del nemico sta l'icona, in metri: solo aspetto.
    private const float AboveEyes = 0.7f;

    private readonly List<AwarenessMark> _shown = [];
    private readonly List<StatusMark> _statuses = [];
    private readonly StatusBadge[] _badges = new StatusBadge[StatusDial.Most];
    private AwarenessPainter? _painter;
    private StatusPainter? _statusPainter;

    /// <summary>La camera del luogo.</summary>
    public Camera3D? Camera { get; set; }

    /// <summary>Il personaggio di questo PC: la distanza si conta da lui.</summary>
    public Node3D? Viewer { get; set; }

    /// <summary>I nemici del luogo.</summary>
    public EnemyPack? Pack { get; set; }

    /// <summary>L'icona dei parametri (<c>enemies.awareness</c>).</summary>
    public EnemyAwarenessParameters? Parameters { get; set; }

    /// <summary>Le icone come si vedono adesso.</summary>
    public IReadOnlyList<AwarenessMark> Shown => _shown;

    /// <summary>Le icone degli stati come si vedono adesso (SNZ-302).</summary>
    public IReadOnlyList<StatusMark> Statuses => _statuses;

    /// <summary>Chi le disegna.</summary>
    public AwarenessPainter Painter => _painter ??= GetNode<AwarenessPainter>("Painter");

    /// <summary>Chi disegna le icone degli stati (SNZ-302).</summary>
    public StatusPainter StatusPainter => _statusPainter ??= CreateStatusPainter();

    public override void _Ready()
    {
        Painter.Marks = _shown;
        StatusPainter.Marks = _statuses;
    }

    public override void _Process(double delta) => Refresh();

    /// <summary>Le icone di adesso, dai nemici del luogo.</summary>
    public void Refresh()
    {
        var had = _shown.Count + _statuses.Count;
        _shown.Clear();
        _statuses.Clear();
        if (Camera is { } camera && GodotObject.IsInstanceValid(camera) && Viewer is { } viewer && GodotObject.IsInstanceValid(viewer) && Pack is { } pack
            && Parameters is { } parameters)
        {
            var from = viewer.GlobalPosition;
            var enemies = pack.Enemies;
            for (var index = 0; index < enemies.Count; index++)
            {
                var enemy = enemies[index];
                if (GodotObject.IsInstanceValid(enemy) && !enemy.IsDying && enemy.GlobalPosition.DistanceTo(from) is var distance && distance <= parameters.ShowDistance)
                {
                    Mark(camera, enemy, distance, parameters);
                }
            }
        }

        if (had > 0 || _shown.Count + _statuses.Count > 0)
        {
            Painter.QueueRedraw();
            StatusPainter.QueueRedraw();
        }
    }

    // Le icone di un nemico, in fila sopra la testa: l'attenzione (se non è provocato), poi gli stati.
    private void Mark(Camera3D camera, Enemy enemy, double distance, EnemyAwarenessParameters parameters)
    {
        var count = enemy.StatusDial.Read(enemy.Combatant.Statuses, null, _badges);
        var aware = enemy.Awareness.IsShownAt(distance, parameters) && !(count > 0 && _badges[0].Kind == StatusBadgeKind.Taunted);
        var above = enemy.Eyes + (Vector3.Up * AboveEyes);
        if ((!aware && count == 0) || camera.IsPositionBehind(above))
        {
            return;
        }

        var at = camera.UnprojectPosition(above);
        var step = Math.Max(Painter.MarkSize, StatusPainter.MarkSize) + StatusPainter.Gap;
        var left = at.X - ((count + (aware ? 1 : 0) - 1) * step / 2f);
        if (aware)
        {
            _shown.Add(new AwarenessMark(at with { X = left }, enemy.Awareness));
            left += step;
        }

        for (var badge = 0; badge < count; badge++)
        {
            _statuses.Add(new StatusMark(at with { X = left + (badge * step) }, _badges[badge]));
        }
    }

    private StatusPainter CreateStatusPainter()
    {
        var painter = new StatusPainter { Name = "Statuses", MouseFilter = Control.MouseFilterEnum.Ignore, TextureFilter = CanvasItem.TextureFilterEnum.Nearest };
        painter.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(painter);
        return painter;
    }
}
