using System;
using System.Collections.Generic;
using System.Globalization;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Rules.Combat;
using Sanzen.Core.Rules.World;
using Sanzen.Core.Sim;
using CoreVector3 = System.Numerics.Vector3;

namespace Sanzen.Gameplay.Gathering;

/// <summary>
/// Il segno che un nodo di risorse o un distruttibile è intero (SNZ-34): un'entità dell'ospite, che lui fa nascere per tutti dove sta il
/// marcatore e toglie per tutti quando il nodo si raccoglie o il distruttibile si rompe, e rifà nascere quando torna. Non si vede: ciò
/// che si vede è <see cref="GatheringLook"/>, che guarda se il suo segno c'è (<see cref="GatheringBoard"/>). Usare un nodo è chiedere di
/// prendere il suo segno, come un oggetto a terra: lo prende il primo, e decide l'ospite.
/// <para>Il segno di un distruttibile è anche ciò che si colpisce: un combattente della parte degli oggetti, con la vita della sua voce
/// e la stessa identità su ogni PC (<see cref="GatheringSpots.CombatantIdOf"/>), che solo i giocatori colpiscono (come il manichino,
/// SNZ-134, ma si rompe). Quando la vita finisce Sanzen.Core lo dice come la morte di un nemico, senza esperienza.</para>
/// </summary>
public partial class GatheringMark : Node3D
{
    /// <summary>Il tipo di entità replicata; il testo dice il tipo, la vita, il luogo e la chiave (<see cref="Detail"/>).</summary>
    public const string EntityKind = "gathering";

    private const string HurtboxScene = "res://scenes/gameplay/interactions/gathering_hurtbox.tscn";

    private GatheringBoard _board = null!;
    private Simulation? _simulation;

    /// <summary>Il luogo e il marcatore.</summary>
    public string Key { get; private set; } = string.Empty;

    /// <summary>Nodo di minerale, d'erba o distruttibile.</summary>
    public GatheringKind Kind { get; private set; }

    /// <summary>Per un distruttibile, chi si colpisce; per un nodo <c>null</c>.</summary>
    public Combatant? Combatant { get; private set; }

    /// <summary>Il testo dell'entità per il posto <paramref name="look"/>: tipo, vita, luogo e chiave, divisi da <c>|</c>, la chiave in fondo.</summary>
    public static string Detail(GatheringLook look)
    {
        ArgumentNullException.ThrowIfNull(look);
        return string.Create(CultureInfo.InvariantCulture, $"{(int)look.Kind}|{look.Definition?.Health ?? 0}|{look.Place}|{look.Key}");
    }

    /// <summary>Il segno dal testo della sua entità; <c>null</c> se il testo non si legge.</summary>
    public static GatheringMark? Create(string detail, GatheringBoard board, Simulation simulation)
    {
        ArgumentNullException.ThrowIfNull(detail);
        var parts = detail.Split('|', 4);
        if (parts.Length != 4 || !int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out var kind) || !Enum.IsDefined((GatheringKind)kind)
            || !int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var health) || health < 0 || parts[3].Length == 0)
        {
            return null;
        }

        var mark = new GatheringMark { Name = "Gathering", Key = parts[3], Kind = (GatheringKind)kind, _board = board };
        if (mark.Kind == GatheringKind.Breakable && health > 0)
        {
            mark._simulation = simulation;
            var stats = new Sanzen.Core.Rules.Stats.Stats(new Dictionary<StatId, double> { [StatId.MaxHealth] = health });
            mark.Combatant = new Combatant(GatheringSpots.CombatantIdOf(mark.Key), CombatTeam.Objects, stats);
            mark.Combatant.MoveTo(parts[2], CoreVector3.Zero);
            var hurtbox = GameScenes.Instantiate<Hurtbox>(HurtboxScene);
            hurtbox.Combatant = mark.Combatant;
            mark.AddChild(hurtbox);
        }

        return mark;
    }

    public override void _EnterTree()
    {
        _board.Arrive(this);
        if (Combatant is { } combatant && _simulation is { } simulation)
        {
            // Lo stesso distruttibile che torna è un combattente nuovo, con tutta la vita.
            simulation.State.Combat.Remove(combatant.Id);
            simulation.State.Combat.Add(combatant);
        }
    }

    public override void _Ready()
    {
        if (Combatant is { } combatant)
        {
            var at = GlobalPosition;
            combatant.MoveTo(combatant.LocationId, new CoreVector3(at.X, at.Y, at.Z));
        }
    }

    public override void _ExitTree()
    {
        _board.Leave(this);
        if (Combatant is { } combatant && _simulation?.State.Combat.TryGet(combatant.Id, out var current) == true && ReferenceEquals(current, combatant))
        {
            _simulation.State.Combat.Remove(combatant.Id);
        }
    }
}
