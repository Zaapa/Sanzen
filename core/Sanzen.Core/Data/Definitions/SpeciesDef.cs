using Sanzen.Core.Data.Ids;

namespace Sanzen.Core.Data.Definitions;

/// <summary>
/// Definizione di un specie, da <c>gioco/dati/specie.json</c> (ARCHITETTURA §8.1). Per ora porta solo l'ID: i
/// campi li aggiunge la card che usa il contenuto (T-021), con la loro validazione.
/// </summary>
public sealed record SpeciesDef(SpeciesId Id) : IContentDef<SpeciesId>;
