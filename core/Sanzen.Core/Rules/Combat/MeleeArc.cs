using System.Numerics;

namespace Sanzen.Core.Rules.Combat;

/// <summary>
/// La forma <c>melee_arc</c> sul piano del terreno (T-018): chi sta nell'arco davanti a chi colpisce, nella
/// direzione dello sguardo. La portata la controlla la fisica del gioco, che trova chi è vicino
/// (<c>gioco/src/Gameplay/Targeting</c>); qui solo l'angolo. Lo sguardo segue la convenzione di
/// <c>Facing</c>: con l'angolo 0 si guarda verso −Z.
/// </summary>
public static class MeleeArc
{
    // Chi è quasi sopra a chi colpisce è dentro l'arco, in qualunque direzione.
    private const float Overlap = 1e-4f;

    /// <summary>La direzione dello sguardo con l'angolo <paramref name="yaw"/> (radianti), sul piano X–Z.</summary>
    public static Vector2 Forward(float yaw) => new(-MathF.Sin(yaw), -MathF.Cos(yaw));

    /// <summary>Se <paramref name="point"/> sta nell'arco di <paramref name="arcDegrees"/> gradi davanti a <paramref name="origin"/>.</summary>
    public static bool IsWithinArc(Vector2 origin, float yaw, Vector2 point, double arcDegrees)
    {
        var offset = point - origin;
        if (offset.Length() < Overlap)
        {
            return true;
        }

        var cosine = Math.Clamp(Vector2.Dot(Vector2.Normalize(offset), Forward(yaw)), -1f, 1f);
        var degrees = Math.Acos(cosine) * 180 / Math.PI;
        return degrees <= (arcDegrees / 2) + 1e-6;
    }
}
