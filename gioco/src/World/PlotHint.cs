using System;
using Godot;
using Sanzen.Core.Levels;
using Sanzen.Gameplay.Interactions;

namespace Sanzen.World;

/// <summary>
/// «Lotto libero» (SNZ-24, RF-50): lo vede il personaggio di questo PC su un lotto, o vicino al suo bordo; quale lo dice
/// Sanzen.Core (<see cref="Plots"/>). Non è un'interazione: non c'è niente da premere, e lascia il posto all'invito quando ce n'è uno.
/// </summary>
public partial class PlotHint : CanvasLayer
{
    public const string Scene = "res://scenes/world/plot_hint.tscn";

    /// <summary>Il luogo costruito, coi suoi lotti.</summary>
    public LevelPlace Level { get; set; } = null!;

    public Node3D Player { get; set; } = null!;

    public InteractionInvite Invite { get; set; } = null!;

    /// <summary>Da quanti metri dal bordo del lotto si vede.</summary>
    public float Reach { get; set; }

    /// <summary>Se c'è ancora qualcosa da costruire: senza, «Lotto libero» non si legge. Senza, sì.</summary>
    public Func<bool>? Offered { get; set; }

    private Label? _label;

    /// <summary>L'etichetta, cercata una volta: è figlia di questo nodo, e se ne va con lui.</summary>
    public Label Label => _label ??= GetNode<Label>("Label");

    public override void _Process(double delta) => Refresh();

    public void Refresh()
    {
        var at = Level.ToLocal(Player.GlobalPosition);
        Label.Visible = Offered?.Invoke() != false && Invite.Chosen is null && Invite.CanAct?.Invoke() != false && Plots.Near(Level.Plan.Markers, at.X, at.Z, Reach) is not null;
    }
}
