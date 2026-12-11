using System.Reflection;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Data.Validation;

namespace Sanzen.Core.Data.Localization;

/// <summary>I controlli che la tabella abbia tutti i testi che il gioco chiede (T-003): ogni riga dice che cosa manca.</summary>
public static class TranslationCheck
{
    public const string ContentErrorsTitleKey = "boot.content_errors.title";

    /// <summary>I codici di <see cref="ContentErrorCodes"/>, ognuno col suo <c>error.content.&lt;codice&gt;</c>.</summary>
    public static IReadOnlyList<string> ContentErrorCodeValues { get; } =
    [
        .. typeof(ContentErrorCodes)
            .GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)
            .Where(field => field.IsLiteral && field.FieldType == typeof(string))
            .Select(field => (string)field.GetRawConstantValue()!)
            .Order(StringComparer.Ordinal),
    ];

    /// <summary>Per ogni definizione di ogni registro, le chiavi senza testo in una lingua: «tipo, ID, lingua, chiave».</summary>
    public static IReadOnlyList<string> MissingContentTexts(TranslationTable table, ContentDb db) =>
        [
            .. from key in ContentTextKeys.For(db)
               from language in Languages.Supported
               where !table.Has(key.Key, language)
               select $"{key.Type} {key.Id}: manca il testo in {language} ({key.Key})",
        ];

    /// <summary>Il titolo della schermata degli errori dei dati e un testo per ogni codice di errore, in ogni lingua.</summary>
    public static IReadOnlyList<string> MissingContentErrorTexts(TranslationTable table) =>
        [
            .. from key in new[] { ContentErrorsTitleKey }.Concat(ContentErrorCodeValues.Select(code => $"error.content.{code}"))
               from language in Languages.Supported
               where !table.Has(key, language)
               select $"manca il testo in {language} ({key})",
        ];
}
