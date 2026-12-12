using System.Globalization;
using Sanzen.Core.Data.Validation;

namespace Sanzen.Core.Data.Definitions.Effects;

/// <summary>
/// L'effetto <c>damage</c>: un colpo che vale il danno di chi usa l'abilità per <see cref="Scale"/>, meno
/// la riduzione di chi lo subisce, mai sotto zero. Non ferisce i compagni (D-37).
/// </summary>
/// <param name="Scale">Il moltiplicatore del danno di chi colpisce; maggiore di 0, 1 se manca.</param>
public sealed record DamageEffectDef(double Scale = 1) : EffectDef
{
    public const string Name = "damage";

    public override string TypeName => Name;

    public override void Validate(ValidationScope scope, string field)
    {
        ArgumentNullException.ThrowIfNull(scope);
        if (!(double.IsFinite(Scale) && Scale > 0))
        {
            scope.Report($"{field}.scale", ContentErrorCodes.OutOfRange, $"{Scale.ToString(CultureInfo.InvariantCulture)} ∉ (0, ∞)");
        }
    }
}
