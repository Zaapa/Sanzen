using Sanzen.Core.Data.Ids;

namespace Sanzen.Core.Data.Definitions;

/// <summary>
/// Definizione di un classe, da <c>gioco/dati/classi.json</c> (ARCHITETTURA §8.1). Per ora porta solo l'ID: i
/// campi li aggiunge la card che usa il contenuto (T-013, T-019 e T-020), con la loro validazione.
/// </summary>
public sealed record ClassDef(ClassId Id) : IContentDef<ClassId>;
