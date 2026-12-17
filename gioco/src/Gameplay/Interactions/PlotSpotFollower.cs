using Godot;
using Sanzen.Core.Levels;

namespace Sanzen.Gameplay.Interactions;

/// <summary>
/// Tiene il posto di un lotto (il suo genitore, figlio del luogo) sul punto del lotto più vicino al personaggio di questo PC, prima che
/// l'invito scelga: niente memoria a ogni fotogramma.
/// </summary>
public partial class PlotSpotFollower : Node
{
    // Prima dell'invito, che sceglie nel suo _Process.
    private const int BeforeTheInvite = -1;

    private InteractionSpot? _spot;
    private Node3D? _place;

    /// <summary>Il lotto.</summary>
    public LevelMarker Plot { get; set; } = null!;

    /// <summary>Il personaggio di questo PC, quello dell'invito; senza, il posto resta nel mezzo del lotto.</summary>
    public Node3D? Player { get; set; }

    public override void _Ready()
    {
        ProcessPriority = BeforeTheInvite;
        _spot = GetParent<InteractionSpot>();
        _place = _spot.GetParent<Node3D>();
        Follow();
    }

    public override void _Process(double delta) => Follow();

    /// <summary>Mette il posto sul punto del lotto più vicino al personaggio, alla quota del lotto.</summary>
    public void Follow()
    {
        if (_spot is null || _place is null || Player is not { } player || !player.IsInsideTree())
        {
            return;
        }

        var at = _place.ToLocal(player.GlobalPosition);
        var (x, z) = Plots.NearestPoint(Plot, at.X, at.Z);
        _spot.Position = new Vector3(x, _spot.Position.Y, z);
    }
}
