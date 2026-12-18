using System.Numerics;
using Sanzen.Core.Events;

namespace Sanzen.Core.Rules.Combat.Effects;

/// <summary>Su chi si applica un effetto: chi usa l'abilità, il bersaglio e dove pubblicare ciò che succede.</summary>
/// <param name="Caster">Chi usa l'abilità.</param>
/// <param name="Target">Il bersaglio: con la forma <c>self</c> è chi la usa.</param>
/// <param name="Publish">Il bus della simulazione.</param>
public sealed record EffectContext(Combatant Caster, Combatant Target, Action<IDomainEvent> Publish)
{
    /// <summary>Da dove parte il colpo, se lo dice chi ha trovato i bersagli (SNZ-299: il centro del cerchio); <c>null</c> se non lo dice.</summary>
    public Vector3? From { get; init; }

    /// <summary>Tutti quelli su cui si applica, con <see cref="Target"/> (SNZ-300: la protezione sceglie fra loro il compagno più vicino); vuoto se non lo dice.</summary>
    public IReadOnlyList<Combatant> Among { get; init; } = [];
}
