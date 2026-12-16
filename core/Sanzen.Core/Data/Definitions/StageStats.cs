using System.Globalization;
using Sanzen.Core.Data.Validation;

namespace Sanzen.Core.Data.Definitions;

/// <summary>Le statistiche di base di uno stadio (E-3): i numeri del nemico stanno qui, non in <c>parametri.json</c>.</summary>
/// <param name="MaxHealth">La vita; maggiore di 0.</param>
/// <param name="Damage">Il danno di un colpo; 0 o più.</param>
/// <param name="MoveSpeed">La velocità di corsa, in m/s; maggiore di 0. Camminando va alla parte <c>enemies.walkShare</c>.</param>
public sealed record StageStats(int MaxHealth, int Damage, double MoveSpeed)
{
    /// <summary>Quanto toglie a ogni colpo subito; 0 o più.</summary>
    public int DamageReduction { get; init; }

    internal void Validate(ValidationScope scope, string field)
    {
        if (MaxHealth <= 0)
        {
            scope.Report($"{field}.maxHealth", ContentErrorCodes.OutOfRange, $"{MaxHealth.ToString(CultureInfo.InvariantCulture)} ∉ (0, ∞)");
        }

        if (Damage < 0)
        {
            scope.Report($"{field}.damage", ContentErrorCodes.OutOfRange, $"{Damage.ToString(CultureInfo.InvariantCulture)} ∉ [0, ∞)");
        }

        if (DamageReduction < 0)
        {
            scope.Report($"{field}.damageReduction", ContentErrorCodes.OutOfRange, $"{DamageReduction.ToString(CultureInfo.InvariantCulture)} ∉ [0, ∞)");
        }

        if (!(MoveSpeed is > 0 and <= 30))
        {
            scope.Report($"{field}.moveSpeed", ContentErrorCodes.OutOfRange, $"{MoveSpeed.ToString(CultureInfo.InvariantCulture)} ∉ (0, 30]");
        }
    }
}
