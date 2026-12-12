using System.Text.Json;
using System.Text.Json.Serialization;
using Sanzen.Core.Data.Graphics;

namespace Sanzen.Core.Save;

/// <summary>
/// La lettura indulgente delle scelte di grafica (SNZ-96): una voce che manca, di un altro tipo, sconosciuta o fuori
/// dai limiti torna a quella del livello invece di rendere illeggibile <c>settings.json</c>.
/// </summary>
internal sealed class GraphicsSettingsConverter : JsonConverter<GraphicsSettings>
{
    public override GraphicsSettings Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var root = JsonElement.ParseValue(ref reader);
        if (root.ValueKind != JsonValueKind.Object)
        {
            return GraphicsSettings.Default;
        }

        var read = new GraphicsSettings(
            Level: Choice<GraphicsLevel>(root, nameof(GraphicsSettings.Level)),
            ScreenMode: Choice<ScreenMode>(root, nameof(GraphicsSettings.ScreenMode)) ?? ScreenMode.Windowed,
            VSync: Flag(root, nameof(GraphicsSettings.VSync)),
            MaxFps: Number(root, nameof(GraphicsSettings.MaxFps), GraphicsValues.IsFrameLimit),
            RenderScale: Number(root, nameof(GraphicsSettings.RenderScale), GraphicsValues.IsRenderScale),
            Shadows: Choice<ShadowQuality>(root, nameof(GraphicsSettings.Shadows)),
            Antialiasing: Choice<Antialiasing>(root, nameof(GraphicsSettings.Antialiasing)),
            ViewDistance: Choice<ViewDistance>(root, nameof(GraphicsSettings.ViewDistance)),
            ShowPerformance: Flag(root, nameof(GraphicsSettings.ShowPerformance)) ?? false);

        // Una voce scritta a mano nel file è una voce cambiata, anche se «custom» non lo dice.
        return read with
        {
            Custom = Flag(root, nameof(GraphicsSettings.Custom)) == true
                || read is not { VSync: null, MaxFps: null, RenderScale: null, Shadows: null, Antialiasing: null, ViewDistance: null },
        };
    }

    public override void Write(Utf8JsonWriter writer, GraphicsSettings value, JsonSerializerOptions options)
    {
        writer.WriteStartObject();
        Write(nameof(GraphicsSettings.Level), value.Level);
        Write(nameof(GraphicsSettings.Custom), value.Custom);
        Write(nameof(GraphicsSettings.ScreenMode), value.ScreenMode);
        Write(nameof(GraphicsSettings.VSync), value.VSync);
        Write(nameof(GraphicsSettings.MaxFps), value.MaxFps);
        Write(nameof(GraphicsSettings.RenderScale), value.RenderScale);
        Write(nameof(GraphicsSettings.Shadows), value.Shadows);
        Write(nameof(GraphicsSettings.Antialiasing), value.Antialiasing);
        Write(nameof(GraphicsSettings.ViewDistance), value.ViewDistance);
        Write(nameof(GraphicsSettings.ShowPerformance), value.ShowPerformance);
        writer.WriteEndObject();

        void Write<T>(string name, T choice)
        {
            writer.WritePropertyName(JsonNamingPolicy.CamelCase.ConvertName(name));
            JsonSerializer.Serialize(writer, choice, options);
        }
    }

    private static bool? Flag(JsonElement root, string name) => Find(root, name)?.ValueKind switch
    {
        JsonValueKind.True => true,
        JsonValueKind.False => false,
        _ => null,
    };

    private static int? Number(JsonElement root, string name, Func<int, bool> allowed) =>
        Find(root, name) is { ValueKind: JsonValueKind.Number } written && written.TryGetInt32(out var number) && allowed(number) ? number : null;

    private static T? Choice<T>(JsonElement root, string name)
        where T : struct, Enum
    {
        if (Find(root, name) is { ValueKind: JsonValueKind.String } written)
        {
            foreach (var value in Enum.GetValues<T>())
            {
                if (written.ValueEquals(JsonNamingPolicy.SnakeCaseLower.ConvertName(value.ToString())))
                {
                    return value;
                }
            }
        }

        return null;
    }

    private static JsonElement? Find(JsonElement root, string name) =>
        root.TryGetProperty(JsonNamingPolicy.CamelCase.ConvertName(name), out var found) ? found : null;
}
