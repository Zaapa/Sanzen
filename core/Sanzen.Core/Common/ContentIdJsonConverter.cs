using System.Text.Json;
using System.Text.Json.Serialization;

namespace Sanzen.Core.Common;

/// <summary>
/// Il convertitore comune degli ID tipizzati: in JSON un ID è una stringa, anche come chiave di un
/// dizionario. Il formato dell'ID lo controlla la validazione del caricamento, non il convertitore.
/// </summary>
public sealed class ContentIdJsonConverter<TId> : JsonConverter<TId>
    where TId : struct, IContentId<TId>
{
    public override TId Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.String)
        {
            throw new JsonException($"An ID must be a JSON string, found {reader.TokenType}.");
        }

        return TId.FromValue(reader.GetString()!);
    }

    public override void Write(Utf8JsonWriter writer, TId value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value.Value);

    public override TId ReadAsPropertyName(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        TId.FromValue(reader.GetString()!);

    public override void WriteAsPropertyName(Utf8JsonWriter writer, TId value, JsonSerializerOptions options) =>
        writer.WritePropertyName(value.Value);
}
