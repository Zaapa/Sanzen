using System.Text.Json;
using Sanzen.Core.Common;

namespace Sanzen.Core.Net.Protocol;

/// <summary>
/// La forma di un messaggio di rete (ARCHITETTURA §11.5): un byte col numero di tipo stabile, poi il
/// record in JSON UTF-8 con le opzioni severe di <see cref="JsonDefaults"/>. Un messaggio troppo
/// lungo, di un altro tipo o che non si legge vale <c>null</c>: chi lo riceve lo scarta.
/// </summary>
public static class NetMessage
{
    /// <summary>Il tetto di un messaggio dell'ingresso, in byte.</summary>
    public const int MaxLength = 4096;

    public static byte[] Write<T>(byte type, T message)
    {
        var json = JsonSerializer.SerializeToUtf8Bytes(message, JsonDefaults.Strict);
        var bytes = new byte[json.Length + 1];
        bytes[0] = type;
        json.CopyTo(bytes, 1);
        return bytes;
    }

    /// <summary>
    /// Il tetto di un messaggio del personaggio (T-011), in byte: un inventario intero ci sta largamente.
    /// I messaggi dell'ingresso restano sotto <see cref="MaxLength"/>.
    /// </summary>
    public const int MaxCharacterLength = 65536;

    public static T? Read<T>(byte type, byte[]? data)
        where T : class => Read<T>(type, data, MaxLength);

    public static T? Read<T>(byte type, byte[]? data, int maxLength)
        where T : class
    {
        if (data is null || data.Length < 2 || data.Length > maxLength || data[0] != type)
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<T>(data.AsSpan(1), JsonDefaults.Strict);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
