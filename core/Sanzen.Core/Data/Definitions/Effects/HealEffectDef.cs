using System.Globalization;
using Sanzen.Core.Data.Validation;

namespace Sanzen.Core.Data.Definitions.Effects;

/// <summary>L'effetto <c>heal</c>: rende <see cref="Amount"/> punti vita, senza superare la vita massima.</summary>
/// <param name="Amount">I punti vita resi; maggiore di 0.</param>
public sealed record HealEffectDef(int Amount) : EffectDef
{
    public const string Name = "heal";

    public override string TypeName => Name;

    public override void Validate(ValidationScope scope, string field)
    {
        ArgumentNullException.ThrowIfNull(scope);
        if (Amount <= 0)
        {
            scope.Report($"{field}.amount", ContentErrorCodes.OutOfRange, $"{Amount.ToString(CultureInfo.InvariantCulture)} ∉ [1, ∞)");
        }
    }
}
