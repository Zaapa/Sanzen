using Sanzen.Core.Data.Definitions.Effects;

namespace Sanzen.Core.Rules.Combat.Effects;

/// <summary>La base dei gestori: riceve l'effetto già del suo tipo; un effetto di un altro tipo è un difetto di registrazione.</summary>
public abstract class EffectHandler<TEffect> : IEffectHandler
    where TEffect : EffectDef
{
    public void Apply(EffectDef effect, EffectContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (effect is not TEffect typed)
        {
            throw new ArgumentException($"Il gestore di {typeof(TEffect).Name} ha ricevuto {effect?.GetType().Name ?? "null"}.", nameof(effect));
        }

        Apply(typed, context);
    }

    protected abstract void Apply(TEffect effect, EffectContext context);
}
