namespace Sanzen.Core.Rules.Characters;

/// <summary>
/// Una direzione della mira (ARCHITETTURA §7.6), in radianti: l'imbardata come in <see cref="Facing"/> (a 0 verso
/// −Z) e l'inclinazione (positiva verso l'alto). In mischia conta solo l'imbardata, a distanza tutte e due.
/// </summary>
public readonly record struct AimDirection(float Yaw, float Pitch);
