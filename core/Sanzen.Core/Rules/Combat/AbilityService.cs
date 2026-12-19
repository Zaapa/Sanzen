using System.Numerics;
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
/// ciò che le distingue sta in <c>abilita.json</c>. Con la forma <c>projectile</c> (SNZ-20) l'uso fa partire la ricarica e basta: gli effetti
/// li porta il proiettile, quando arriva (<see cref="Land"/>). Un'abilità a colpi (SNZ-299, <see cref="AbilityDef.Pulses"/>) all'uso fa partire la ricarica
/// e il suo tempo (<see cref="Combatant.Pulses"/>), e abbassa lo scudo: gli effetti arrivano coi colpi (<see cref="Pulse"/>).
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
    /// morti (<see cref="CombatErrorCodes.CasterDead"/>), barcollando (<see cref="CombatErrorCodes.Staggered"/>, SNZ-190), congelati (<see cref="CombatErrorCodes.Frozen"/>, SNZ-298), con l'attacco
    /// normale mentre gira nel turbine (<see cref="CombatErrorCodes.Spinning"/>, SNZ-299, col margine della rete) né durante la ricarica
    /// (<see cref="CombatErrorCodes.AbilityNotReady"/>); un'abilità di un posto della classe nemmeno senza la stamina che costa o con la stamina finita
    /// (<see cref="CombatErrorCodes.NotEnoughStamina"/>, SNZ-297). Un'abilità che il registro non ha è un difetto. Usata, spende il suo <see cref="AbilityDef.StaminaCost"/>
    /// dalla stamina di chi la usa, se ne ha (SNZ-246); con la stamina finita non spende, e la sua ricarica dura <see cref="StaminaPool.Slowdown"/> volte tanto.
    /// L'esito dice su chi si sono applicati gli effetti (anche nessuno: un colpo a vuoto ricarica lo stesso).
    /// </summary>
    /// <param name="caster">Chi la usa.</param>
    /// <param name="abilityId">L'abilità.</param>
    /// <param name="targets">Chi c'è nella sua forma.</param>
    /// <param name="earlySeconds">
    /// Di quanti secondi si può anticipare la ricarica: 0, tranne che per la richiesta di un client, che la rete può
    /// portare un po' prima. L'anticipo si paga con la ricarica seguente, quindi non si colpisce più spesso. Vale anche per la stamina: finita, ma piena
    /// entro questo tempo, conta come già tornata (<see cref="StaminaPool.Anticipate"/>), perché il client l'ha spesa un ritardo di rete prima.
    /// </param>
    public Result<AbilityUse> Use(Combatant caster, AbilityId abilityId, IReadOnlyList<Combatant> targets, double earlySeconds = 0)
    {
        ArgumentNullException.ThrowIfNull(caster);
        ArgumentNullException.ThrowIfNull(targets);
        var ability = _abilities.Get(abilityId);
        if (WhyNotNow(caster, abilityId, ability, earlySeconds) is { } why)
        {
            return Refused(why, abilityId);
        }

        var steps = ability.Effects.Select(effect => (Effect: effect, Handler: HandlerOf(effect))).ToList();
        IReadOnlyList<Combatant> affected = ability.IsPulsed ? [] // i bersagli arrivano coi colpi: Pulse
            : ability.Targeting.Shape switch
            {
                TargetShape.Self => [caster],
                TargetShape.Projectile => [], // il bersaglio arriva col proiettile: Land
                _ => Living(caster, targets),
            };

        var (cooldown, _) = Pay(caster, ability, earlySeconds);
        caster.StopWarding(); // chi protegge e attacca, o usa un'abilità, smette (SNZ-300)
        caster.Abilities.StartCooldown(abilityId, cooldown + caster.Abilities.RemainingCooldown(abilityId));
        caster.Abilities.MarkUsed(abilityId);
        Spin(caster, ability, decides: true);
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
    /// Il colpo <paramref name="pulse"/> (da 0) di <paramref name="pulses"/> di un'abilità a colpi già usata (SNZ-299, <see cref="Use"/>), preso da
    /// <see cref="AbilityPulses.TryTake"/>: gli effetti che valgono a quel colpo (<see cref="EffectDef.AppliesOn"/>), su chi c'è adesso nella sua forma,
    /// senza chi la usa e senza i morti. <paramref name="from"/> è il centro della forma, da cui parte la spinta. La ricarica e la stamina le ha già
    /// fatte l'uso. Da morti non colpisce: l'esito dice nessun bersaglio. Nel balzo (SNZ-300, la forma <c>ally</c>) il colpo è l'atterraggio, e
    /// <paramref name="from"/> il punto in cui si atterra: gli effetti valgono anche per chi la usa (lo scudo alzato da solo), e ognuno sa chi altro c'è
    /// (<see cref="EffectContext.Among"/>).
    /// </summary>
    public Result<AbilityUse> Pulse(Combatant caster, AbilityId abilityId, int pulse, int pulses, IReadOnlyList<Combatant> targets, Vector3? from = null)
    {
        ArgumentNullException.ThrowIfNull(caster);
        ArgumentNullException.ThrowIfNull(targets);
        var ability = _abilities.Get(abilityId);
        if (caster.Health.IsDead || caster.Health.IsDown)
        {
            return Result<AbilityUse>.Success(new AbilityUse(abilityId, []));
        }

        var affected = Living(caster, targets);
        if (ability.Targeting.IsLeap)
        {
            affected.Insert(0, caster);
        }

        foreach (var effect in ability.Effects)
        {
            if (!effect.AppliesOn(pulse, pulses))
            {
                continue;
            }

            var handler = HandlerOf(effect);
            foreach (var target in affected)
            {
                handler.Apply(effect, new EffectContext(caster, target, _publish) { From = from, Among = affected });
            }
        }

        return Result<AbilityUse>.Success(new AbilityUse(abilityId, [.. affected.Select(target => target.Id)]));
    }

    /// <summary>
    /// Il proiettile di un'abilità già usata (<see cref="Use"/>) ha toccato <paramref name="target"/>: gli effetti dell'abilità, su di lui solo.
    /// Chi lo chiama lo fa una volta per proiettile. Su chi l'ha tirato e su un morto non fa niente (l'esito dice nessun bersaglio); che chi l'ha
    /// tirato sia morto nel frattempo no: la freccia era già partita.
    /// </summary>
    public Result<AbilityUse> Land(Combatant caster, AbilityId abilityId, Combatant target)
    {
        ArgumentNullException.ThrowIfNull(caster);
        ArgumentNullException.ThrowIfNull(target);
        var ability = _abilities.Get(abilityId);
        if (target == caster || target.Health.IsDead)
        {
            return Result<AbilityUse>.Success(new AbilityUse(abilityId, []));
        }

        foreach (var effect in ability.Effects)
        {
            HandlerOf(effect).Apply(effect, new EffectContext(caster, target, _publish));
        }

        return Result<AbilityUse>.Success(new AbilityUse(abilityId, [target.Id]));
    }

    /// <summary>
    /// Sul client: <paramref name="caster"/> comincia a usare un'abilità che deciderà l'ospite. Gli stessi no di
    /// <see cref="Use"/>, e la ricarica e la stamina partono subito, come le vedrà l'ospite; gli effetti no. Un'abilità a colpi (SNZ-299) tiene il suo
    /// tempo e l'andatura, senza colpi. L'esito dice la stamina spesa, da
    /// restituire (<see cref="StaminaPool.Refund"/>) se l'ospite rifiuta.
    /// </summary>
    public Result<AbilityUse> Begin(Combatant caster, AbilityId abilityId)
    {
        ArgumentNullException.ThrowIfNull(caster);
        var ability = _abilities.Get(abilityId);
        if (WhyNotNow(caster, abilityId, ability, 0) is { } why)
        {
            return Refused(why, abilityId);
        }

        var (cooldown, spent) = Pay(caster, ability, 0);
        caster.StopWarding();
        caster.Abilities.StartCooldown(abilityId, cooldown);
        Spin(caster, ability, decides: false);
        return Result<AbilityUse>.Success(new AbilityUse(abilityId, []) { Stamina = spent });
    }

    /// <summary>
    /// Sull'ospite, per la richiesta di un client: se <paramref name="caster"/> ha <paramref name="abilityId"/> (la
    /// classe e il livello) e la può usare adesso. <c>null</c> se sì, se no il codice del perché.
    /// </summary>
    public string? WhyNot(Combatant caster, AbilityId abilityId, double earlySeconds = 0)
    {
        ArgumentNullException.ThrowIfNull(caster);
        return caster.Abilities.Abilities.Contains(abilityId) ? WhyNotNow(caster, abilityId, _abilities.Get(abilityId), earlySeconds) : CombatErrorCodes.AbilityUnknown;
    }

    /// <summary>
    /// Sull'ospite, per la carica del tiro di un client (SNZ-20): i secondi passati dall'ultimo uso di <paramref name="abilityId"/>, e per un tiro
    /// (la forma <c>projectile</c>) dall'ultimo tiro di <paramref name="caster"/> con qualunque freccia (SNZ-301): la freccia speciale e quella normale si
    /// tendono sulla stessa corda. <see cref="double.PositiveInfinity"/> se non ha mai tirato.
    /// </summary>
    public double SinceShot(Combatant caster, AbilityId abilityId)
    {
        ArgumentNullException.ThrowIfNull(caster);
        var since = caster.Abilities.SinceUse(abilityId);
        if (_abilities.Get(abilityId).Targeting.Shape != TargetShape.Projectile)
        {
            return since;
        }

        var known = caster.Abilities.Abilities;
        for (var index = 0; index < known.Count; index++)
        {
            if (_abilities.TryGet(known[index], out var other) && other.Targeting.Shape == TargetShape.Projectile)
            {
                since = Math.Min(since, caster.Abilities.SinceUse(known[index]));
            }
        }

        return since;
    }

    private static string? WhyNotNow(Combatant caster, AbilityId abilityId, AbilityDef ability, double earlySeconds) =>
        caster.Health.IsDead ? CombatErrorCodes.CasterDead
        : caster.Health.IsDown ? CombatErrorCodes.CasterDown
        : caster.IsStaggered ? CombatErrorCodes.Staggered
        : caster.Statuses.IsFrozen ? CombatErrorCodes.Frozen
        : caster.Statuses.DrinkSeconds > earlySeconds ? CombatErrorCodes.Drinking
        : caster.Pulses.SecondsLeft > earlySeconds && ((!ability.IsPulsed && !caster.Abilities.IsSlotted(abilityId)) || caster.Pulses.IsLeaping) ? CombatErrorCodes.Spinning
        : caster.Abilities.RemainingCooldown(abilityId) > earlySeconds ? CombatErrorCodes.AbilityNotReady
        : !Affords(caster, abilityId, ability, earlySeconds) ? CombatErrorCodes.NotEnoughStamina
        : null;

    // Le abilità dei posti della classe non partono senza la stamina che costano, né con la stamina finita (SNZ-297, D4); l'attacco base sì (SNZ-246).
    private static bool Affords(Combatant caster, AbilityId abilityId, AbilityDef ability, double earlySeconds) =>
        ability.StaminaCost <= 0 || caster.Stamina is not { } pool || !caster.Abilities.IsSlotted(abilityId) || pool.Affords(ability.StaminaCost, earlySeconds);

    // La stamina di un attacco che costa (SNZ-246, StaminaPool.Attack): la ricarica, più lunga se è finita, e la spesa, nessuna se è finita.
    private static (double Cooldown, StaminaSpent Spent) Pay(Combatant caster, AbilityDef ability, double earlySeconds)
    {
        if (ability.StaminaCost <= 0 || caster.Stamina is not { } pool)
        {
            return (ability.CooldownSeconds, default);
        }

        var (slowdown, spent) = pool.Attack(ability.StaminaCost, earlySeconds);
        return (ability.CooldownSeconds * slowdown, spent);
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

    /// <summary>Dove si dicono i fatti del combattimento: anche la cura delle pozioni che arriva un po' per volta (SNZ-383).</summary>
    internal Action<IDomainEvent> Publish => _publish;

    private IEffectHandler HandlerOf(EffectDef effect) =>
        _handlers(effect.TypeName) ?? throw new InvalidOperationException($"Nessun gestore registrato per l'effetto '{effect.TypeName}'.");

    private static List<Combatant> Living(Combatant caster, IReadOnlyList<Combatant> targets) =>
        [.. targets.Where(target => target != caster && !target.Health.IsDead).Distinct()];

    // Un'abilità a colpi parte col suo tempo, e lo scudo si abbassa finché dura (SNZ-299).
    private static void Spin(Combatant caster, AbilityDef ability, bool decides)
    {
        if (ability.IsPulsed)
        {
            caster.Pulses.Start(ability, decides);
            caster.Guard?.Hold(false);
        }
    }

    private static Result<AbilityUse> Refused(string code, AbilityId abilityId) =>
        Result<AbilityUse>.Failure([new Error(code, abilityId.Value)]);
}

/// <summary>Un'abilità usata e su chi si sono applicati i suoi effetti.</summary>
public sealed record AbilityUse(AbilityId AbilityId, IReadOnlyList<Guid> Targets)
{
    /// <summary>La stamina che è costata a chi l'ha usata (SNZ-246): sul client, da restituire se l'ospite la rifiuta.</summary>
    public StaminaSpent Stamina { get; init; }
}
