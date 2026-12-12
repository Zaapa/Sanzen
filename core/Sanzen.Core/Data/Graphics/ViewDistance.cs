using System.Text.Json.Serialization;
using Sanzen.Core.Data.Definitions;

namespace Sanzen.Core.Data.Graphics;

/// <summary>Quanto lontano si vede; le misure stanno in <c>grafica.json</c>.</summary>
[JsonConverter(typeof(SnakeCaseEnumConverter<ViewDistance>))]
public enum ViewDistance
{
    Short,
    Medium,
    Long,
}
