using Sanzen.Core.Data.Ids;

namespace Sanzen.Core.Data.Definitions;

/// <summary>
/// Definizione di un struttura costruibile, da <c>gioco/dati/strutture.json</c> (ARCHITETTURA §8.1). Per ora porta solo l'ID: i
/// campi li aggiunge la card che usa il contenuto (T-026), con la loro validazione.
/// </summary>
public sealed record StructureDef(StructureId Id) : IContentDef<StructureId>;
