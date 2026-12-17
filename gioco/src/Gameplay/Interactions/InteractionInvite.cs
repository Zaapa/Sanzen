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
/// quando il personaggio non può fare niente (da morto). Un posto da tenere premuto (<see cref="InteractionSpot.Holding"/>, SNZ-203) riceve il
/// tasto a ogni fotogramma finché è premuto, e una volta il rilascio.
/// <para>Oltre ai posti del luogo ci sono quelli che vanno e vengono, che dice <see cref="Nearby"/>: le pile a terra e i corpi a portata
/// (SNZ-43, <see cref="ItemsInReach"/>). Gli inviti che possono agire scelgono insieme: fra tutti i loro posti, uno solo invita, con la
/// stessa regola, ognuno alla portata del suo invito, e <c>interact</c> usa solo quello.</para>
/// </summary>
public partial class InteractionInvite : CanvasLayer
{
    /// <summary>La scena dell'invito.</summary>
    public const string Scene = "res://scenes/gameplay/interactions/interaction_invite.tscn";

    /// <summary>L'azione che usa l'interazione dell'invito.</summary>
    public const string Action = "interact";

    // Gli inviti nell'albero, che scelgono insieme: una lista e non un gruppo del motore, che a ogni fotogramma allocherebbe.
    private static readonly List<InteractionInvite> Present = [];

    private readonly List<InteractionSpot> _offered = [];
    private readonly List<CoreVector3> _centers = [];
    private readonly List<float> _reaches = [];
    private IReadOnlyList<InteractionSpot> _spots = [];
    // Il nome dell'azione una volta sola: un testo al suo posto diventerebbe uno StringName a ogni fotogramma (ARCHITETTURA §9.2).
    private static readonly StringName ActionName = Action;


    private Label? _label;
    private InteractionSpot? _held;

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
        set => _spots = value ?? [];
    }

    /// <summary>I posti che vanno e vengono, chiesti a ogni scelta (SNZ-43); senza, nessuno.</summary>
    public Func<IReadOnlyList<InteractionSpot>>? Nearby { get; set; }

    /// <summary>Il posto che invita adesso, o <c>null</c>.</summary>
    public InteractionSpot? Chosen { get; private set; }

    /// <summary>L'etichetta dell'invito: visibile solo mentre c'è.</summary>
    public Label Label => _label ??= GetNode<Label>("Label");

    public override void _EnterTree() => Present.Add(this);

    public override void _ExitTree() => Present.Remove(this);

    public override void _Ready() => Label.Visible = false;

    public override void _Process(double delta)
    {
        Refresh();
        if (_held is null && Chosen is null)
        {
            return;
        }

        var isPressed = Input.IsActionPressed(ActionName);
        if (_held is { } held && (held != Chosen || !isPressed))
        {
            _held = null;
            if (IsInstanceValid(held))
            {
                held.Holding?.Invoke(false, 0);
            }
        }

        if (Chosen is { Holding: { } holding } heldNow)
        {
            if (isPressed)
            {
                _held = heldNow;
                holding(true, delta);
            }
        }
        else if (Chosen is { } chosen && Input.IsActionJustPressed(ActionName))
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
        if (!CanPick)
        {
            return null;
        }

        _offered.Clear();
        _reaches.Clear();
        Offer(_offered, _reaches);
        var mine = _offered.Count;
        if (mine == 0)
        {
            return null;
        }

        foreach (var other in Present)
        {
            if (other != this && other.CanPick)
            {
                other.Offer(_offered, _reaches);
            }
        }

        _centers.Clear();
        foreach (var spot in _offered)
        {
            _centers.Add(ToCore(spot.Center));
        }

        var body = Player!.GlobalPosition + (Vector3.Up * InteractionSpot.CenterHeight);
        var look = -Camera!.GlobalBasis.Z;
        return InteractionChoice.Pick(ToCore(body), ToCore(Camera.GlobalPosition), ToCore(look), _centers, _reaches) is { } chosen && chosen < mine ? _offered[chosen] : null;
    }

    private bool CanPick => Player is { } player && Camera is { } camera && player.IsInsideTree() && camera.IsInsideTree() && CanAct?.Invoke() != false;

    // I posti che offre adesso, con la sua portata: quelli del luogo, se ci sono ancora tutti, e quelli che vanno e vengono.
    private void Offer(List<InteractionSpot> into, List<float> reaches)
    {
        for (var index = 0; index < _spots.Count; index++)
        {
            if (!IsInstanceValid(_spots[index]) || !_spots[index].IsInsideTree())
            {
                return;
            }
        }

        for (var index = 0; index < _spots.Count; index++)
        {
            // Un posto che adesso non invita (SNZ-34: un nodo consumato, un distruttibile rotto) non entra nella scelta.
            if (_spots[index].Offered?.Invoke() != false)
            {
                into.Add(_spots[index]);
                reaches.Add(Reach);
            }
        }

        if (Nearby?.Invoke() is not { } nearby)
        {
            return;
        }

        for (var index = 0; index < nearby.Count; index++)
        {
            if (IsInstanceValid(nearby[index]) && nearby[index].IsInsideTree() && nearby[index].Offered?.Invoke() != false)
            {
                into.Add(nearby[index]);
                reaches.Add(Reach);
            }
        }
    }

    private static CoreVector3 ToCore(Vector3 vector) => new(vector.X, vector.Y, vector.Z);
}
