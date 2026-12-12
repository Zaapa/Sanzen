using System.Text.Json.Serialization;
using Sanzen.Core.Data.Definitions;

namespace Sanzen.Core.Data.Graphics;

/// <summary>Il gioco in una finestra o a schermo intero.</summary>
[JsonConverter(typeof(SnakeCaseEnumConverter<ScreenMode>))]
public enum ScreenMode
{
    Windowed,
    Fullscreen,
}
