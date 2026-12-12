using System.Text.Json;
using System.Text.Json.Serialization;

namespace Sanzen.Core.Data.Definitions;

/// <summary>
/// Un elenco chiuso dei dati come testo in snake_case minuscolo (<c>"max_health"</c>, <c>"melee_arc"</c>),
/// come gli identificatori (ARCHITETTURA §8.1); un numero o un nome che l'elenco non ha è un valore non valido.
/// </summary>
internal sealed class SnakeCaseEnumConverter<TEnum> : JsonStringEnumConverter<TEnum>
    where TEnum : struct, Enum
{
    public SnakeCaseEnumConverter()
        : base(JsonNamingPolicy.SnakeCaseLower, allowIntegerValues: false)
    {
    }
}
