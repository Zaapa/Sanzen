using System.Numerics;

namespace Sanzen.Core.Models;

/// <summary>Un pezzo di ciò che si rompe, o un cubetto della sua polvere (SNZ-244): dove sta, a quanto va, il suo pavimento e il tempo che gli resta.</summary>
public struct Shard
{
    /// <summary>Dove sta, in metri del mondo.</summary>
    public Vector3 At;

    /// <summary>A quanto va, in metri al secondo.</summary>
    public Vector3 Velocity;

    /// <summary>L'altezza sotto cui non va: il pavimento di dove stava l'oggetto, più metà del pezzo.</summary>
    public float Floor;

    /// <summary>Quanti secondi gli restano.</summary>
    public float Left;

    /// <summary>Se ha smesso di rimbalzare e sta sul pavimento.</summary>
    public bool OnFloor;
}

/// <summary>
/// Come volano i pezzi (SNZ-244): <paramref name="Gravity"/> in m/s² verso il basso (negativa, la polvere sale); <paramref name="Bounce"/> la parte
/// della velocità che resta dopo un rimbalzo; <paramref name="Friction"/> di quanto rallenta sul pavimento, in m/s²; <paramref name="Drag"/> la
/// parte di velocità che l'aria toglie ogni secondo; sotto <paramref name="Settle"/> m/s un rimbalzo non c'è più, e il pezzo si posa.
/// </summary>
public readonly record struct ShardRules(float Gravity, float Bounce, float Friction, float Drag, float Settle);

/// <summary>
/// Il volo di un pezzo, un passo alla volta (SNZ-244): cade, rimbalza sul suo pavimento perdendo forza, si posa e scivola fino a fermarsi.
/// Solo aspetto: ogni PC fa volare i suoi, e non creano memoria.
/// </summary>
public static class ShardFlight
{
    /// <summary>Il pezzo dopo <paramref name="seconds"/> secondi; falso se il suo tempo è finito, e allora non si vede più.</summary>
    public static bool Step(ref Shard shard, float seconds, in ShardRules rules)
    {
        shard.Left -= seconds;
        if (shard.Left <= 0f)
        {
            return false;
        }

        if (rules.Drag > 0f)
        {
            shard.Velocity *= MathF.Max(0f, 1f - (rules.Drag * seconds));
        }

        if (shard.OnFloor)
        {
            var flat = new Vector2(shard.Velocity.X, shard.Velocity.Z);
            var speed = flat.Length();
            var slower = MathF.Max(0f, speed - (rules.Friction * seconds));
            flat = slower > 0f ? flat * (slower / speed) : Vector2.Zero;
            shard.Velocity = new Vector3(flat.X, 0f, flat.Y);
            shard.At += shard.Velocity * seconds;
            return true;
        }

        shard.Velocity.Y -= rules.Gravity * seconds;
        shard.At += shard.Velocity * seconds;
        if (shard.At.Y <= shard.Floor && shard.Velocity.Y < 0f)
        {
            shard.At.Y = shard.Floor;
            var up = -shard.Velocity.Y * rules.Bounce;
            shard.Velocity.Y = up;
            if (up < rules.Settle)
            {
                shard.Velocity.Y = 0f;
                shard.OnFloor = true;
            }
        }

        return true;
    }
}
