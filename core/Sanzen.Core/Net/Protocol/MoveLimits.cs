using Sanzen.Core.Common;

namespace Sanzen.Core.Net.Protocol;

/// <summary>Fin dove può arrivare chi si muove, per <see cref="MoveAuthority"/>: i numeri sono quelli del movimento, dal file dei dati.</summary>
/// <param name="MaxSpeed">La velocità massima, in metri al secondo: quella di chi corre (SNZ-111).</param>
/// <param name="WalkSpeed">La velocità di chi cammina: di più non si va all'indietro né durante un colpo.</param>
/// <param name="RunMaxDegrees">Fin dove si corre, in gradi da dove guarda il corpo.</param>
/// <param name="StrikeSeconds">Quanto dura un colpo.</param>
/// <param name="CrouchSpeed">La velocità di chi è accovacciato (SNZ-112).</param>
/// <param name="Slide">La scivolata (SNZ-119), in parti di <paramref name="MaxSpeed"/>.</param>
/// <param name="Dash">Il dash (SNZ-113), anche lui in parti di <paramref name="MaxSpeed"/>.</param>
/// <param name="Jump">Il salto (SNZ-118).</param>
/// <param name="GaitAcceleration">Quanto in fretta si passa da un'andatura all'altra.</param>
/// <param name="MaxClimb">Di quanti metri si sale al più per metro fatto in orizzontale.</param>
/// <param name="Gravity">Quanto accelera chi cade.</param>
/// <param name="MaxFallSpeed">La velocità massima di chi cade.</param>
public readonly record struct MoveLimits(float MaxSpeed, float WalkSpeed, float RunMaxDegrees, float StrikeSeconds, float CrouchSpeed, ImpulseShape Slide, ImpulseShape Dash, JumpShape Jump, float GaitAcceleration, float MaxClimb, float Gravity, float MaxFallSpeed)
{
    /// <summary>La forma di uno slancio, o <c>null</c> se quel numero non è di nessuno.</summary>
    public ImpulseShape? ShapeOf(ImpulseKind kind) => kind switch
    {
        ImpulseKind.Slide => Slide,
        ImpulseKind.Dash => Dash,
        _ => null,
    };
}
