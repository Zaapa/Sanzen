using Sanzen.Core.Data.Definitions;

namespace Sanzen.Core.Rules.Combat;

/// <summary>
/// La stamina di chi combatte (SNZ-246), coi numeri della sua classe (<see cref="StaminaDef"/>): una sola per personaggio, che spendono gli
/// attacchi (<see cref="AbilityService"/>, il costo dell'abilità) e lo scudo (<see cref="ShieldGuard"/>, a ogni colpo parato). Quando arriva a
/// zero è finita (<see cref="IsSpent"/>) finché non è tornata piena: lo scudo non si alza, e si attacca più piano (<see cref="Slowdown"/>, la persona
/// il 17/12: «Più piano, non fermo») senza spenderne. Un attacco che costa più di quanta ne resta parte lo stesso, e la finisce. Torna di <see cref="StaminaDef.PerSecond"/> al secondo, tranne a
/// scudo alzato. Sta sul <see cref="Combatant"/>: sull'ospite quello che decide, su un client quello che si vede.
/// </summary>
public sealed class StaminaPool
{
    public StaminaPool(StaminaDef definition, double spentSlowdown = 1)
    {
        ArgumentNullException.ThrowIfNull(definition);
        ArgumentOutOfRangeException.ThrowIfLessThan(spentSlowdown, 1);
        Definition = definition;
        SpentSlowdown = spentSlowdown;
        Current = definition.Max;
    }

    public StaminaDef Definition { get; }

    /// <summary>Quanto più piano si attacca mentre è finita (<c>combat.spentSlowdown</c>): 1 o più.</summary>
    public double SpentSlowdown { get; }

    /// <summary>Quanto durano adesso la ricarica di un attacco che costa, il ritmo dei colpi tenuti e la carica del tiro: 1 volta, o <see cref="SpentSlowdown"/> se è finita.</summary>
    public double Slowdown => SlowdownWithin(0);

    // Quanta ne mancava all'attacco che l'ha finita, fino all'attacco dopo; null se non l'ha appena finita un attacco.
    private double? _shortfall;

    /// <summary>La stamina di adesso, da 0 a <see cref="StaminaDef.Max"/>.</summary>
    public double Current { get; private set; }

    /// <summary>Vero dopo che la stamina è finita, finché non torna piena.</summary>
    public bool IsSpent { get; private set; }

    /// <summary>Spende <paramref name="amount"/> (0 o più); se la finisce, da ora è finita. L'esito dice quanta ne ha tolta e se l'ha finita.</summary>
    public StaminaSpent Spend(double amount)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(amount);
        if (amount == 0)
        {
            return default;
        }

        var spent = Math.Min(Current, amount);
        var exhausts = !IsSpent && Current - spent <= 0;
        Current -= spent;
        IsSpent |= Current <= 0;
        return new StaminaSpent(spent, exhausts);
    }

    /// <summary>
    /// Un attacco che costa <paramref name="cost"/> (SNZ-246). Il rallentamento è quello di prima dell'attacco: col margine della rete
    /// <paramref name="earlySeconds"/> (sull'ospite, per la richiesta di un client) è quello di <see cref="SlowdownWithin"/>, e prima la stamina
    /// che torna piena entro il margine è già tornata (<see cref="Anticipate"/>). Poi spende il costo, ma non se è finita.
    /// </summary>
    public (double Slowdown, StaminaSpent Spent) Attack(double cost, double earlySeconds = 0)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(cost);
        Anticipate(earlySeconds);
        var slowdown = SlowdownWithin(earlySeconds);
        var shortfall = cost - Current;
        var spent = IsSpent ? default : Spend(cost);
        _shortfall = spent.Exhausted ? shortfall : null;
        return (slowdown, spent);
    }

    /// <summary>
    /// Il rallentamento di adesso, col margine della rete <paramref name="earlySeconds"/>: 1, o <see cref="SpentSlowdown"/> se è finita. Ma se l'ha appena
    /// finita (nessun attacco da allora) e le mancava meno di quanta ne torna in <paramref name="earlySeconds"/>, 1: chi la conta a passi diversi, il
    /// client, può averla vista ancora non finita, e chiedere l'attacco dopo al passo di sempre.
    /// </summary>
    public double SlowdownWithin(double earlySeconds) =>
        IsSpent && !(_shortfall < Definition.PerSecond * earlySeconds) ? SpentSlowdown : 1;

    /// <summary>
    /// Se un'abilità di un posto della classe che costa <paramref name="cost"/> può partire (SNZ-297): la stamina non è finita e ne basta per il costo.
    /// Col margine della rete <paramref name="earlySeconds"/> (sull'ospite, per la richiesta di un client) conta anche quella che torna nel frattempo, come
    /// per <see cref="Anticipate"/>. Non cambia niente.
    /// </summary>
    public bool Affords(double cost, double earlySeconds = 0)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(cost);
        ArgumentOutOfRangeException.ThrowIfNegative(earlySeconds);
        var within = Current + (Definition.PerSecond * earlySeconds);
        return (!IsSpent || within >= Definition.Max) && within >= cost;
    }

    /// <summary>Restituisce ciò che <paramref name="spent"/> aveva tolto.</summary>
    public void Refund(StaminaSpent spent)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(spent.Amount);
        Current = Math.Min(Definition.Max, Current + spent.Amount);
        IsSpent &= !spent.Exhausted || Current <= 0;
        _shortfall = IsSpent ? _shortfall : null;
    }

    /// <summary>Sull'ospite, per la richiesta di un client: se è finita ma torna piena entro <paramref name="earlySeconds"/>, è già tornata.</summary>
    public void Anticipate(double earlySeconds)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(earlySeconds);
        if (IsSpent && Current + (Definition.PerSecond * earlySeconds) >= Definition.Max)
        {
            Refill();
        }
    }

    /// <summary>Torna piena, e non è più finita.</summary>
    public void Refill() => (Current, IsSpent, _shortfall) = (Definition.Max, false, null);

    /// <summary>Passano <paramref name="seconds"/> secondi: se <paramref name="recovers"/>, la stamina torna; piena, non è più finita.</summary>
    public void Tick(double seconds, bool recovers = true)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(seconds);
        if (!recovers)
        {
            return;
        }

        Current = Math.Min(Definition.Max, Current + (Definition.PerSecond * seconds));
        IsSpent &= Current < Definition.Max;
        _shortfall = IsSpent ? _shortfall : null;
    }
}

/// <summary>Ciò che una spesa ha tolto alla stamina (<see cref="StaminaPool.Spend"/>): quanta, e se l'ha finita. Serve a restituirla.</summary>
public readonly record struct StaminaSpent(double Amount, bool Exhausted);
