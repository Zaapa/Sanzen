using System.Text.Json.Serialization;
using Sanzen.Core.Data.Definitions;

namespace Sanzen.Core.Data.Graphics;

/// <summary>Le ombre; le misure di <c>low</c> e <c>high</c> stanno in <c>grafica.json</c>.</summary>
[JsonConverter(typeof(SnakeCaseEnumConverter<ShadowQuality>))]
public enum ShadowQuality
{
    Off,
    Low,
    High,
}
