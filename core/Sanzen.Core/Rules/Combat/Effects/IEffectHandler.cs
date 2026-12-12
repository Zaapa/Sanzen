using Sanzen.Core.Data.Definitions.Effects;

namespace Sanzen.Core.Rules.Combat.Effects;

/// <summary>
/// Il gestore di un tipo di effetto (ARCHITETTURA §11.3), registrato in <c>SimulationBuilder</c> col nome del
/// tipo (<see cref="EffectDef.TypeName"/>): applica l'effetto a un bersaglio.
/// </summary>
public interface IEffectHandler
{
    void Apply(EffectDef effect, EffectContext context);
}
