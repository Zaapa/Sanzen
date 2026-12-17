using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Validation;

namespace Sanzen.Core.Data.Definitions;

/// <summary>
/// Definizione di un struttura costruibile, da <c>gioco/dati/strutture.json</c> (ARCHITETTURA §8.1). Porta l'ID e, per una struttura di
/// lavorazione, la misura del suo deposito (SNZ-216); gli altri campi li aggiunge la card che usa il contenuto (T-026).
/// </summary>
public sealed record StructureDef(StructureId Id) : IContentDef<StructureId>
{
    /// <summary>Il deposito dove finisce il prodotto delle sue ricette (SNZ-216); <c>null</c> per una struttura che non lavora.</summary>
    public StoreSize? Store { get; init; }

    public void Validate(ValidationScope scope)
    {
        ArgumentNullException.ThrowIfNull(scope);
        Store?.Validate(scope, "store");
    }
}
