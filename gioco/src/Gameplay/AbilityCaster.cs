using System;
using System.Collections.Generic;
using Godot;
using Sanzen.Core.Common;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Rules.Characters;
using Sanzen.Core.Rules.Combat;
using Sanzen.Core.Sim;
using Sanzen.Gameplay.Targeting;

namespace Sanzen.Gameplay;

/// <summary>
/// Chi usa le abilità (ARCHITETTURA §11.1 E-2): un nodo figlio del corpo che, per un'abilità, trova i bersagli
/// con la sua forma (<see cref="TargetFinder"/>, dalla posizione del corpo e dalla direzione della mira) e chiede a
/// Sanzen.Core di applicarla (<see cref="AbilityService.Use"/>). Nessuna regola qui.
/// <para>
/// Lo chiama solo chi decide (SNZ-92): da soli questo PC, in rete l'ospite, per il suo personaggio e per la pedina di
/// ogni client, così i bersagli si trovano con lo stesso codice per tutti. Un'abilità con un proiettile (SNZ-20) lo fa partire da qui
/// (<see cref="ProjectileShot"/>), e i suoi effetti arrivano con lui.
/// </para>
/// </summary>
public partial class AbilityCaster : Node3D
{
    private Simulation? _simulation;

    /// <summary>Il combattente che usa le abilità; <c>null</c> finché il corpo non entra in partita.</summary>
    public Combatant? Caster { get; private set; }

    /// <summary>
    /// La carica del prossimo tiro, da 0 a 1 (SNZ-20): la dice chi tira, appena prima di chiedere l'abilità, e vale per un uso solo. Senza, il tiro
    /// è carico del tutto. Per la pedina di un client la dice l'ospite, dalla richiesta (<c>AbilityRequest.Draw</c>).
    /// </summary>
    public float Draw { get; set; } = 1f;

    /// <summary>Quanti proiettili sono partiti da qui, decisi da questo PC: se un uso riuscito non ne ha fatto partire uno, lo decide un altro.</summary>
    public int Launched { get; private set; }

    /// <summary>Quanti proiettili sono partiti da qui solo per farsi vedere (<see cref="Show"/>).</summary>
    public int Shown { get; private set; }

    /// <summary>La carica dell'ultimo proiettile partito da qui, deciso o mostrato; 0 finché non ne parte uno.</summary>
    public float LastDraw { get; private set; }

    /// <summary>Il bersaglio di un'abilità, dal registro; <c>null</c> finché il corpo non è in partita.</summary>
    public TargetingDef? TargetingOf(AbilityId abilityId) => _simulation?.Content.Abilities.Get(abilityId).Targeting;

    /// <summary>Un tipo di proiettile, dal registro; <c>null</c> finché il corpo non è in partita.</summary>
    public ProjectileDef? ProjectileOf(ProjectileId projectileId) => _simulation?.Content.Projectiles.Get(projectileId);

    public void Bind(Simulation simulation, Combatant caster)
    {
        _simulation = simulation;
        Caster = caster;
    }

    /// <summary>
    /// Sulla pedina di un altro giocatore, su un client (SNZ-20): i registri per mostrarne i proiettili (<see cref="Show"/>), senza un combattente, che
    /// qui non c'è. Se è già legato non cambia niente.
    /// </summary>
    public void Watch(Simulation simulation) => _simulation ??= simulation;

    /// <summary>Usa <paramref name="abilityId"/> nella direzione <paramref name="aim"/>; <c>null</c> se non è in partita.</summary>
    /// <param name="abilityId">L'abilità.</param>
    /// <param name="aim">La direzione della mira.</param>
    /// <param name="from">Da dove parte; senza, da dove si vede il corpo. La pedina di un client si vede in ritardo, e parte dalla sua ultima posizione buona.</param>
    /// <param name="extraReach">La portata in più della mischia, per un client (<c>combat.remoteReachTolerance</c>).</param>
    /// <param name="earlySeconds">Di quanto la richiesta di un client può anticipare la ricarica (<see cref="AbilityService.Use"/>).</param>
    public Result<AbilityUse>? Cast(AbilityId abilityId, AimDirection aim, Vector3? from = null, double extraReach = 0, double earlySeconds = 0)
    {
        var draw = Draw;
        Draw = 1f;
        if (_simulation is null || Caster is null || GetParent() is not Node3D body)
        {
            return null;
        }

        var targeting = _simulation.Content.Abilities.Get(abilityId).Targeting.WithMeleeReach(extraReach);
        var start = from ?? body.GlobalPosition;
        var targets = TargetFinder.Find(body, start, aim, targeting);
        var used = _simulation.Abilities.Use(Caster, abilityId, targets, earlySeconds);
        if (used.IsSuccess && targeting.Projectile is { } projectile)
        {
            // La forma projectile: il bersaglio lo trova il proiettile, in volo, e chi l'ha tirato lo colpisce quando arriva.
            var (simulation, caster) = (_simulation, Caster);
            Shoot(body, start, targeting, projectile, aim, draw, target => simulation.Abilities.Land(caster, abilityId, target));
            Launched++;
            LastDraw = draw;
        }

        return used;
    }

    /// <summary>
    /// Mostra il proiettile di <paramref name="abilityId"/>, se ne ha uno, tirato da qui verso <paramref name="aim"/> con la carica
    /// <paramref name="draw"/>, senza colpire nessuno: sul client, mentre l'ospite decide il colpo.
    /// </summary>
    public void Show(AbilityId abilityId, AimDirection aim, float draw)
    {
        if (_simulation is not null && GetParent() is Node3D body && _simulation.Content.Abilities.Get(abilityId).Targeting is { Projectile: { } projectile } targeting)
        {
            Shoot(body, body.GlobalPosition, targeting, projectile, aim, draw, null);
            Shown++;
            LastDraw = draw;
        }
    }

    private void Shoot(Node3D body, Vector3 start, TargetingDef targeting, ProjectileId projectile, AimDirection aim, float draw, Action<Combatant>? hit)
    {
        var content = _simulation?.Content;
        var team = Caster?.Team ?? CombatTeam.Players;
        var shooter = body is CollisionObject3D solid ? solid.GetRid() : default;
        if (content is not null && body.GetParent() is { } world)
        {
            ProjectileShot.Launch(world, content.Projectiles.Get(projectile), start + (Vector3.Up * (float)targeting.LaunchHeight), aim, draw, shooter, team, hit);
        }
    }
}
