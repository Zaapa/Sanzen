namespace Sanzen.Core.Net.Protocol;

/// <summary>Fin dove può arrivare chi si muove, per <see cref="MoveAuthority"/>: i numeri sono quelli del movimento, dal file dei dati.</summary>
/// <param name="MaxSpeed">La velocità massima, in metri al secondo: quella di chi corre (SNZ-111).</param>
/// <param name="WalkSpeed">La velocità di chi cammina: di più non si va all'indietro né durante un colpo.</param>
/// <param name="RunMaxDegrees">Fin dove si corre, in gradi da dove guarda il corpo.</param>
/// <param name="StrikeSeconds">Quanto dura un colpo.</param>
/// <param name="CrouchSpeed">La velocità di chi è accovacciato (SNZ-112).</param>
/// <param name="GaitAcceleration">Quanto in fretta si passa da un'andatura all'altra.</param>
/// <param name="MaxClimb">Di quanti metri si sale al più per metro fatto in orizzontale.</param>
/// <param name="Gravity">Quanto accelera chi cade.</param>
/// <param name="MaxFallSpeed">La velocità massima di chi cade.</param>
public readonly record struct MoveLimits(float MaxSpeed, float WalkSpeed, float RunMaxDegrees, float StrikeSeconds, float CrouchSpeed, float GaitAcceleration, float MaxClimb, float Gravity, float MaxFallSpeed);
