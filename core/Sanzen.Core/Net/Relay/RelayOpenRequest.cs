using System.Buffers.Binary;
using System.Security.Cryptography;

namespace Sanzen.Core.Net.Relay;

/// <summary>
/// <c>OPEN</c>: l'ospite chiede al relay una partita (RELAY.md §5.1). La chiave del gruppo non viaggia:
/// la richiesta porta un nonce, l'istante (secondi Unix) e l'HMAC-SHA256 della chiave sui primi 28 byte.
/// Forma (64 byte): [intestazione 4][nonce 16][istante 8][HMAC 32][zeri 4].
/// </summary>
public sealed record RelayOpenRequest(UInt128 Nonce, long UnixSeconds, ReadOnlyMemory<byte> Mac)
{
    /// <summary>La chiave del gruppo: 128 bit.</summary>
    public const int GroupKeyLength = 16;

    private const int SignedLength = 28;
    private const int MacLength = 32;

    /// <summary>La richiesta firmata con la chiave del gruppo; nonce e istante li sceglie chi chiama.</summary>
    public static RelayOpenRequest Create(ReadOnlySpan<byte> groupKey, UInt128 nonce, long unixSeconds)
    {
        var bytes = Layout(nonce, unixSeconds);
        return new RelayOpenRequest(nonce, unixSeconds, Sign(groupKey, bytes));
    }

    public byte[] Encode()
    {
        if (Mac.Length != MacLength)
        {
            throw new InvalidOperationException("L'HMAC è di 32 byte.");
        }

        var bytes = Layout(Nonce, UnixSeconds);
        Mac.Span.CopyTo(bytes.AsSpan(SignedLength));
        return bytes;
    }

    public static bool TryDecode(ReadOnlySpan<byte> data, out RelayOpenRequest? request)
    {
        request = null;
        if (!RelayWire.IsMessage(data, RelayMessageKind.Open, RelayWire.RequestLength, SignedLength + MacLength))
        {
            return false;
        }

        request = new RelayOpenRequest(
            BinaryPrimitives.ReadUInt128BigEndian(data[4..20]),
            BinaryPrimitives.ReadInt64BigEndian(data[20..28]),
            data[SignedLength..(SignedLength + MacLength)].ToArray());
        return true;
    }

    /// <summary>Se l'HMAC è quello della chiave data (confronto a tempo costante).</summary>
    public bool IsSignedWith(ReadOnlySpan<byte> groupKey) =>
        Mac.Length == MacLength
        && CryptographicOperations.FixedTimeEquals(Sign(groupKey, Layout(Nonce, UnixSeconds)), Mac.Span);

    private static byte[] Layout(UInt128 nonce, long unixSeconds)
    {
        var bytes = RelayWire.NewRequest(RelayMessageKind.Open);
        BinaryPrimitives.WriteUInt128BigEndian(bytes.AsSpan(4, 16), nonce);
        BinaryPrimitives.WriteInt64BigEndian(bytes.AsSpan(20, 8), unixSeconds);
        return bytes;
    }

    private static byte[] Sign(ReadOnlySpan<byte> groupKey, byte[] layout)
    {
        if (groupKey.Length != GroupKeyLength)
        {
            throw new ArgumentException("La chiave del gruppo è di 16 byte.", nameof(groupKey));
        }

        return HMACSHA256.HashData(groupKey, layout.AsSpan(0, SignedLength));
    }
}
