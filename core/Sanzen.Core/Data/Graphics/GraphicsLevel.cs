using System.Text.Json.Serialization;
using Sanzen.Core.Data.Definitions;

namespace Sanzen.Core.Data.Graphics;

/// <summary>I tre livelli pronti della grafica (SNZ-96, RF-105); i loro valori stanno in <c>grafica.json</c>.</summary>
[JsonConverter(typeof(SnakeCaseEnumConverter<GraphicsLevel>))]
public enum GraphicsLevel
{
    Low,
    Medium,
    High,
}
