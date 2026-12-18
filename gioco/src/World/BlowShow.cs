using System;
using System.Collections.Generic;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Common;
using Sanzen.Core.Data.Parameters;
using Sanzen.Core.Events;
using Sanzen.Gameplay;
using CoreVector3 = System.Numerics.Vector3;

namespace Sanzen.World;

/// <summary>
/// Quando un colpo si vede arrivare (ARCHITETTURA §7.4 «Il colpo con l'arma»). Chi decide l'ha già deciso al clic, e la vita è già quella: qui aspetta
/// solo ciò che si vede, finché la lama di chi ha colpito non arriva (<see cref="Core.Models.CharacterMotion.SecondsToContact"/>). Allora partono i segni
/// sul colpito (<see cref="GameEvents.BlowLanded"/>), le schegge, la fermata della posa di chi colpisce e di chi è colpito, e per il giocatore di questo
/// PC un piccolo colpo di camera. Un colpo che non è di spada si vede subito. Un colpo parato dallo scudo (SNZ-190) fa, quando arriva, il gesto dello
/// scudo di chi l'ha parato. È solo aspetto: ogni PC fa il suo, senza messaggi.
/// </summary>
public partial class BlowShow : Node
{
    public const string NodeName = "BlowShow";

    // Dopo chi mette la posa sulle ossa, prima degli effetti.
    private const int AfterTheAnimation = 105;

    // Il danno e il gesto di un altro giocatore sono due messaggi: per quanto si aspetta il secondo.
    private const double GestureSeconds = 0.06;

    // Oltre, il gesto è stato interrotto: i segni si vedono e basta.
    private const double MostSeconds = 0.5;

    // Dove la lama tocca chi è colpito, in metri: quanto davanti al suo mezzo, e fra che altezze.
    private const float Surface = 0.4f;
    private const float Lowest = 0.5f;
    private const float Highest = 1.4f;

    private readonly List<Coming> _coming = [];
    private GameEvents? _events;

    public required CombatParameters Parameters { get; init; }

    /// <summary>Il personaggio che si vede di un combattente; <c>null</c> se non è un giocatore che c'è.</summary>
    public required Func<Guid, CharacterAnimator?> BodyOf { get; init; }

    /// <summary>Dov'è un combattente, ai suoi piedi.</summary>
    public required Func<Guid, CoreVector3?> PlaceOf { get; init; }

    /// <summary>Il personaggio di questo PC, e la sua camera.</summary>
    public required Guid Own { get; init; }

    public required ThirdPersonCamera Camera { get; init; }

    /// <summary>Da ora i colpi di <paramref name="events"/> si vedono quando arrivano.</summary>
    public void Bind(GameEvents events)
    {
        ArgumentNullException.ThrowIfNull(events);
        _events = events;
        (events.HoldBlow, events.IsBlowComing) = (Hold, IsComing);
        events.BlowLanded += OnLanded;
        ProcessPriority = AfterTheAnimation;
    }

    public override void _ExitTree()
    {
        if (_events is not null)
        {
            (_events.HoldBlow, _events.IsBlowComing) = (null, null);
            _events.BlowLanded -= OnLanded;
        }

        _coming.Clear();
    }

    public override void _Process(double delta)
    {
        for (var index = 0; index < _coming.Count; index++)
        {
            var coming = _coming[index];
            var body = BodyOf(coming.Damaged.SourceId);
            var motion = body?.Motion;
            var left = motion?.SecondsToContact;
            coming.Waited += delta;
            _coming[index] = coming;
            if (motion is not null && coming.Waited < MostSeconds && (left > 0f || (!motion.IsAttacking && coming.Waited < GestureSeconds)))
            {
                continue;
            }

            _coming.RemoveAt(index--);
            if (left is not null)
            {
                Land(coming.Damaged, body!, motion!.IsHeavyHit);
            }

            _events?.Land(coming.Damaged);
        }
    }

    private bool Hold(CombatantDamaged damaged)
    {
        // La bruciatura (SNZ-298) e il colpo preso da chi protegge non aspettano la lama di nessuno: si vedono subito, senza fermare le pose.
        if (damaged.SourceId == damaged.TargetId || damaged.Burn || damaged.Guard == GuardOutcome.Covered || BodyOf(damaged.SourceId)?.Motion is null)
        {
            return false;
        }

        _coming.Add(new Coming { Damaged = damaged });
        return true;
    }

    private void OnLanded(CombatantDamaged damaged) => BodyOf(damaged.TargetId)?.ShowGuard(damaged.Guard);

    private bool IsComing(Guid target)
    {
        foreach (var coming in _coming)
        {
            if (coming.Damaged.TargetId == target)
            {
                return true;
            }
        }

        return false;
    }

    private void Land(CombatantDamaged damaged, CharacterAnimator body, bool isHeavy)
    {
        var seconds = (float)(isHeavy ? Parameters.HeavyHitStopSeconds : Parameters.HitStopSeconds);
        body.Motion!.HoldHit(seconds);
        BodyOf(damaged.TargetId)?.Freeze(seconds);
        if (PlaceOf(damaged.TargetId) is { } place && body.GetNodeOrNull<StrikeEffects>($"../{StrikeEffects.NodeName}") is { } effects)
        {
            var (from, to) = (body.GetNode<Node3D>(body.BodyPath).GlobalPosition, new Vector3(place.X, place.Y, place.Z));
            var towards = new Vector3(from.X - to.X, 0f, from.Z - to.Z).Normalized();
            effects.Splinter(to + (towards * Surface) + (Vector3.Up * Mathf.Clamp(effects.TipHeight - to.Y, Lowest, Highest)), isHeavy);
        }

        if (damaged.SourceId == Own)
        {
            Camera.Kick((float)Parameters.HitCameraDegrees * (isHeavy ? 1.5f : 1f));
        }
    }

    private struct Coming
    {
        public CombatantDamaged Damaged;
        public double Waited;
    }
}
