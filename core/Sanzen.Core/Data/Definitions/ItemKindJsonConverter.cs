using System.Text.Json;
using System.Text.Json.Serialization;

namespace Sanzen.Core.Data.Definitions;

/// <summary>
/// <see cref="ItemKind"/> come testo minuscolo (<c>"weapon"</c>); un numero o un nome che l'elenco non ha è
/// un valore non valido.
/// </summary>
internal sealed class ItemKindJsonConverter : JsonStringEnumConverter<ItemKind>
{
    public ItemKindJsonConverter()
        : base(JsonNamingPolicy.SnakeCaseLower, allowIntegerValues: false)
    {
    }
}
