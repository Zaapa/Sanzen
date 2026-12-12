using System.Text.RegularExpressions;
using Sanzen.Core.Data.Validation;

namespace Sanzen.Core.Data.Definitions;

/// <summary>
/// La luce di un pezzo (SNZ-108): una torcia, una lampada. Forza e portata sono quelle di partenza, un luogo le può cambiare
/// per ogni copia (ARCHITETTURA §7.5).
/// </summary>
/// <param name="At">Dove sta, in metri dal centro della cella, alla base del pezzo.</param>
/// <param name="Color">Il colore, <c>#rrggbb</c>.</param>
/// <param name="Energy">La forza.</param>
/// <param name="Range">La portata, in metri.</param>
public sealed partial record PieceLightDef(IReadOnlyList<double> At, string Color, double Energy, double Range)
{
    /// <summary>Se trema come un fuoco, insieme alla fiamma del pezzo.</summary>
    public bool Flickers { get; init; }

    internal void Validate(ValidationScope scope)
    {
        if (At.Count != 3)
        {
            scope.Report("light.at", ContentErrorCodes.InvalidValue, "[x, y, z]");
        }

        if (!ColorForm().IsMatch(Color))
        {
            scope.Report("light.color", ContentErrorCodes.InvalidValue, $"{Color} ≠ #rrggbb");
        }

        if (!(Energy > 0))
        {
            scope.Report("light.energy", ContentErrorCodes.OutOfRange, $"{Energy} ∉ (0, ∞)");
        }

        if (!(Range > 0))
        {
            scope.Report("light.range", ContentErrorCodes.OutOfRange, $"{Range} ∉ (0, ∞)");
        }
    }

    [GeneratedRegex("^#[0-9a-f]{6}$")]
    private static partial Regex ColorForm();
}
