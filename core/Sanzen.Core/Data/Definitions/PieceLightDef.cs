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
    /// <summary>La forza e la portata più piccole: con meno la luce non c'è.</summary>
    public const float Least = 0.01f;

    public const float MaxEnergy = 64f;

    public const float MaxRange = 64f;

    /// <summary>Se trema come un fuoco, insieme alla fiamma del pezzo.</summary>
    public bool Flickers { get; init; }

    /// <summary>Se è la luce del giorno che entra da un'apertura (SNZ-24): segue la forza del sole, e di notte è spenta.</summary>
    public bool Daylight { get; init; }

    internal void Validate(ValidationScope scope)
    {
        if (At.Count != 3 || !At.All(PieceDef.IsASize))
        {
            scope.Report("light.at", ContentErrorCodes.InvalidValue, $"[x, y, z], |n| ≤ {PieceDef.MaxSize}");
        }

        if (!ColorForm().IsMatch(Color))
        {
            scope.Report("light.color", ContentErrorCodes.InvalidValue, $"{Color} ≠ #rrggbb");
        }

        if (!(Energy >= Least && Energy <= MaxEnergy))
        {
            scope.Report("light.energy", ContentErrorCodes.OutOfRange, $"{Energy} ∉ [{Least}, {MaxEnergy}]");
        }

        if (!(Range >= Least && Range <= MaxRange))
        {
            scope.Report("light.range", ContentErrorCodes.OutOfRange, $"{Range} ∉ [{Least}, {MaxRange}]");
        }
    }

    [GeneratedRegex("^#[0-9a-f]{6}$")]
    private static partial Regex ColorForm();
}
