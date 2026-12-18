using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Definitions.Effects;

namespace Sanzen.Core.Rules.Combat.Effects;

/// <summary>
/// L'effetto <c>burn</c> (SNZ-301): chi è colpito davvero (<see cref="Damage.Afflicts"/>) è in fiamme (<see cref="CombatStatuses.Burn"/>), e ogni colpo
/// della bruciatura vale <see cref="BurnEffectDef.ScalePerTick"/> volte il danno di chi l'ha messo, arrotondato come un colpo: è danno, non controllo, e
/// la riduzione del bersaglio non lo tocca (docs/ABILITA_CLASSE.md §4: al livello 1, 2 al secondo).
/// </summary>
public sealed class BurnEffectHandler : EffectHandler<BurnEffectDef>
{
    protected override void Apply(BurnEffectDef effect, EffectContext context)
    {
        var (caster, target) = (context.Caster, context.Target);
        if (Damage.Afflicts(caster, target))
        {
            var perTick = (int)Math.Round(caster.Stats.Value(StatId.Damage) * effect.ScalePerTick, MidpointRounding.AwayFromZero);
            target.Statuses.Burn(caster, Math.Max(0, perTick), effect.Seconds, effect.TickSeconds, context.Publish);
        }
    }
}
