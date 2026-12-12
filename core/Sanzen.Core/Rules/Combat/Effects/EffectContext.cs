using Sanzen.Core.Events;

namespace Sanzen.Core.Rules.Combat.Effects;

/// <summary>Su chi si applica un effetto: chi usa l'abilità, il bersaglio e dove pubblicare ciò che succede.</summary>
/// <param name="Caster">Chi usa l'abilità.</param>
/// <param name="Target">Il bersaglio: con la forma <c>self</c> è chi la usa.</param>
/// <param name="Publish">Il bus della simulazione.</param>
public sealed record EffectContext(Combatant Caster, Combatant Target, Action<IDomainEvent> Publish);
