using System.Numerics;

namespace Sanzen.Core.Rules.Characters;

/// <summary>
/// La mira (T-067, ARCHITETTURA §7.6): dal punto sotto il mirino, che trova la fisica del gioco, alla direzione di
/// chi colpisce. La camera sta di lato: colpire lungo la sua direzione passerebbe accanto a un bersaglio vicino.
/// </summary>
public static class Aim
{
    /// <summary>
    /// La direzione da <paramref name="origin"/> (da dove parte il colpo) a <paramref name="point"/>. Se in
    /// orizzontale il punto è a meno di <paramref name="minDistance"/> metri, quella della camera: così vicino il
    /// punto gira attorno al personaggio e non dice più dove si guarda.
    /// </summary>
    public static AimDirection Towards(Vector3 origin, Vector3 point, AimDirection camera, float minDistance)
    {
        var offset = point - origin;
        var flat = new Vector2(offset.X, offset.Z);
        var distance = flat.Length();
        return distance < minDistance
            ? camera
            : new AimDirection(Facing.YawOf(flat, camera.Yaw), MathF.Atan2(offset.Y, distance));
    }
}
