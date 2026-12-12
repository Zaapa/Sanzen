using System.Text.Json.Serialization;
using Sanzen.Core.Data.Definitions;

namespace Sanzen.Core.Data.Graphics;

/// <summary>I campioni del MSAA 3D: nessuno, due o quattro.</summary>
[JsonConverter(typeof(SnakeCaseEnumConverter<Antialiasing>))]
public enum Antialiasing
{
    Off,
    X2,
    X4,
}
