using System.Text.Json;
using System.Text.Json.Nodes;
using Sanzen.Core.Common;
using Sanzen.Core.Save.Migrations;

namespace Sanzen.Core.Save;

/// <summary>
/// La lettura e la scrittura di un documento con <c>schemaVersion</c> (ARCHITETTURA §11.5): il testo in
/// <c>JsonObject</c>; una versione più recente di quella del gioco si rifiuta; una più vecchia passa
/// per le migrazioni; poi la lettura tipizzata e severa (<see cref="JsonDefaults.Strict"/>).
/// </summary>
public static class VersionedJson
{
    public const string SchemaVersionField = "schemaVersion";

    private static readonly JsonDocumentOptions DocumentOptions = new()
    {
        AllowTrailingCommas = false,
        CommentHandling = JsonCommentHandling.Disallow,
        AllowDuplicateProperties = false,
    };

    private static readonly JsonSerializerOptions WriteOptions = CreateWriteOptions();

    public static Result<T> Read<T>(string text, MigrationChain chain, string unreadableCode, string newerVersionCode, Action<JsonObject>? repair = null)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(chain);
        Result<T> Unreadable(string reason) => Result<T>.Failure([new Error(unreadableCode, reason)]);

        JsonObject root;
        try
        {
            if (JsonNode.Parse(text, documentOptions: DocumentOptions) is not JsonObject parsed)
            {
                return Unreadable("la radice non è un oggetto JSON");
            }

            root = parsed;
        }
        catch (JsonException exception)
        {
            return Unreadable($"JSON non valido: {exception.Message}");
        }

        if (!root.TryGetPropertyValue(SchemaVersionField, out var versionNode)
            || versionNode is not JsonValue versionValue
            || versionValue.GetValueKind() != JsonValueKind.Number
            || !versionValue.TryGetValue<int>(out var version)
            || version < 1)
        {
            return Unreadable($"{SchemaVersionField} manca o non è un intero positivo");
        }

        if (version > chain.CurrentVersion)
        {
            return Result<T>.Failure([new Error(newerVersionCode, $"{SchemaVersionField} {version}, il gioco legge fino alla {chain.CurrentVersion}")]);
        }

        try
        {
            chain.Apply(root, version);
        }
        catch (Exception exception)
        {
            // Un file danneggiato può rompere una migrazione, che lavora sul JSON grezzo: è un file
            // non leggibile, non un arresto del gioco.
            return Unreadable($"migrazione dalla versione {version}: {exception.Message}");
        }

        try
        {
            // La lettura tipizzata riscrive il nodo, e un testo Unicode spezzato la ferma prima di ogni convertitore:
            // chi sa che cosa può perdere senza danno lo ripara qui (SNZ-124).
            repair?.Invoke(root);
            var value = root.Deserialize<T>(JsonDefaults.Strict);
            return value is null ? Unreadable("il documento è null") : Result<T>.Success(value);
        }
        catch (Exception exception) when (exception is JsonException or InvalidOperationException or ArgumentException or FormatException)
        {
            return Unreadable(exception.Message);
        }
    }

    /// <summary>JSON indentato, con gli a capo LF su ogni macchina.</summary>
    public static string Write<T>(T value) => JsonSerializer.Serialize(value, WriteOptions) + "\n";

    private static JsonSerializerOptions CreateWriteOptions()
    {
        var options = new JsonSerializerOptions(JsonDefaults.Strict)
        {
            WriteIndented = true,
            NewLine = "\n",
        };
        options.MakeReadOnly();
        return options;
    }
}
