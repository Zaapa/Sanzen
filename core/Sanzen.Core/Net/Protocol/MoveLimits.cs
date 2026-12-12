namespace Sanzen.Core.Net.Protocol;

/// <summary>Fin dove può arrivare chi si muove, per <see cref="MoveAuthority"/>: i numeri sono quelli del movimento, dal file dei dati.</summary>
/// <param name="MaxSpeed">La velocità massima di chi cammina, in metri al secondo.</param>
/// <param name="MaxClimb">Di quanti metri si sale al più per metro fatto in orizzontale.</param>
/// <param name="Gravity">Quanto accelera chi cade.</param>
/// <param name="MaxFallSpeed">La velocità massima di chi cade.</param>
public readonly record struct MoveLimits(float MaxSpeed, float MaxClimb, float Gravity, float MaxFallSpeed);
