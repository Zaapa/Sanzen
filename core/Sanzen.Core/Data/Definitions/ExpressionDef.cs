using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Validation;

namespace Sanzen.Core.Data.Definitions;

/// <summary>
/// Un'espressione della faccia, da <c>gioco/dati/espressioni.json</c> (SNZ-147, ARCHITETTURA §7.4 «La faccia»): una posa per
/// parte, coi nomi delle animazioni del modulo senza la parte (<c>angry</c> per <c>brows_angry</c>). Una riga in più è
/// un'espressione in più.
/// </summary>
/// <param name="Id">L'ID.</param>
/// <param name="Brows">La posa delle sopracciglia.</param>
/// <param name="Eyes">La posa degli occhi.</param>
/// <param name="Mouth">La posa della bocca, quando non parla.</param>
/// <param name="Blinks">Se batte le ciglia.</param>
public sealed record ExpressionDef(ExpressionId Id, string Brows, string Eyes, string Mouth, bool Blinks = true) : IContentDef<ExpressionId>
{
    public void Validate(ValidationScope scope)
    {
        ArgumentNullException.ThrowIfNull(scope);
        Require(Brows, "brows");
        Require(Eyes, "eyes");
        Require(Mouth, "mouth");

        void Require(string pose, string field)
        {
            if (string.IsNullOrEmpty(pose))
            {
                scope.Report(field, ContentErrorCodes.InvalidValue, "\"\"");
            }
        }
    }
}
