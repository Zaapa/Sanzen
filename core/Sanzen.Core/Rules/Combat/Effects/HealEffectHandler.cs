using Sanzen.Core.Data.Definitions.Effects;
using Sanzen.Core.Events;

namespace Sanzen.Core.Rules.Combat.Effects;

/// <summary>
/// L'effetto <c>heal</c> (T-018): il bersaglio riprende i punti dell'effetto, fino alla sua vita massima. I punti resi davvero si pubblicano
/// (<see cref="CombatantHealed"/>, SNZ-225); se non ne rende nessuno, niente.
/// </summary>
public sealed class HealEffectHandler : EffectHandler<HealEffectDef>
{
    protected override void Apply(HealEffectDef effect, EffectContext context)
    {
        var restored = context.Target.Health.Restore(effect.Amount);
        if (restored > 0)
        {
            context.Publish(new CombatantHealed(context.Target.Id, restored, context.Target.Health.Current));
        }
    }
}
