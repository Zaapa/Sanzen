using Sanzen.Core.Data.Ids;

namespace Sanzen.Core.Data.Definitions;

/// <summary>
/// Definizione di un razza, da <c>gioco/dati/razze.json</c> (ARCHITETTURA §8.1). Per ora porta solo l'ID: i
/// campi li aggiunge la card che usa il contenuto (T-013), con la loro validazione.
/// </summary>
public sealed record RaceDef(RaceId Id) : IContentDef<RaceId>;
