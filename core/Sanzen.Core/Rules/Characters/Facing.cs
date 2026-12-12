using System.Numerics;

namespace Sanzen.Core.Rules.Characters;

/// <summary>
/// Dove guarda il personaggio (T-004), come imbardata in radianti attorno all'asse verticale:
/// a 0 guarda verso -Z, come i nodi di Godot. Senza direzione tiene quella che ha.
/// </summary>
public static class Facing
{
    /// <summary>L'imbardata che guarda lungo <paramref name="direction"/> (sul piano X-Z del mondo).</summary>
    public static float YawOf(Vector2 direction, float current)
    {
        if (direction == Vector2.Zero)
        {
            return current;
        }

        return MathF.Atan2(-direction.X, -direction.Y);
    }
}
