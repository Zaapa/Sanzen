using Sanzen.Core.Data.Definitions.Effects;

namespace Sanzen.Core.Rules.Combat.Effects;

/// <summary>
/// L'effetto <c>damage</c> (T-018): un colpo con le regole di <see cref="Damage"/>; un compagno non si ferisce (D-37). Il primo colpo dopo una parata
/// perfetta è un contrattacco, col moltiplicatore della classe di chi ha parato (SNZ-190, <see cref="Combatant.RiposteSecondsLeft"/>).
/// </summary>
public sealed class DamageEffectHandler : EffectHandler<DamageEffectDef>
{
    protected override void Apply(DamageEffectDef effect, EffectContext context)
    {
        if (!Damage.CanHurt(context.Caster, context.Target))
        {
            return;
        }

        Damage.Deal(context.Caster, context.Target, Damage.Amount(context.Caster, context.Target, effect.Scale * context.Caster.TakeRiposte()), context.Publish);
    }
}
