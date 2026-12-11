using System.Text.Json.Serialization;

namespace Sanzen.Core.Data.Definitions;

/// <summary>
/// Le statistiche di combattimento (ARCHITETTURA §11.1 E-2, §11.7): un elenco chiuso, perché ognuna porta
/// regole nel codice; aggiungerne una è una card. Nei dati è <c>"max_health"</c>, <c>"damage"</c>,
/// <c>"damage_reduction"</c>.
/// </summary>
[JsonConverter(typeof(SnakeCaseEnumConverter<StatId>))]
public enum StatId
{
    /// <summary>La vita massima.</summary>
    MaxHealth,

    /// <summary>Il danno di un colpo, prima della riduzione di chi lo subisce.</summary>
    Damage,

    /// <summary>Quanto si toglie da ogni colpo subito, senza scendere sotto zero.</summary>
    DamageReduction,
}
