using Sanzen.Core.Data.Ids;

namespace Sanzen.Core.Data.Definitions;

/// <summary>
/// Definizione di un bioma, da <c>gioco/dati/biomi.json</c> (ARCHITETTURA §8.1). Per ora porta solo l'ID: i
/// campi li aggiunge la card che usa il contenuto (T-033), con la loro validazione.
/// </summary>
public sealed record BiomeDef(BiomeId Id) : IContentDef<BiomeId>;
