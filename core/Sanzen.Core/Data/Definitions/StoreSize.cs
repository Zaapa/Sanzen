using System.Globalization;
using Sanzen.Core.Data.Validation;

namespace Sanzen.Core.Data.Definitions;

/// <summary>
/// La misura del deposito di una struttura di lavorazione (SNZ-216), da <c>strutture.json</c>: una griglia di <paramref name="Width"/>
/// colonne per <paramref name="Height"/> righe, come quella dell'inventario. Lì finisce il prodotto delle sue ricette.
/// </summary>
/// <param name="Width">Le colonne, almeno 1.</param>
/// <param name="Height">Le righe, almeno 1.</param>
public sealed record StoreSize(int Width, int Height)
{
    internal void Validate(ValidationScope scope, string field)
    {
        if (Width < 1)
        {
            scope.Report($"{field}.width", ContentErrorCodes.OutOfRange, $"{Width.ToString(CultureInfo.InvariantCulture)} ∉ [1, ∞)");
        }

        if (Height < 1)
        {
            scope.Report($"{field}.height", ContentErrorCodes.OutOfRange, $"{Height.ToString(CultureInfo.InvariantCulture)} ∉ [1, ∞)");
        }
    }
}
