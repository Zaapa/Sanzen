using System;
using System.Collections.Generic;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Rules.Combat;
using Sanzen.Core.Sim;
using Sanzen.Gameplay;
using CoreVector3 = System.Numerics.Vector3;

namespace Sanzen.World;

/// <summary>
/// Il nemico di prova (T-018), solo nella scena di prova e non nei dati del gioco: i nemici veri sono le
/// specie di <c>specie.json</c> (T-019, T-021). Ha gli stessi componenti di combattimento di un personaggio
/// (E-2), coi valori di prova della scena; l'esperienza che dà è quella di base di <c>parametri.json</c>, come il
/// comando di prova F9. Non attacca (il comportamento è di T-021). A vita zero Sanzen.Core pubblica
/// <c>EnemyKilled</c>; qui il corpo si rimpicciolisce per <see cref="DeathSeconds"/> (l'animazione segnaposto)
/// e sparisce.
/// </summary>
public partial class TestDummy : Node3D
{
    private Simulation? _simulation;

    /// <summary>La vita massima di prova.</summary>
    [Export]
    public int MaxHealth { get; set; }

    /// <summary>Il danno di prova (lo usa il comando di prova «il nemico colpisce»).</summary>
    [Export]
    public int Damage { get; set; }

    /// <summary>La riduzione del danno di prova.</summary>
    [Export]
    public int DamageReduction { get; set; }

    /// <summary>Quanto dura l'animazione della morte, in secondi.</summary>
    [Export]
    public double DeathSeconds { get; set; }

    /// <summary>Il combattente di Sanzen.Core; <c>null</c> finché la scena non entra in partita.</summary>
    public Combatant? Combatant { get; private set; }

    /// <summary>Vero dalla morte, mentre l'animazione è in corso.</summary>
    public bool IsDying { get; private set; }

    public HitFlash HitFlash => GetNode<HitFlash>("HitFlash");

    private Hurtbox Hurtbox => GetNode<Hurtbox>("Hurtbox");

    /// <summary>Entra in partita nel luogo <paramref name="locationId"/>.</summary>
    public void Bind(Simulation simulation, GameEvents events, string locationId)
    {
        ArgumentNullException.ThrowIfNull(simulation);
        _simulation = simulation;
        var stats = new Sanzen.Core.Rules.Stats.Stats(new Dictionary<StatId, double>
        {
            [StatId.MaxHealth] = MaxHealth,
            [StatId.Damage] = Damage,
            [StatId.DamageReduction] = DamageReduction,
        });
        Combatant = new Combatant(Guid.NewGuid(), CombatTeam.Enemies, stats)
        {
            ExperienceReward = simulation.Content.Parameters.Progression.ExperiencePerKill,
        };
        Combatant.MoveTo(locationId, ToCore(GlobalPosition));
        simulation.State.Combat.Add(Combatant);
        Hurtbox.Combatant = Combatant;
        HitFlash.Bind(events, Combatant.Id);
    }

    public override void _PhysicsProcess(double delta)
    {
        if (Combatant is null || IsDying)
        {
            return;
        }

        Combatant.MoveTo(Combatant.LocationId, ToCore(GlobalPosition));
        if (Combatant.Health.IsDead)
        {
            Die();
        }
    }

    public override void _ExitTree()
    {
        if (Combatant is not null)
        {
            _simulation?.State.Combat.Remove(Combatant.Id);
        }
    }

    private void Die()
    {
        IsDying = true;
        Hurtbox.Combatant = null;
        var tween = CreateTween();
        tween.TweenProperty(this, "scale", new Vector3(0.05f, 0.05f, 0.05f), DeathSeconds);
        tween.TweenCallback(Callable.From(QueueFree));
    }

    private static CoreVector3 ToCore(Vector3 vector) => new(vector.X, vector.Y, vector.Z);
}
