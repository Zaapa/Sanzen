using System.Text.Json;

namespace Sanzen.Core.Data.Loading;

/// <summary>
/// Ciò che i file di dati hanno in comune nella lettura severa (ARCHITETTURA §11.2): le opzioni del
/// documento JSON (niente commenti, virgole in coda, chiavi ripetute) e il campo di un errore del
/// serializzatore, dal suo percorso JSON.
/// </summary>
internal static class StrictJson
{
    public static JsonDocumentOptions DocumentOptions { get; } = new()
    {
        AllowTrailingCommas = false,
        CommentHandling = JsonCommentHandling.Disallow,
        AllowDuplicateProperties = false,
    };

    /// <summary>Il campo nominato da un percorso JSON: <c>$.loot[0].chance</c> diventa <c>loot[0].chance</c>.</summary>
    public static string FieldOf(string? jsonPath) => jsonPath switch
    {
        null or "$" => string.Empty,
        _ when jsonPath.StartsWith("$.", StringComparison.Ordinal) => jsonPath[2..],
        _ => jsonPath.TrimStart('$'),
    };
}
