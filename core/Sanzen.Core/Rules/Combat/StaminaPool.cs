using Sanzen.Core.Data.Definitions;

namespace Sanzen.Core.Rules.Combat;

/// <summary>
/// La stamina di chi combatte (SNZ-246), coi numeri della sua classe (<see cref="StaminaDef"/>): una sola per personaggio, che spendono gli
/// attacchi (<see cref="AbilityService"/>, il costo dell'abilità) e lo scudo (<see cref="ShieldGuard"/>, a ogni colpo parato). Quando arriva a
/// zero è finita (<see cref="IsSpent"/>): non si attacca con un'abilità che costa e lo scudo non si alza, finché non è tornata piena. Un
/// attacco che costa più di quanta ne resta parte lo stesso, e la finisce. Torna di <see cref="StaminaDef.PerSecond"/> al secondo, tranne a
/// scudo alzato. Sta sul <see cref="Combatant"/>: sull'ospite quello che decide, su un client quello che si vede.
/// </summary>
public sealed class StaminaPool
{
    public StaminaPool(StaminaDef definition)
    {
        ArgumentNullException.ThrowIfNull(definition);
        Definition = definition;
        Current = definition.Max;
    }

    public StaminaDef Definition { get; }

    /// <summary>La stamina di adesso, da 0 a <see cref="StaminaDef.Max"/>.</summary>
    public double Current { get; private set; }

    /// <summary>Vero dopo che la stamina è finita, finché non torna piena.</summary>
    public bool IsSpent { get; private set; }

    /// <summary>Spende <paramref name="amount"/> (0 o più); se la finisce, da ora è finita.</summary>
    public void Spend(double amount)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(amount);
        if (amount == 0)
        {
            return;
        }

        Current = Math.Max(0, Current - amount);
        IsSpent |= Current <= 0;
    }

    /// <summary>Torna piena, e non è più finita.</summary>
    public void Refill() => (Current, IsSpent) = (Definition.Max, false);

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
    }
}
