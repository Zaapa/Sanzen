using Sanzen.Core.Data.Definitions.Effects;
using Sanzen.Core.Events;

namespace Sanzen.Core.Rules.Combat.Effects;

/// <summary>
/// L'effetto <c>knockback</c> (SNZ-299): dice che il bersaglio è spinto via (<see cref="CombatantKnockedBack"/>), lontano da dove è partito il colpo
/// (<see cref="EffectContext.From"/>, o chi l'ha usato). Non i compagni (D-37), non chi schiva o è già morto, non chi non si rompe: lo muove chi muove
/// il suo corpo.
/// </summary>
public sealed class KnockbackEffectHandler : EffectHandler<KnockbackEffectDef>
{
    protected override void Apply(KnockbackEffectDef effect, EffectContext context)
    {
        var target = context.Target;
        if (!Damage.CanHurt(context.Caster, target) || target.Health.IsDead || target.DodgeSecondsLeft > 0 || target.IsUnbreakable)
        {
            return;
        }

        // Chi resiste alla spinta (SNZ-40, statusResist.push: il boss) fa meno strada, nello stesso tempo; chi resiste del tutto non si sposta.
        var metres = effect.Metres * (1 - target.StatusResist.Push);
        if (metres <= 0)
        {
            return;
        }

        context.Publish(new CombatantKnockedBack(target.Id, context.Caster.Id, metres, effect.Seconds, context.From ?? context.Caster.Position));
    }
}
