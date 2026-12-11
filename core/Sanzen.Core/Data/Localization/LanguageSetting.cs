using System.Text.Json;
using System.Text.Json.Nodes;

namespace Sanzen.Core.Data.Localization;

/// <summary>
/// La lingua scelta, nel file delle impostazioni locali (<c>user://settings.json</c>, campo <c>language</c>,
/// ARCHITETTURA §8.2). Scrivendo si tengono gli altri campi del file.
/// </summary>
public static class LanguageSetting
{
    public const string Field = "language";

    /// <summary>La lingua salvata, o <c>null</c> se il file manca, non è JSON o non ne ha una valida.</summary>
    public static string? Read(string? json)
    {
        var language = TryParse(json)?[Field] is JsonValue value && value.TryGetValue<string>(out var text) ? text : null;
        return Languages.IsSupported(language) ? language : null;
    }

    /// <summary>Il testo del file con la lingua data; un file che non si legge si riparte da uno nuovo.</summary>
    public static string Write(string? existingJson, string language)
    {
        if (!Languages.IsSupported(language))
        {
            throw new ArgumentException($"Lingua non supportata: {language}.", nameof(language));
        }

        var root = TryParse(existingJson) ?? [];
        root[Field] = language;
        return root.ToJsonString(new JsonSerializerOptions { WriteIndented = true });
    }

    private static JsonObject? TryParse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        try
        {
            return JsonNode.Parse(json) as JsonObject;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
