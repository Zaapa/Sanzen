using System.Collections.Generic;
using Godot;
using Sanzen.Core.Data.Parameters;
using Sanzen.Gameplay.Enemies;

namespace Sanzen.UI;

/// <summary>
/// Le icone sopra i nemici che stanno per notarci (SNZ-222): a ogni fotogramma, per ogni nemico vivo del luogo che ha un'icona
/// (<see cref="Enemy.Awareness"/>, decisa da chi lo fa pensare con Sanzen.Core) ed è entro <c>enemies.awareness.showDistance</c> dal personaggio
/// di questo PC, il punto sopra la sua testa sullo schermo; <see cref="AwarenessPainter"/> le disegna nello stile «Forgia». Solo presentazione:
/// il segno e quanto è piena li dice <see cref="Core.Rules.Ai.Awareness"/>. Niente si crea per fotogramma: la lista si svuota e si riempie.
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
    private AwarenessPainter? _painter;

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

    /// <summary>Chi le disegna.</summary>
    public AwarenessPainter Painter => _painter ??= GetNode<AwarenessPainter>("Painter");

    public override void _Ready() => Painter.Marks = _shown;

    public override void _Process(double delta) => Refresh();

    /// <summary>Le icone di adesso, dai nemici del luogo.</summary>
    public void Refresh()
    {
        var had = _shown.Count;
        _shown.Clear();
        if (Camera is { } camera && GodotObject.IsInstanceValid(camera) && Viewer is { } viewer && GodotObject.IsInstanceValid(viewer) && Pack is { } pack
            && Parameters is { } parameters)
        {
            var from = viewer.GlobalPosition;
            var enemies = pack.Enemies;
            for (var index = 0; index < enemies.Count; index++)
            {
                var enemy = enemies[index];
                if (!GodotObject.IsInstanceValid(enemy) || enemy.IsDying || !enemy.Awareness.IsShownAt(enemy.GlobalPosition.DistanceTo(from), parameters))
                {
                    continue;
                }

                var above = enemy.Eyes + (Vector3.Up * AboveEyes);
                if (!camera.IsPositionBehind(above))
                {
                    _shown.Add(new AwarenessMark(camera.UnprojectPosition(above), enemy.Awareness));
                }
            }
        }

        if (had > 0 || _shown.Count > 0)
        {
            Painter.QueueRedraw();
        }
    }
}
