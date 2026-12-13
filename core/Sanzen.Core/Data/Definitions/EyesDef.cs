using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Validation;

namespace Sanzen.Core.Data.Definitions;

/// <summary>
/// Una forma degli occhi, da <c>gioco/dati/occhi.json</c> (SNZ-147, ARCHITETTURA §7.4 «La faccia»): è il modulo della faccia da
/// montare. L'ordine del file è quello della schermata, e la prima è quella di partenza.
/// </summary>
/// <param name="Id">L'ID; il nome a schermo è <c>eyes.&lt;id&gt;.name</c>.</param>
/// <param name="Model">Il modello, <c>asset/modelli/&lt;model&gt;.bbmodel</c>.</param>
public sealed record EyesDef(EyesId Id, string Model) : IContentDef<EyesId>
{
    public void Validate(ValidationScope scope)
    {
        ArgumentNullException.ThrowIfNull(scope);
        if (string.IsNullOrEmpty(Model))
        {
            scope.Report("model", ContentErrorCodes.InvalidValue, "\"\"");
        }
    }
}
