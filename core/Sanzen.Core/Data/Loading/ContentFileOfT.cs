using System.Text.Json;
using Sanzen.Core.Common;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Data.Validation;

namespace Sanzen.Core.Data.Loading;

/// <summary>
/// Un file di definizioni <typeparamref name="TDef"/>: lo legge nella forma comune
/// (<c>{ "entries": [ { "id": … }, … ] }</c>), una definizione alla volta, e raccoglie tutti gli errori.
/// </summary>
public sealed class ContentFile<TId, TDef>(string fileName) : ContentFile(fileName)
    where TId : struct, IContentId<TId>
    where TDef : IContentDef<TId>
{
    private const string EntriesField = "entries";
    private const string IdField = "id";

    private static readonly JsonDocumentOptions DocumentOptions = new()
    {
        AllowTrailingCommas = false,
        CommentHandling = JsonCommentHandling.Disallow,
        AllowDuplicateProperties = false,
    };

    internal override IRegistry Read(string text, List<ContentError> errors, List<VisualReference> visuals)
    {
        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(text, DocumentOptions);
        }
        catch (JsonException exception)
        {
            errors.Add(new ContentError(FileName, string.Empty, string.Empty, ContentErrorCodes.InvalidJson, exception.Message));
            return Empty();
        }

        using (document)
        {
            if (!TryGetEntries(document.RootElement, out var entries))
            {
                errors.Add(new ContentError(FileName, string.Empty, EntriesField, ContentErrorCodes.InvalidShape,
                    "{ \"entries\": [ { \"id\": … } ] }"));
                return Empty();
            }

            var definitions = new List<TDef>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            var index = 0;
            foreach (var entry in entries.EnumerateArray())
            {
                if (ReadEntry(entry, index, errors) is { } definition)
                {
                    var id = definition.Id.Value;
                    if (!ContentIdFormat.IsValid(id))
                    {
                        errors.Add(new ContentError(FileName, id, IdField, ContentErrorCodes.InvalidId, $"{id} ≠ {ContentIdFormat.Pattern}"));
                    }
                    else if (!seen.Add(id))
                    {
                        errors.Add(new ContentError(FileName, id, IdField, ContentErrorCodes.DuplicateId, id));
                    }
                    else
                    {
                        definitions.Add(definition);
                        CollectVisuals(entry, id, visuals);
                    }
                }

                index++;
            }

            return new Registry<TId, TDef>(FileName, definitions);
        }
    }

    internal override IRegistry Empty() => new Registry<TId, TDef>(FileName, []);

    internal override void Validate(ContentDb content, List<ContentError> errors)
    {
        foreach (var definition in content.Registry<TId, TDef>().All)
        {
            definition.Validate(new ValidationScope(content, FileName, definition.Id.Value, errors));
        }
    }

    private static bool TryGetEntries(JsonElement root, out JsonElement entries)
    {
        entries = default;
        if (root.ValueKind != JsonValueKind.Object || root.GetPropertyCount() != 1
            || !root.TryGetProperty(EntriesField, out entries) || entries.ValueKind != JsonValueKind.Array)
        {
            return false;
        }

        return entries.EnumerateArray().All(entry => entry.ValueKind == JsonValueKind.Object);
    }

    private TDef? ReadEntry(JsonElement entry, int index, List<ContentError> errors)
    {
        var entryId = entry.TryGetProperty(IdField, out var idElement) && idElement.ValueKind == JsonValueKind.String
            ? idElement.GetString()!
            : $"{EntriesField}[{index}]";
        var before = errors.Count;

        var first = entry.EnumerateObject().FirstOrDefault();
        if (entry.TryGetProperty(IdField, out _) && first.Name != IdField)
        {
            errors.Add(new ContentError(FileName, entryId, IdField, ContentErrorCodes.IdNotFirst, first.Name));
        }

        StrictShape.Check(entry, typeof(TDef), string.Empty,
            (field, code, detail) => errors.Add(new ContentError(FileName, entryId, field, code, detail)));
        if (errors.Count > before)
        {
            return default;
        }

        try
        {
            return entry.Deserialize<TDef>(JsonDefaults.Strict);
        }
        catch (JsonException exception)
        {
            errors.Add(new ContentError(FileName, entryId, FieldOf(exception.Path), ContentErrorCodes.InvalidValue, exception.Message));
            return default;
        }
    }

    private static string FieldOf(string? jsonPath) => jsonPath switch
    {
        null or "$" => string.Empty,
        _ when jsonPath.StartsWith("$.", StringComparison.Ordinal) => jsonPath[2..],
        _ => jsonPath.TrimStart('$'),
    };

    private void CollectVisuals(JsonElement element, string entryId, List<VisualReference> visuals)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
                foreach (var property in element.EnumerateObject())
                {
                    if (property.Value.ValueKind == JsonValueKind.String && KindOf(property.Name) is { } kind)
                    {
                        visuals.Add(new VisualReference(FileName, entryId, kind, property.Value.GetString()!));
                    }
                    else
                    {
                        CollectVisuals(property.Value, entryId, visuals);
                    }
                }

                break;
            case JsonValueKind.Array:
                foreach (var item in element.EnumerateArray())
                {
                    CollectVisuals(item, entryId, visuals);
                }

                break;
            default:
                break;
        }
    }

    private static VisualKind? KindOf(string field) => field switch
    {
        "visual" => VisualKind.Visual,
        "vfx" => VisualKind.Vfx,
        _ => null,
    };
}
