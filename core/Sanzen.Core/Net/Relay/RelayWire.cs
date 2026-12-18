using System.Buffers.Binary;

namespace Sanzen.Core.Net.Relay;

/// <summary>
/// La forma comune dei messaggi del relay (RELAY.md §3.1 e §5.1, A-27), usata dal gioco e da
/// <c>relay/</c>. Ogni messaggio comincia con quattro byte: <c>S</c>, <c>N</c>, il tipo
/// (<see cref="RelayMessageKind"/>) e la versione del protocollo del relay. Per ENet i primi due byte
/// (0x53 0x4E) sono un'intestazione col peerID 846, più alto dei posti di ogni ospite del gioco e
/// diverso da 0xFFF: un socket ENet che riceve un messaggio del relay lo scarta senza leggerlo (prova
/// R-1, docs/prove/relay-prova.md). Le richieste sono lunghe sempre <see cref="RequestLength"/> byte,
/// col riempimento a zero; ogni risposta è più corta (nessuna amplificazione). Numeri big-endian.
/// </summary>
public static class RelayWire
{
    /// <summary>
    /// La versione del protocollo del relay, distinta da <c>protocolVersion</c> del gioco. 2 dalla SNZ-74
    /// (<c>RELEASE</c>, <c>ASK</c> e il rifiuto <see cref="RelayRefusalCode.MatchFull"/>); 3 dalla SNZ-295 (<c>CLAIM</c>, <c>RENEW</c>,
    /// le loro risposte e il rifiuto <see cref="RelayRefusalCode.TakenOver"/>: la partita fissa del server dedicato). I messaggi di
    /// prima non cambiano forma.
    /// </summary>
    public const byte ProtocolVersion = 3;

    /// <summary>La lunghezza di ogni richiesta (controllo, <c>JOIN</c>, <c>BIND</c>).</summary>
    public const int RequestLength = 64;

    public const int HeaderLength = 4;

    public const byte Magic0 = (byte)'S';
    public const byte Magic1 = (byte)'N';

    /// <summary>Se il datagramma comincia come un messaggio del relay (un datagramma ENet del gioco no).</summary>
    public static bool HasMagic(ReadOnlySpan<byte> data) =>
        data.Length >= 2 && data[0] == Magic0 && data[1] == Magic1;

    /// <summary>
    /// Il tipo e la versione di una richiesta: lunga esattamente <see cref="RequestLength"/> byte e col
    /// prefisso <c>SN</c>; <c>false</c> per tutto il resto.
    /// </summary>
    public static bool TryReadRequestHeader(ReadOnlySpan<byte> data, out RelayMessageKind kind, out byte version)
    {
        kind = default;
        version = 0;
        if (data.Length != RequestLength || !HasMagic(data))
        {
            return false;
        }

        kind = (RelayMessageKind)data[2];
        version = data[3];
        return true;
    }

    /// <summary>Una richiesta vuota del tipo dato, con l'intestazione della versione corrente.</summary>
    internal static byte[] NewRequest(RelayMessageKind kind) => NewMessage(kind, RequestLength);

    internal static byte[] NewMessage(RelayMessageKind kind, int length)
    {
        var bytes = new byte[length];
        bytes[0] = Magic0;
        bytes[1] = Magic1;
        bytes[2] = (byte)kind;
        bytes[3] = ProtocolVersion;
        return bytes;
    }

    /// <summary>
    /// Vero se <paramref name="data"/> è un messaggio del tipo dato, della versione corrente, lungo
    /// <paramref name="length"/> byte, coi byte da <paramref name="paddingFrom"/> in poi tutti a zero
    /// (una forma sola per messaggio).
    /// </summary>
    internal static bool IsMessage(ReadOnlySpan<byte> data, RelayMessageKind kind, int length, int paddingFrom) =>
        data.Length == length
        && HasMagic(data)
        && data[2] == (byte)kind
        && data[3] == ProtocolVersion
        && !data[paddingFrom..].ContainsAnyExcept((byte)0);

    internal static void WriteUInt32(Span<byte> target, uint value) => BinaryPrimitives.WriteUInt32BigEndian(target, value);

    internal static void WriteUInt64(Span<byte> target, ulong value) => BinaryPrimitives.WriteUInt64BigEndian(target, value);

    internal static uint ReadUInt32(ReadOnlySpan<byte> source) => BinaryPrimitives.ReadUInt32BigEndian(source);

    internal static ulong ReadUInt64(ReadOnlySpan<byte> source) => BinaryPrimitives.ReadUInt64BigEndian(source);
}
