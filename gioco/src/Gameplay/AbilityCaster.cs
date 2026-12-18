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
/// (<see cref="ProjectileShot"/>), e i suoi effetti arrivano con lui. Un'abilità a colpi (SNZ-299, il turbine) parte all'uso col suo tempo
/// (<see cref="Combatant.Pulses"/>): a ogni colpo dovuto, qui, a ogni passo della fisica, si cercano i bersagli della sua forma da dove sta il corpo
/// adesso (<see cref="Origin"/>) e Sanzen.Core applica il colpo (<see cref="AbilityService.Pulse"/>).
/// </para>
/// <para>
/// Il balzo del protettore (SNZ-300, la forma <c>ally</c>) è un'abilità a colpi col colpo all'atterraggio: all'uso si sa dove porta
/// (<see cref="PlanLeap"/>, con <see cref="LeapScout"/>), e all'atterraggio si cerca chi c'è attorno (<see cref="TargetFinder.Around"/>) da dove sta il
/// corpo, o per la pedina di un client dal punto d'arrivo deciso qui: la sua posizione arriva dopo.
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

    /// <summary>
    /// Da dove partono i colpi di un'abilità a colpi (SNZ-299); senza, da dove si vede il corpo. Per la pedina di un client l'ospite ci mette la sua
    /// ultima posizione buona, come per l'uso (<see cref="Cast"/>); <c>null</c> se non ne ha una.
    /// </summary>
    public Func<Vector3?>? Origin { get; set; }

    /// <summary>Quanti colpi di abilità a colpi sono partiti da qui, e su quanti bersagli in tutto (SNZ-299).</summary>
    public (int Pulses, int Hits) Pulsed => (_pulses, _pulseHits);

    private int _pulses;
    private int _pulseHits;

    // La portata in più della mischia per la pedina di un client, dall'ultimo uso: vale anche per i suoi colpi.
    private double _pulseReach;

    // Dove porta l'ultimo balzo deciso qui (SNZ-300), e chi lo misura.
    private Vector3? _landing;
    private LeapScout? _scout;

    private LeapScout? Scout => _scout is not null && IsInstanceValid(_scout) ? _scout : _scout = GetTree().GetFirstNodeInGroup(LeapScout.Group) as LeapScout;

    /// <summary>
    /// Dove porterebbe adesso <paramref name="abilityId"/>, se è un balzo (SNZ-300), mirando verso <paramref name="aim"/> da <paramref name="from"/> (senza,
    /// da dove si vede il corpo); <c>null</c> se non è un balzo, il corpo non è in partita o nella scena non c'è chi guarda attorno.
    /// </summary>
    public LeapPlan? PlanLeap(AbilityId abilityId, AimDirection aim, Vector3? from = null) =>
        _simulation is not null && Caster is not null && GetParent() is Node3D body && _simulation.Content.Abilities.Get(abilityId).Targeting is { IsLeap: true } targeting
        && Scout is { } scout ? scout.Plan(Caster.Id, from ?? body.GlobalPosition, aim.Yaw, targeting) : null;

    /// <summary>Il balzo, se <paramref name="abilityId"/> lo è (SNZ-300): l'abilità coi tempi del volo; <c>null</c> se non lo è o il corpo non è in partita.</summary>
    public AbilityDef? LeapOf(AbilityId abilityId) =>
        _simulation is not null && _simulation.Content.Abilities.TryGet(abilityId, out var ability) && ability.Targeting.IsLeap ? ability : null;

    /// <summary>
    /// La mira dell'ultima abilità mostrata qui senza deciderla (<see cref="Show"/>), come l'ha detta l'ospite: da lei si vede dove arriva il balzo di
    /// un altro (SNZ-374, <see cref="Sanzen.World.AbilityLooks"/>); <c>null</c> finché non se ne mostra una.
    /// </summary>
    public AimDirection? ShownAim { get; private set; }

    /// <summary>Dove porta l'ultimo balzo deciso qui (SNZ-300); <c>null</c> finché non ce n'è uno.</summary>
    public Vector3? Landing => _landing;

    /// <summary>
    /// Per la pedina di un client (SNZ-300): all'atterraggio del balzo, il punto d'arrivo deciso qui, perché chi decide la metta lì finché la sua
    /// posizione non arriva. <c>null</c> per il corpo di questo PC, che è già lì.
    /// </summary>
    public Action<Vector3>? Landed { get; set; }

    /// <summary>Il bersaglio di un'abilità, dal registro; <c>null</c> finché il corpo non è in partita.</summary>
    public TargetingDef? TargetingOf(AbilityId abilityId) => _simulation?.Content.Abilities.Get(abilityId).Targeting;

    /// <summary>Il gesto di un'abilità, dai dati (SNZ-299, <c>gesture</c>); <c>null</c> se non ne ha uno o il corpo non è in partita.</summary>
    public string? GestureOf(AbilityId abilityId) => _simulation is not null && _simulation.Content.Abilities.TryGet(abilityId, out var ability) ? ability.Gesture : null;

    /// <summary>La definizione di <paramref name="abilityId"/>, dal registro (SNZ-302, l'HUD delle abilità); <c>null</c> se non c'è o il corpo non è in partita.</summary>
    public AbilityDef? AbilityOf(AbilityId abilityId) => _simulation is not null && _simulation.Content.Abilities.TryGet(abilityId, out var ability) ? ability : null;

    /// <summary>Se <paramref name="abilityId"/> è una freccia da incoccare (SNZ-301, <c>nocks</c>); falso se non lo è o il corpo non è in partita.</summary>
    public bool NocksOf(AbilityId abilityId) => _simulation is not null && _simulation.Content.Abilities.TryGet(abilityId, out var ability) && ability.Nocks;

    /// <summary>
    /// Perché adesso non si potrebbe usare <paramref name="abilityId"/> (SNZ-301, <see cref="AbilityService.WhyNot"/>: in ricarica, senza stamina…);
    /// <c>null</c> se si può. Fuori partita, <see cref="CombatErrorCodes.AbilityUnknown"/>.
    /// </summary>
    public string? WhyNot(AbilityId abilityId) =>
        _simulation is not null && Caster is not null ? _simulation.Abilities.WhyNot(Caster, abilityId) : CombatErrorCodes.AbilityUnknown;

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
        _pulseReach = extraReach;
        var targets = TargetFinder.Find(body, start, aim, targeting);
        var used = _simulation.Abilities.Use(Caster, abilityId, targets, earlySeconds);
        if (used.IsSuccess && targeting.IsLeap)
        {
            _landing = PlanLeap(abilityId, aim, start)?.Landing is { } landing ? new Vector3(landing.X, landing.Y, landing.Z) : start;
        }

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

    public override void _PhysicsProcess(double delta)
    {
        if (Caster is not { Pulses.HasDue: true } || _simulation is null || GetParent() is not Node3D body)
        {
            return;
        }

        // I colpi dovuti dell'abilità a colpi in corso: li prende solo chi decide (AbilityService.Use), e qui non si alloca niente finché non ce n'è uno.
        while (Caster.Pulses.TryTake(out var abilityId, out var pulse, out var pulses))
        {
            var ability = _simulation.Content.Abilities.Get(abilityId);
            var targeting = ability.Targeting.WithMeleeReach(_pulseReach);
            var start = targeting.IsLeap && Origin is not null && _landing is { } landing ? landing : Origin?.Invoke() ?? body.GlobalPosition;
            if (targeting.IsLeap && Origin is not null)
            {
                Landed?.Invoke(start);
                Caster.MoveTo(Caster.LocationId, new System.Numerics.Vector3(start.X, start.Y, start.Z)); // le regole contano da dove atterra
            }

            var targets = targeting.IsLeap ? TargetFinder.Around(body, start, ability.Reach + _pulseReach)
                : TargetFinder.Find(body, start, new AimDirection(body.GlobalRotation.Y, 0f), targeting);
            var hit = _simulation.Abilities.Pulse(Caster, abilityId, pulse, pulses, targets, new System.Numerics.Vector3(start.X, start.Y, start.Z));
            _pulses++;
            _pulseHits += hit.IsSuccess ? hit.Value.Targets.Count : 0;
        }
    }

    /// <summary>
    /// Mostra il proiettile di <paramref name="abilityId"/>, se ne ha uno, tirato da qui verso <paramref name="aim"/> con la carica
    /// <paramref name="draw"/>, senza colpire nessuno: sul client, mentre l'ospite decide il colpo.
    /// </summary>
    public void Show(AbilityId abilityId, AimDirection aim, float draw)
    {
        ShownAim = aim;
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
