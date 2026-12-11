using Sanzen.Core.Data.Ids;

namespace Sanzen.Core.Data.Definitions;

/// <summary>
/// Definizione di un mercante, da <c>gioco/dati/mercanti.json</c> (ARCHITETTURA §8.1). Per ora porta solo l'ID: i
/// campi li aggiunge la card che usa il contenuto (T-030 e T-031), con la loro validazione.
/// </summary>
public sealed record MerchantDef(MerchantId Id) : IContentDef<MerchantId>;
