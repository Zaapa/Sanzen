using System.Text.Json.Serialization;

namespace Sanzen.Core.Data.Definitions.Handwork;

/// <summary>
/// La fascia di calore di uno stadio del calderone (SNZ-281, MINIGIOCO_ALCHIMISTA §3.2): come testo <c>"low"</c>, <c>"medium"</c> o
/// <c>"high"</c>, cioè <i>dolce</i>, <i>vivo</i> e <i>forte</i>. Dove sta ogni fascia sul termometro lo dice <c>parametri.json</c>
/// (<c>crafting.handwork.brew.bands</c>).
/// </summary>
[JsonConverter(typeof(SnakeCaseEnumConverter<BrewHeat>))]
public enum BrewHeat
{
    /// <summary>Dolce.</summary>
    Low,

    /// <summary>Vivo.</summary>
    Medium,

    /// <summary>Forte.</summary>
    High,
}
