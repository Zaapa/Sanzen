using System.Text.Json.Serialization;

namespace Sanzen.Core.Data.Definitions;

/// <summary>Dove sta un vestito (SNZ-121): nel file è <c>"hair"</c>, <c>"top"</c>, <c>"bottom"</c>, <c>"shoes"</c> o, per barbe e baffi (SNZ-151), <c>"beard"</c>. Se ne porta uno per parte.</summary>
[JsonConverter(typeof(SnakeCaseEnumConverter<WearablePart>))]
public enum WearablePart
{
    Hair,
    Top,
    Bottom,
    Shoes,
    Beard,
}
