using System.Numerics;
using Sanzen.Core.Data.Definitions.Effects;

namespace Sanzen.Core.Rules.Combat.Effects;

/// <summary>
/// L'effetto <c>guard_ally</c> (SNZ-300): su chi l'ha usato mette la protezione sua (<see cref="Combatant.IsWarding"/>: lo scudo alzato da solo); sul
/// compagno più vicino al punto (<see cref="EffectContext.From"/>) fra quelli su cui si applica (<see cref="EffectContext.Among"/>), vivo, della stessa
/// parte ed entro la distanza, la protezione di chi l'ha usato. Gli altri non cambiano. Senza un compagno vicino (D2) protegge solo sé.
/// </summary>
public sealed class GuardAllyEffectHandler : EffectHandler<GuardAllyEffectDef>
{
    protected override void Apply(GuardAllyEffectDef effect, EffectContext context)
    {
        var (caster, target) = (context.Caster, context.Target);
        if (target == caster)
        {
            caster.Statuses.Shelter(caster, effect.Seconds);
            return;
        }

        var from = context.From ?? caster.Position;
        if (Nearest(caster, from, effect.KeepMetres, context.Among) == target)
        {
            target.Statuses.Shelter(caster, effect.Seconds, effect.KeepMetres);
        }
    }

    // Il compagno vivo più vicino al punto, entro la distanza; a parità il primo. null se nessuno.
    private static Combatant? Nearest(Combatant caster, Vector3 from, double keep, IReadOnlyList<Combatant> among)
    {
        Combatant? nearest = null;
        var best = keep;
        for (var index = 0; index < among.Count; index++)
        {
            var other = among[index];
            var (x, z) = (other.Position.X - from.X, other.Position.Z - from.Z);
            var distance = Math.Sqrt((x * x) + (z * z));
            if (other != caster && other.Team == caster.Team && !other.Health.IsDead && (distance < best || (nearest is null && distance <= best)))
            {
                (nearest, best) = (other, distance);
            }
        }

        return nearest;
    }
}
