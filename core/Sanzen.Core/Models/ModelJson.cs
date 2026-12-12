using System.Text.Json;

namespace Sanzen.Core.Models;

/// <summary>
/// Apre un file JSON dei modelli. Il motore JSON di .NET accetta un surrogato spaiato (<c>\ud800</c>) e fallisce solo
/// quando si legge quel testo: qui è subito un errore del file, come ogni altro JSON rotto.
/// </summary>
internal static class ModelJson
{
    /// <exception cref="JsonException">Il testo non è JSON, o una sua stringa non è Unicode valido.</exception>
    public static JsonDocument Parse(string json)
    {
        var document = JsonDocument.Parse(json);
        try
        {
            CheckTexts(document.RootElement, "file");
            return document;
        }
        catch
        {
            document.Dispose();
            throw;
        }
    }

    private static void CheckTexts(JsonElement value, string path)
    {
        switch (value.ValueKind)
        {
            case JsonValueKind.Object:
                foreach (var field in value.EnumerateObject())
                {
                    CheckTexts(field.Value, $"{path}.{Readable(() => field.Name, $"{path}, il nome di un campo")}");
                }

                break;
            case JsonValueKind.Array:
                var index = 0;
                foreach (var item in value.EnumerateArray())
                {
                    CheckTexts(item, $"{path}[{index++}]");
                }

                break;
            case JsonValueKind.String:
                Readable(value.GetString, path);
                break;
        }
    }

    private static string? Readable(Func<string?> read, string path)
    {
        try
        {
            return read();
        }
        catch (InvalidOperationException)
        {
            throw new JsonException($"{path}: il testo ha un carattere Unicode spezzato (un surrogato spaiato)");
        }
    }
}
