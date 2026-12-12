using Sanzen.Core.Data.Definitions.Effects;

namespace Sanzen.Core.Rules.Combat.Effects;

/// <summary>L'effetto <c>heal</c> (T-018): il bersaglio riprende i punti dell'effetto, fino alla sua vita massima.</summary>
public sealed class HealEffectHandler : EffectHandler<HealEffectDef>
{
    protected override void Apply(HealEffectDef effect, EffectContext context) => context.Target.Health.Restore(effect.Amount);
}
