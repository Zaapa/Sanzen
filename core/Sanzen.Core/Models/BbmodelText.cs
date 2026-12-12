using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Sanzen.Core.Common;

namespace Sanzen.Core.Models;

/// <summary>
/// Il testo di un <c>.bbmodel</c> com'è nel repository (ARCHITETTURA §7.4, A-31): la forma canonica
/// (tabulazioni, LF, una voce per riga, chiavi in ordine alfabetico, numeri e testi com'erano scritti, niente
/// a capo in fondo) e ciò che non deve entrarci (<c>source</c>, <c>path</c>, lo stato dell'editor nei gruppi).
/// </summary>
public static class BbmodelText
{
    private const char ByteOrderMark = '﻿';

    private static readonly JsonSerializerOptions PlainText = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    // Dove ci si trova nel file: lo stato dell'editor è tale solo nei gruppi, e nell'outliner `children` serve.
    private enum Place
    {
        Root,
        Group,
        OutlinerNode,
        Other,
    }

    /// <summary>Lo stesso JSON in forma canonica, senza togliere niente.</summary>
    public static string Format(string json) => Rewrite(json, correct: false);

    /// <summary>
    /// Ciò che fa <c>--correggi</c>: toglie <c>source</c>, <c>path</c>, la cartella da <c>relative_path</c> e lo
    /// stato dell'editor, e dà la forma canonica. Il resto non cambia.
    /// </summary>
    public static Result<string> Correct(string fileName, string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        try
        {
            return Result<string>.Success(Rewrite(text.TrimStart(ByteOrderMark), correct: true));
        }
        catch (JsonException exception)
        {
            return Result<string>.Failure([new ModelError(fileName, "JSON", $"non si legge: {exception.Message}")]);
        }
    }

    /// <summary>I problemi del testo; niente se non è JSON, che è già un errore della lettura.</summary>
    internal static List<ModelError> Check(string fileName, string text)
    {
        var errors = new List<ModelError>();
        try
        {
            var json = text.TrimStart(ByteOrderMark);
            using var document = JsonDocument.Parse(json);
            FindUnwanted(
                document.RootElement, Place.Root, "file", GroupNames(document.RootElement),
                (element, reason) => errors.Add(new ModelError(fileName, element, reason)));
            if (text != Format(json))
            {
                errors.Add(new ModelError(fileName, "file", "non è in forma canonica: la dà strumenti/verifica_modelli --correggi"));
            }
        }
        catch (JsonException)
        {
            return [];
        }

        return errors;
    }

    /// <summary>Il solo nome del file di un <c>relative_path</c>.</summary>
    internal static string WithoutFolder(string path) => path[(path.LastIndexOfAny(['/', '\\', ':']) + 1)..];

    private static string Rewrite(string json, bool correct)
    {
        using var document = JsonDocument.Parse(json);
        var text = new StringBuilder();
        Write(text, document.RootElement, Place.Root, 0, correct);
        return text.ToString();
    }

    private static void Write(StringBuilder text, JsonElement value, Place place, int depth, bool correct)
    {
        switch (value.ValueKind)
        {
            case JsonValueKind.Object:
                var fields = value.EnumerateObject()
                    .Where(field => !correct || !IsUnwanted(place, field.Name))
                    .OrderBy(field => field.Name, StringComparer.Ordinal);
                WriteEntries(text, '{', '}', fields, depth, field =>
                {
                    text.Append(Quote(field.Name)).Append(": ");
                    if (correct && field.Name == "relative_path" && field.Value.ValueKind == JsonValueKind.String)
                    {
                        text.Append(Quote(WithoutFolder(field.Value.GetString()!)));
                    }
                    else
                    {
                        Write(text, field.Value, Inside(place, field.Name), depth + 1, correct);
                    }
                });
                break;
            case JsonValueKind.Array:
                WriteEntries(text, '[', ']', value.EnumerateArray(), depth, item => Write(text, item, place, depth + 1, correct));
                break;
            default:
                text.Append(value.GetRawText());
                break;
        }
    }

    private static void WriteEntries<T>(StringBuilder text, char open, char close, IEnumerable<T> entries, int depth, Action<T> write)
    {
        text.Append(open);
        var any = false;
        foreach (var entry in entries)
        {
            text.Append(any ? ",\n" : "\n").Append('\t', depth + 1);
            write(entry);
            any = true;
        }

        if (any)
        {
            text.Append('\n').Append('\t', depth);
        }

        text.Append(close);
    }

    private static void FindUnwanted(
        JsonElement value, Place place, string path, Dictionary<string, string> groupNames, Action<string, string> report)
    {
        if (value.ValueKind == JsonValueKind.Array)
        {
            var index = 0;
            foreach (var item in value.EnumerateArray())
            {
                FindUnwanted(item, place, $"{path}[{index++}]", groupNames, report);
            }

            return;
        }

        if (value.ValueKind != JsonValueKind.Object)
        {
            return;
        }

        var uuid = Text(value, "uuid");
        var label = Text(value, "name") ?? (uuid is null ? path : groupNames.GetValueOrDefault(uuid, uuid));
        var editorState = new List<string>();
        foreach (var field in value.EnumerateObject())
        {
            if (IsEditorState(place, field.Name))
            {
                editorState.Add(field.Name);
                continue;
            }

            if (field.Name == "source")
            {
                report(label, "source: una texture non si incorpora nel modello, si cita il PNG accanto");
            }
            else if (field.Name == "path" && !IsEmpty(field.Value))
            {
                report(label, "path: un percorso della macchina non entra nel repository");
            }

            FindUnwanted(field.Value, Inside(place, field.Name), place == Place.Root ? field.Name : $"{path}.{field.Name}", groupNames, report);
        }

        if (editorState.Count > 0)
        {
            report(label, $"stato dell'editor {(place == Place.Group ? "nei gruppi" : "nell'outliner")}: {string.Join(", ", editorState)}");
        }
    }

    private static Dictionary<string, string> GroupNames(JsonElement root)
    {
        var names = new Dictionary<string, string>(StringComparer.Ordinal);
        if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("groups", out var groups) && groups.ValueKind == JsonValueKind.Array)
        {
            foreach (var group in groups.EnumerateArray())
            {
                if (Text(group, "uuid") is { } uuid && Text(group, "name") is { } name)
                {
                    names.TryAdd(uuid, name);
                }
            }
        }

        return names;
    }

    private static Place Inside(Place place, string field) => (place, field) switch
    {
        (Place.Root, "groups") => Place.Group,
        (Place.Root, "outliner") or (Place.OutlinerNode, "children") => Place.OutlinerNode,
        _ => Place.Other,
    };

    private static bool IsUnwanted(Place place, string field) => field is "source" or "path" || IsEditorState(place, field);

    private static bool IsEditorState(Place place, string field) => place switch
    {
        Place.Group => field is "selected" or "isOpen" or "_static" or "children",
        Place.OutlinerNode => field is "selected" or "isOpen" or "_static",
        _ => false,
    };

    private static bool IsEmpty(JsonElement value) =>
        value.ValueKind == JsonValueKind.Null || (value.ValueKind == JsonValueKind.String && value.GetString()!.Length == 0);

    private static string? Text(JsonElement element, string name) =>
        element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            && value.GetString() is { Length: > 0 } text ? text : null;

    private static string Quote(string text) => JsonSerializer.Serialize(text, PlainText);
}
