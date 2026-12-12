using Sanzen.Core.Data.Definitions.Effects;
using Sanzen.Core.Rules.Stats;

namespace Sanzen.Core.Rules.Combat.Effects;

/// <summary>L'effetto <c>modifier</c> (T-018): un modificatore a tempo fra gli effetti attivi del bersaglio.</summary>
public sealed class ModifierEffectHandler : EffectHandler<ModifierEffectDef>
{
    protected override void Apply(ModifierEffectDef effect, EffectContext context) =>
        context.Target.Effects.Apply(new StatModifier(effect.Stat, effect.Kind, effect.Value, ModifierSources.Effect), effect.DurationSeconds);
}
