using System.Text.Json.Serialization;
using Sanzen.Core.Data.Definitions;

namespace Sanzen.Core.Save;

/// <summary>La spalla su cui parte la camera; nel file come <c>right</c> e <c>left</c>.</summary>
[JsonConverter(typeof(SnakeCaseEnumConverter<CameraShoulder>))]
public enum CameraShoulder
{
    Right,
    Left,
}
