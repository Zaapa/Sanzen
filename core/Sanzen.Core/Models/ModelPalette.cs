using System.Text.Json;
using System.Text.RegularExpressions;

namespace Sanzen.Core.Models;

/// <summary>
/// I colori ammessi nelle texture, da <c>tavolozza.json</c> (ARCHITETTURA §7.4):
/// <c>{ "colors": [ { "color": "#rrggbb", "name": "…" } ] }</c>.
/// </summary>
internal static partial class ModelPalette
{
    /// <summary>I colori (<c>0xRRGGBB</c>); i problemi del file si aggiungono a <paramref name="errors"/>.</summary>
    public static HashSet<int> Read(string fileName, string json, List<ModelError> errors)
    {
        var colors = new HashSet<int>();
        try
        {
            using var document = ModelJson.Parse(json);
            if (document.RootElement.ValueKind != JsonValueKind.Object
                || !document.RootElement.TryGetProperty("colors", out var entries) || entries.ValueKind != JsonValueKind.Array)
            {
                errors.Add(new ModelError(fileName, "colors", "manca l'elenco dei colori"));
                return colors;
            }

            var index = 0;
            foreach (var entry in entries.EnumerateArray())
            {
                var label = $"colors[{index++}]";
                var color = Text(entry, "color");
                if (ParseColor(color) is not { } value)
                {
                    errors.Add(new ModelError(fileName, label, $"«{color}» non è un colore #rrggbb in minuscolo"));
                    continue;
                }

                if (string.IsNullOrWhiteSpace(Text(entry, "name")))
                {
                    errors.Add(new ModelError(fileName, color!, "non ha un nome"));
                }

                if (!colors.Add(value))
                {
                    errors.Add(new ModelError(fileName, color!, "colore ripetuto"));
                }
            }
        }
        catch (JsonException exception)
        {
            errors.Add(new ModelError(fileName, "JSON", $"non si legge: {exception.Message}"));
        }

        return colors;
    }

    /// <summary>Un colore <c>#rrggbb</c> in minuscolo come <c>0xRRGGBB</c>; <c>null</c> se non lo è.</summary>
    public static int? ParseColor(string? text) =>
        text is not null && ColorPattern().IsMatch(text) ? Convert.ToInt32(text[1..], 16) : null;

    private static string? Text(JsonElement entry, string name) =>
        entry.ValueKind == JsonValueKind.Object && entry.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    [GeneratedRegex(@"^#[0-9a-f]{6}\z")]
    private static partial Regex ColorPattern();
}
