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

    public const string BowPrefix = "bow_";

    private static readonly Dictionary<string, float> Bow = new(StringComparer.Ordinal)
    {
        ["upper_arm_l"] = 150f,
        ["upper_arm_r"] = 150f,
        ["forearm_l"] = 150f,
        ["forearm_r"] = 150f,
        ["head"] = 60f,
        ["torso"] = 30f,
    };

    /// <summary>Il limite dell'osso <paramref name="name"/>. Non vale per una radice, che non si piega su niente.</summary>
    public static float Of(string name) => Tighter.GetValueOrDefault(name, Joint);

    /// <summary>
    /// Il limite dell'osso <paramref name="name"/> in un'animazione: le clip che cominciano con <c>bow_</c> (il tiro con
    /// l'arco, SNZ-163) hanno gomito e spalla a 150°, testa a 60° e busto a 30°; le altre, quello di <see cref="Of(string)"/>.
    /// </summary>
    public static float Of(string name, string clip) =>
        clip.StartsWith(BowPrefix, StringComparison.Ordinal) ? Bow.GetValueOrDefault(name, Of(name)) : Of(name);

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
