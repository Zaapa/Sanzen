using Sanzen.Core.Common;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Definitions.Effects;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Events;
using Sanzen.Core.Rules.Combat.Effects;

namespace Sanzen.Core.Rules.Combat;

/// <summary>
/// L'uso di un'abilità (ARCHITETTURA §11.3, T-018): la fisica del gioco trova i bersagli secondo la forma,
/// questo servizio applica gli effetti della definizione, nel loro ordine, coi gestori registrati in
/// <c>SimulationBuilder</c>, e fa partire la ricarica. Con la forma <c>self</c> il bersaglio è chi la usa;
/// con le altre i bersagli dati, senza chi la usa e senza i morti. Il codice non conosce le abilità: tutto
/// ciò che le distingue sta in <c>abilita.json</c>.
/// </summary>
/// <param name="abilities">Il registro delle abilità.</param>
/// <param name="handlers">Il gestore di un tipo di effetto, dal suo nome; <c>null</c> se non c'è.</param>
/// <param name="publish">Il bus della simulazione.</param>
public sealed class AbilityService(Registry<AbilityId, AbilityDef> abilities, Func<string, IEffectHandler?> handlers, Action<IDomainEvent> publish)
{
    private readonly Registry<AbilityId, AbilityDef> _abilities = abilities ?? throw new ArgumentNullException(nameof(abilities));
    private readonly Func<string, IEffectHandler?> _handlers = handlers ?? throw new ArgumentNullException(nameof(handlers));
    private readonly Action<IDomainEvent> _publish = publish ?? throw new ArgumentNullException(nameof(publish));

    /// <summary>
    /// <paramref name="caster"/> usa <paramref name="abilityId"/> su <paramref name="targets"/>. Non si usa da
    /// morti (<see cref="CombatErrorCodes.CasterDead"/>) né durante la ricarica
    /// (<see cref="CombatErrorCodes.AbilityNotReady"/>); un'abilità che il registro non ha è un difetto.
    /// L'esito dice su chi si sono applicati gli effetti (anche nessuno: un colpo a vuoto ricarica lo stesso).
    /// </summary>
    public Result<AbilityUse> Use(Combatant caster, AbilityId abilityId, IReadOnlyList<Combatant> targets)
    {
        ArgumentNullException.ThrowIfNull(caster);
        ArgumentNullException.ThrowIfNull(targets);
        var ability = _abilities.Get(abilityId);
        if (caster.Health.IsDead)
        {
            return Refused(CombatErrorCodes.CasterDead, abilityId);
        }

        if (!caster.Abilities.IsReady(abilityId))
        {
            return Refused(CombatErrorCodes.AbilityNotReady, abilityId);
        }

        var steps = ability.Effects.Select(effect => (Effect: effect, Handler: HandlerOf(effect))).ToList();
        IReadOnlyList<Combatant> affected = ability.Targeting.Shape == TargetShape.Self
            ? [caster]
            : [.. targets.Where(target => target != caster && !target.Health.IsDead).Distinct()];

        caster.Abilities.StartCooldown(abilityId, ability.CooldownSeconds);
        foreach (var (effect, handler) in steps)
        {
            foreach (var target in affected)
            {
                handler.Apply(effect, new EffectContext(caster, target, _publish));
            }
        }

        return Result<AbilityUse>.Success(new AbilityUse(abilityId, [.. affected.Select(target => target.Id)]));
    }

    /// <summary>
    /// Un effetto solo, fuori da un'abilità, col suo gestore registrato: lo usano gli oggetti che hanno il loro
    /// valore nella definizione (la cura di una pozione, <see cref="Potions"/>). Su un bersaglio morto non fa niente.
    /// </summary>
    public void ApplyEffect(Combatant caster, Combatant target, EffectDef effect)
    {
        ArgumentNullException.ThrowIfNull(caster);
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(effect);
        if (!target.Health.IsDead)
        {
            HandlerOf(effect).Apply(effect, new EffectContext(caster, target, _publish));
        }
    }

    private IEffectHandler HandlerOf(EffectDef effect) =>
        _handlers(effect.TypeName) ?? throw new InvalidOperationException($"Nessun gestore registrato per l'effetto '{effect.TypeName}'.");

    private static Result<AbilityUse> Refused(string code, AbilityId abilityId) =>
        Result<AbilityUse>.Failure([new Error(code, abilityId.Value)]);
}

/// <summary>Un'abilità usata e su chi si sono applicati i suoi effetti.</summary>
public sealed record AbilityUse(AbilityId AbilityId, IReadOnlyList<Guid> Targets);
