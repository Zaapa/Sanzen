using System.Numerics;

namespace Sanzen.Core.Rules.Characters;

/// <summary>
/// Dove guarda il personaggio (T-004), come imbardata in radianti attorno all'asse verticale:
/// a 0 guarda verso -Z, come i nodi di Godot. Con il mouse guarda verso il puntatore; col
/// controller verso la levetta destra e, se è a riposo, verso dove cammina. Senza direzione
/// tiene quella che ha.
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

    /// <summary>L'imbardata che guarda dalla posizione del personaggio al punto del puntatore sul suo piano.</summary>
    public static float TowardsPoint(Vector2 position, Vector2 target, float current) =>
        YawOf(target - position, current);

    /// <summary>
    /// Col controller: la levetta destra (<paramref name="aim"/>, in coordinate dello schermo) se
    /// non è a riposo, se no la direzione del movimento (<paramref name="move"/>, anch'essa dello
    /// schermo). La zona morta delle levette l'ha già tolta la lettura dell'input.
    /// </summary>
    public static float ForGamepad(Vector2 aim, Vector2 move, float cameraYaw, float current)
    {
        var screen = aim != Vector2.Zero ? aim : move;
        return YawOf(Movement.ScreenToWorld(screen, cameraYaw), current);
    }
}
