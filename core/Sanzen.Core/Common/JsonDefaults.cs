using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace Sanzen.Core.Common;

/// <summary>
/// Le opzioni JSON comuni, severe (ARCHITETTURA §11.2): chiavi camelCase con maiuscole e minuscole
/// esatte, campo sconosciuto = errore, parametro obbligatorio del costruttore mancante = errore,
/// <c>null</c> solo dove il record lo ammette, niente commenti, virgole in coda, chiavi ripetute o
/// numeri scritti come testo. Sono di sola lettura.
/// </summary>
public static class JsonDefaults
{
    public static JsonSerializerOptions Strict { get; } = CreateStrict();

    private static JsonSerializerOptions CreateStrict()
    {
        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = false,
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
            RespectRequiredConstructorParameters = true,
            RespectNullableAnnotations = true,
            AllowDuplicateProperties = false,
            AllowTrailingCommas = false,
            ReadCommentHandling = JsonCommentHandling.Disallow,
            NumberHandling = JsonNumberHandling.Strict,
            TypeInfoResolver = new DefaultJsonTypeInfoResolver(),
        };
        options.MakeReadOnly();
        return options;
    }
}
