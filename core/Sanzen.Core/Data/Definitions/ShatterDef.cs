using System.Globalization;
using Sanzen.Core.Data.Validation;

namespace Sanzen.Core.Data.Definitions;

/// <summary>
/// Che cosa schizza quando un distruttibile si rompe (SNZ-244), da <c>raccolta.json</c>: i pezzi a cubetti, coi colori del suo modello,
/// che cadono, rimbalzano e spariscono, e un po' di polvere. Come si muovono (la caduta, il rimbalzo) lo dice la scena dell'effetto.
/// </summary>
/// <param name="Pieces">Quanti pezzi, al livello Alta: almeno 1.</param>
/// <param name="Dust">Quanti cubetti di polvere: da 0.</param>
/// <param name="Seconds">Quanto durano, in secondi: più di 0.</param>
/// <param name="Speed">A quanto schizzano, in metri al secondo: più di 0.</param>
/// <param name="Size">La misura di un pezzo, in metri: <c>[larghezza, altezza, lunghezza]</c>, una scheggia lunga o un coccio piatto.</param>
/// <param name="Colors">Quanti dei colori più usati del modello prendono i pezzi: almeno 1.</param>
public sealed record ShatterDef(int Pieces, int Dust, double Seconds, double Speed, IReadOnlyList<double> Size, int Colors)
{
    internal void Validate(ValidationScope scope, string field)
    {
        if (Pieces < 1)
        {
            scope.Report($"{field}.pieces", ContentErrorCodes.OutOfRange, $"{Pieces.ToString(CultureInfo.InvariantCulture)} ∉ [1, ∞)");
        }

        if (Dust < 0)
        {
            scope.Report($"{field}.dust", ContentErrorCodes.OutOfRange, $"{Dust.ToString(CultureInfo.InvariantCulture)} ∉ [0, ∞)");
        }

        if (!(Seconds > 0))
        {
            scope.Report($"{field}.seconds", ContentErrorCodes.OutOfRange, $"{Seconds.ToString(CultureInfo.InvariantCulture)} ∉ (0, ∞)");
        }

        if (!(Speed > 0))
        {
            scope.Report($"{field}.speed", ContentErrorCodes.OutOfRange, $"{Speed.ToString(CultureInfo.InvariantCulture)} ∉ (0, ∞)");
        }

        if (Size is not { Count: 3 } || Size.Any(side => !(side > 0)))
        {
            scope.Report($"{field}.size", ContentErrorCodes.OutOfRange, "[larghezza, altezza, lunghezza], ognuna più di 0");
        }

        if (Colors < 1)
        {
            scope.Report($"{field}.colors", ContentErrorCodes.OutOfRange, $"{Colors.ToString(CultureInfo.InvariantCulture)} ∉ [1, ∞)");
        }
    }
}
