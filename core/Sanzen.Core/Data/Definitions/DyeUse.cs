using System.Text.Json.Serialization;

namespace Sanzen.Core.Data.Definitions;

/// <summary>Che cosa si tinge (SNZ-121): nel file è <c>"skin"</c>, <c>"hair"</c> o <c>"cloth"</c> (i vestiti e le scarpe), <c>"eyes"</c> (l'iride, SNZ-147).</summary>
[JsonConverter(typeof(SnakeCaseEnumConverter<DyeUse>))]
public enum DyeUse
{
    Skin,
    Hair,
    Cloth,
    Eyes,
}
