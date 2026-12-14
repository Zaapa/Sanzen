using System;
using System.Collections.Generic;
using Godot;
using Sanzen.Core.Rules.World;
using CoreVector3 = System.Numerics.Vector3;

namespace Sanzen.Gameplay.Interactions;

/// <summary>
/// L'invito a interagire (SNZ-30, ARCHITETTURA §7.3): il personaggio di questo PC, e solo lui, vede l'invito dell'interazione a
/// portata (<c>interaction.reach</c>) più vicina al centro dello schermo; la sceglie Sanzen.Core (<see cref="InteractionChoice"/>).
/// Con <c>interact</c> la usa. In gruppo ogni PC ha il suo: chi è lontano non vede niente. Non c'è con una schermata aperta né
/// quando il personaggio non può fare niente (da morto).
/// </summary>
public partial class InteractionInvite : CanvasLayer
{
    /// <summary>La scena dell'invito.</summary>
    public const string Scene = "res://scenes/gameplay/interactions/interaction_invite.tscn";

    /// <summary>L'azione che usa l'interazione dell'invito.</summary>
    public const string Action = "interact";

    private IReadOnlyList<InteractionSpot> _spots = [];
    private CoreVector3[] _centers = [];
    private Label? _label;

    /// <summary>Il personaggio di questo PC, coi piedi nella sua origine.</summary>
    public Node3D? Player { get; set; }

    /// <summary>La camera del luogo.</summary>
    public Camera3D? Camera { get; set; }

    /// <summary>La portata, in metri.</summary>
    public float Reach { get; set; }

    /// <summary>Se adesso il personaggio può interagire: no con una schermata aperta o da morto. Senza, sempre.</summary>
    public Func<bool>? CanAct { get; set; }

    /// <summary>I posti fra cui scegliere.</summary>
    public IReadOnlyList<InteractionSpot> Spots
    {
        get => _spots;
        set
        {
            _spots = value ?? [];
            _centers = new CoreVector3[_spots.Count];
        }
    }

    /// <summary>Il posto che invita adesso, o <c>null</c>.</summary>
    public InteractionSpot? Chosen { get; private set; }

    /// <summary>L'etichetta dell'invito: visibile solo mentre c'è.</summary>
    public Label Label => _label ??= GetNode<Label>("Label");

    public override void _Ready() => Label.Visible = false;

    public override void _Process(double delta)
    {
        Refresh();
        if (Chosen is { } chosen && Input.IsActionJustPressed(Action))
        {
            chosen.Use();
        }
    }

    /// <summary>Sceglie di nuovo l'invito, da dove sono adesso il personaggio e la camera.</summary>
    public void Refresh()
    {
        Chosen = Pick();
        Label.Visible = Chosen is not null;
        if (Chosen is { } chosen)
        {
            Label.Text = chosen.Invitation();
        }
    }

    private InteractionSpot? Pick()
    {
        if (Player is not { } player || Camera is not { } camera || _spots.Count == 0 || !player.IsInsideTree() || !camera.IsInsideTree()
            || CanAct?.Invoke() == false)
        {
            return null;
        }

        for (var index = 0; index < _spots.Count; index++)
        {
            if (!IsInstanceValid(_spots[index]) || !_spots[index].IsInsideTree())
            {
                return null;
            }
        }

        for (var index = 0; index < _spots.Count; index++)
        {
            _centers[index] = ToCore(_spots[index].Center);
        }

        var body = player.GlobalPosition + (Vector3.Up * InteractionSpot.CenterHeight);
        var look = -camera.GlobalBasis.Z;
        return InteractionChoice.Pick(ToCore(body), ToCore(camera.GlobalPosition), ToCore(look), _centers, Reach) is { } chosen ? _spots[chosen] : null;
    }

    private static CoreVector3 ToCore(Vector3 vector) => new(vector.X, vector.Y, vector.Z);
}
