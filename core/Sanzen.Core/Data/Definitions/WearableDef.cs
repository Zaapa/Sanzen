using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Validation;

namespace Sanzen.Core.Data.Definitions;

/// <summary>
/// Definizione di un vestito o di una capigliatura, da <c>gioco/dati/vestiti.json</c> (ARCHITETTURA §7.4, SNZ-121).
/// L'ordine del file è quello della schermata, e la prima voce di ogni parte è quella dell'aspetto di partenza.
/// </summary>
/// <param name="Id">L'ID; il nome a schermo è <c>wearable.&lt;id&gt;.name</c>.</param>
/// <param name="Part">La parte del corpo.</param>
/// <param name="Model">Il modello, <c>asset/modelli/&lt;model&gt;.bbmodel</c>; <c>null</c> se non si porta niente (la testa rasata, nessuna barba).</param>
/// <param name="Dye">La tinta che ha nell'aspetto di partenza. Una barba prende sempre quella dei capelli.</param>
public sealed record WearableDef(WearableId Id, WearablePart Part, string? Model, DyeId Dye) : IContentDef<WearableId>
{
    /// <summary>Le tinte fra cui si sceglie.</summary>
    public DyeUse DyeUse => UseOf(Part);

    /// <summary>Le tinte di una parte: quelle dei capelli, anche per la barba, o quelle della stoffa.</summary>
    public static DyeUse UseOf(WearablePart part) => part is WearablePart.Hair or WearablePart.Beard ? DyeUse.Hair : DyeUse.Cloth;

    public void Validate(ValidationScope scope)
    {
        ArgumentNullException.ThrowIfNull(scope);
        if (Model is { Length: 0 })
        {
            scope.Report("model", ContentErrorCodes.InvalidValue, "\"\"");
        }

        scope.RequireDye(Dye, DyeUse, "dye");
    }
}
