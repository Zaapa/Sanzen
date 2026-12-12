using System.Numerics;

namespace Sanzen.Core.Models;

/// <summary>
/// Quanto un osso può girare rispetto alla posa di riposo, in gradi (ARCHITETTURA §7.4, punti 5 e 6): di più e le
/// giunture si schiacciano o fra due pezzi rigidi si vede il vuoto. Vale per le animazioni e per la miscela in gioco.
/// </summary>
public static class BendLimits
{
    public const float Joint = 90f;

    private static readonly Dictionary<string, float> Tighter = new(StringComparer.Ordinal)
    {
        ["torso"] = 15f,
        ["head"] = 30f,
        ["hand_l"] = 60f,
        ["hand_r"] = 60f,
    };

    /// <summary>Il limite dell'osso <paramref name="name"/>. Non vale per una radice, che non si piega su niente.</summary>
    public static float Of(string name) => Tighter.GetValueOrDefault(name, Joint);

    /// <summary>L'angolo di una rotazione, da 0 a 180 gradi.</summary>
    public static float Angle(Quaternion rotation) =>
        float.RadiansToDegrees(2f * MathF.Atan2(new Vector3(rotation.X, rotation.Y, rotation.Z).Length(), MathF.Abs(rotation.W)));

    /// <summary>La stessa rotazione, fermata a <paramref name="degrees"/>.</summary>
    public static Quaternion Clamp(Quaternion rotation, float degrees)
    {
        var angle = Angle(rotation);
        return angle <= degrees ? rotation : Quaternion.Slerp(Quaternion.Identity, rotation, degrees / angle);
    }
}
