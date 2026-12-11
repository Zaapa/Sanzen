using Sanzen.Core.Data.Ids;

namespace Sanzen.Core.Data.Definitions;

/// <summary>
/// Definizione di un oggetto, da <c>gioco/dati/oggetti.json</c> (ARCHITETTURA §8.1). Per ora porta solo l'ID: i
/// campi li aggiunge la card che usa il contenuto (T-015), con la loro validazione.
/// </summary>
public sealed record ItemDef(ItemId Id) : IContentDef<ItemId>;
