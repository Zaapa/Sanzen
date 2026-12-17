using System;
using Godot;
using Sanzen.Core.Levels;

namespace Sanzen.Gameplay.Interactions;

/// <summary>
/// Il posto di un'interazione in un luogo (SNZ-30, ARCHITETTURA §7.3, §11.3): sta coi piedi al centro della cella del suo
/// marcatore, e i suoi figli sono ciò che si vede (il mercante). Dice il testo del suo invito, già tradotto, e che cosa
/// succede quando si usa: lo decide chi lo fa nascere (<see cref="IInteraction"/>).
/// </summary>
public partial class InteractionSpot : Node3D
{
    /// <summary>Quanto sta sopra i piedi il punto da cui si conta la portata e a cui guarda la camera: il petto.</summary>
    public const float CenterHeight = 1f;

    private Func<string> _invitation = () => string.Empty;
    private Action _use = () => { };

    /// <summary>Il marcatore da cui è nato.</summary>
    public LevelMarker? Marker { get; private set; }

    /// <summary>Il punto da cui si conta la portata, nello spazio del mondo.</summary>
    public Vector3 Center => GlobalPosition + (Vector3.Up * CenterHeight);

    /// <summary>È stato usato da chi gioca su questo PC.</summary>
    public event Action<InteractionSpot>? Used;

    /// <summary>
    /// Un posto per <paramref name="marker"/>, al centro della sua cella nelle coordinate del luogo, col testo
    /// <paramref name="invitation"/> (chiesto ogni volta, così segue la lingua) e ciò che fa <paramref name="use"/>.
    /// </summary>
    public static InteractionSpot At(LevelMarker marker, Func<string> invitation, Action use)
    {
        ArgumentNullException.ThrowIfNull(marker);
        return new InteractionSpot
        {
            Name = $"{marker.Kind}_{marker.X}_{marker.Layer}_{marker.Z}",
            Position = new Vector3(marker.X + 0.5f, marker.Layer - 1f, marker.Z + 0.5f),
            Marker = marker,
            _invitation = invitation,
            _use = use,
        };
    }

    /// <summary>
    /// Un posto senza marcatore, che si aggiunge a ciò che invita e ne segue l'origine (SNZ-43: una pila a terra, un corpo), col testo
    /// <paramref name="invitation"/> e ciò che fa <paramref name="use"/>.
    /// </summary>
    public static InteractionSpot On(string name, Func<string> invitation, Action use) => new() { Name = name, _invitation = invitation, _use = use };

    /// <summary>
    /// Un posto da tenere premuto (SNZ-203, la rianimazione), che non viene da un marcatore: si mette dove serve, anche su chi si muove.
    /// <paramref name="holding"/> riceve a ogni fotogramma se il tasto è premuto, e i secondi passati; falso una volta quando lo si lascia o il
    /// posto non invita più.
    /// </summary>
    public static InteractionSpot Held(string name, Func<string> invitation, Action<bool, double> holding) =>
        new() { Name = name, _invitation = invitation, Holding = holding };

    /// <summary>
    /// Se adesso il posto invita (SNZ-34): un nodo consumato no, un distruttibile mai (si colpisce). Senza, invita sempre. Un posto che non
    /// invita non si sceglie, e un altro a portata prende il suo invito.
    /// </summary>
    public Func<bool>? Offered { get; set; }

    /// <summary>Per un posto da tenere premuto, chi riceve il tasto; <c>null</c> per uno che si usa con un tocco.</summary>
    public Action<bool, double>? Holding { get; private set; }

    /// <summary>Il testo dell'invito, nella lingua di adesso.</summary>
    public string Invitation() => _invitation();

    /// <summary>Chi gioca su questo PC la usa.</summary>
    public void Use()
    {
        _use();
        Used?.Invoke(this);
    }
}
