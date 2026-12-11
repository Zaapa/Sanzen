using System.Globalization;
using Sanzen.Core.Data.Validation;

namespace Sanzen.Core.Data.Definitions;

/// <summary>
/// Un modificatore scritto in una definizione (una classe, e con le loro card una razza, uno stadio, una
/// mutazione): <c>{ "stat": "damage", "kind": "add", "value": 2 }</c>.
/// </summary>
/// <param name="Stat">La statistica che cambia.</param>
/// <param name="Kind">Se si somma alla base o al moltiplicatore.</param>
/// <param name="Value">Il valore, un numero finito (anche negativo: un malus).</param>
public sealed record StatModifierDef(StatId Stat, ModifierKind Kind, double Value)
{
    public void Validate(ValidationScope scope, string field)
    {
        ArgumentNullException.ThrowIfNull(scope);
        if (!double.IsFinite(Value))
        {
            scope.Report($"{field}.value", ContentErrorCodes.OutOfRange, $"{Value.ToString(CultureInfo.InvariantCulture)} non è un numero finito");
        }
    }
}
