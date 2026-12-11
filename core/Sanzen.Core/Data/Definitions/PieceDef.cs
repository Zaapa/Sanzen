using Sanzen.Core.Data.Ids;

namespace Sanzen.Core.Data.Definitions;

/// <summary>
/// Definizione di un pezzo d'ambiente, da <c>gioco/dati/pezzi.json</c> (ARCHITETTURA §8.1). Per ora porta solo l'ID: i
/// campi li aggiunge la card che usa il contenuto (T-006), con la loro validazione.
/// </summary>
public sealed record PieceDef(PieceId Id) : IContentDef<PieceId>;
