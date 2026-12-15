using System.Numerics;
using Sanzen.Core.Data.Definitions;

namespace Sanzen.Core.Rules.Combat;

/// <summary>
/// Dove sta e dove va un proiettile (SNZ-20, <see cref="ProjectileDef"/>): parte verso la mira, con la velocità che dà la carica, e cade per il suo
/// peso; il passo dice dove arriva, e che cosa tocca lo trova la fisica del gioco. Quando tocca qualcosa, <see cref="Impact"/> dice che cosa fa.
/// Metri, secondi; in alto è +Y e la mira a imbardata 0 guarda verso −Z, come in <c>Rules.Characters.Facing</c>.
/// </summary>
public static class ProjectileFlight
{
    /// <summary>La velocità alla partenza, dalla carica (da 0 a 1; fuori si ferma agli estremi).</summary>
    public static double Speed(ProjectileDef projectile, double charge)
    {
        ArgumentNullException.ThrowIfNull(projectile);
        var share = double.IsNaN(charge) ? 0 : Math.Clamp(charge, 0, 1);
        return projectile.MinSpeed + ((projectile.MaxSpeed - projectile.MinSpeed) * share);
    }

    /// <summary>La direzione della mira, lunga 1, dall'imbardata e dall'inclinazione (positiva verso l'alto), in radianti.</summary>
    public static Vector3 Direction(float yaw, float pitch)
    {
        var (sinYaw, cosYaw) = MathF.SinCos(yaw);
        var (sinPitch, cosPitch) = MathF.SinCos(pitch);
        return new Vector3(-sinYaw * cosPitch, sinPitch, -cosYaw * cosPitch);
    }

    /// <summary>Come parte da <paramref name="from"/> un proiettile tirato verso la mira (<paramref name="yaw"/>, <paramref name="pitch"/>) con la carica <paramref name="charge"/>.</summary>
    public static ProjectileMotion Launch(ProjectileDef projectile, Vector3 from, float yaw, float pitch, double charge) =>
        new(from, Direction(yaw, pitch) * (float)Speed(projectile, charge));

    /// <summary>Dove sta, e come va, dopo <paramref name="seconds"/> secondi di volo libero: la formula esatta, uguale per ogni passo.</summary>
    public static ProjectileMotion Advance(ProjectileMotion motion, double gravity, double seconds)
    {
        var time = (float)seconds;
        var fall = new Vector3(0f, -(float)gravity, 0f);
        return new ProjectileMotion(motion.Position + (motion.Velocity * time) + (fall * (time * time / 2f)), motion.Velocity + (fall * time));
    }

    /// <summary>
    /// Che cosa fa quando tocca qualcosa che va, lì, verso <paramref name="normal"/> (zero se non si sa, come quando parte già dentro un
    /// muro): si pianta o sparisce fermo; rimbalza a specchio, con la parte di velocità che tiene, e se così va più piano della sua
    /// <see cref="ProjectileDef.RestSpeed"/> si ferma lì (la velocità è zero).
    /// </summary>
    public static ProjectileLanding Impact(ProjectileDef projectile, Vector3 velocity, Vector3 normal)
    {
        ArgumentNullException.ThrowIfNull(projectile);
        if (projectile.Impact != ProjectileImpact.Bounce)
        {
            return new ProjectileLanding(projectile.Impact, Vector3.Zero);
        }

        var mirrored = (normal == Vector3.Zero ? -velocity : Vector3.Reflect(velocity, Vector3.Normalize(normal))) * (float)projectile.Bounciness;
        return new ProjectileLanding(ProjectileImpact.Bounce, mirrored.Length() < projectile.RestSpeed ? Vector3.Zero : mirrored);
    }
}

/// <summary>Dove sta un proiettile e la sua velocità, in m/s.</summary>
public readonly record struct ProjectileMotion(Vector3 Position, Vector3 Velocity);

/// <summary>Che cosa fa un proiettile che ha toccato qualcosa, e con che velocità riparte (zero se si ferma).</summary>
public readonly record struct ProjectileLanding(ProjectileImpact Kind, Vector3 Velocity);
