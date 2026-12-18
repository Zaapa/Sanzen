using System.Buffers.Binary;
using System.Security.Cryptography;

namespace Sanzen.Core.Net.Relay;

/// <summary>
/// <c>CLAIM</c> e <c>RENEW</c> (dalla versione 3, SNZ-295; docs/proposte/SERVER_DEDICATO.md §6.4): il server dedicato apre la partita
/// fissa della configurazione del relay, o ne rinnova l'affitto. La chiave del server non viaggia: la richiesta porta un nonce,
/// l'istante (secondi Unix) e l'HMAC-SHA256 della chiave del server sui primi 32 byte, intestazione compresa, quindi anche sul
/// <b>tipo</b>: una firma di <c>CLAIM</c> non vale per <c>RENEW</c> né per <c>OPEN</c> (S-3). <c>CLAIM</c> ha il gettone a zero;
/// <c>RENEW</c> porta il gettone che il <c>CLAIM</c> ha dato.
/// Forma (64 byte): [intestazione 4][partita 4][gettone 8][nonce 8][istante 8][HMAC 32].
/// </summary>
public sealed record RelayFixedRequest(RelayMessageKind Kind, uint MatchId, ulong HostToken, ulong Nonce, long UnixSeconds, ReadOnlyMemory<byte> Mac)
{
    /// <summary>La chiave del server: 128 bit, come quella del gruppo.</summary>
    public const int ServerKeyLength = RelayOpenRequest.GroupKeyLength;

    private const int SignedLength = 32;
    private const int MacLength = 32;

    /// <summary><c>CLAIM</c> firmato con la chiave del server; nonce e istante li sceglie chi chiama.</summary>
    public static RelayFixedRequest Claim(ReadOnlySpan<byte> serverKey, uint matchId, ulong nonce, long unixSeconds) =>
        Create(RelayMessageKind.Claim, serverKey, matchId, 0, nonce, unixSeconds);

    /// <summary><c>RENEW</c> col gettone corrente, firmato con la chiave del server.</summary>
    public static RelayFixedRequest Renew(ReadOnlySpan<byte> serverKey, uint matchId, ulong hostToken, ulong nonce, long unixSeconds) =>
        Create(RelayMessageKind.Renew, serverKey, matchId, hostToken, nonce, unixSeconds);

    public byte[] Encode()
    {
        if (Mac.Length != MacLength)
        {
            throw new InvalidOperationException("L'HMAC è di 32 byte.");
        }

        var bytes = Layout(Kind, MatchId, HostToken, Nonce, UnixSeconds);
        Mac.Span.CopyTo(bytes.AsSpan(SignedLength));
        return bytes;
    }

    /// <summary>
    /// Un <c>CLAIM</c> o un <c>RENEW</c> della versione corrente, del tipo dato: 64 byte, un <c>CLAIM</c> col gettone a zero, il
    /// numero della partita diverso da zero. <c>false</c> per tutto il resto.
    /// </summary>
    public static bool TryDecode(ReadOnlySpan<byte> data, RelayMessageKind kind, out RelayFixedRequest? request)
    {
        request = null;
        if (kind is not (RelayMessageKind.Claim or RelayMessageKind.Renew)
            || !RelayWire.IsMessage(data, kind, RelayWire.RequestLength, RelayWire.RequestLength))
        {
            return false;
        }

        var matchId = RelayWire.ReadUInt32(data[4..]);
        var token = RelayWire.ReadUInt64(data[8..]);
        if (matchId == 0 || (kind == RelayMessageKind.Claim && token != 0))
        {
            return false;
        }

        request = new RelayFixedRequest(
            kind,
            matchId,
            token,
            RelayWire.ReadUInt64(data[16..]),
            BinaryPrimitives.ReadInt64BigEndian(data[24..32]),
            data[SignedLength..(SignedLength + MacLength)].ToArray());
        return true;
    }

    /// <summary>Se l'HMAC è quello della chiave data, sul tipo, il numero, il gettone, il nonce e l'istante (confronto a tempo costante).</summary>
    public bool IsSignedWith(ReadOnlySpan<byte> serverKey) =>
        Mac.Length == MacLength
        && CryptographicOperations.FixedTimeEquals(Sign(serverKey, Layout(Kind, MatchId, HostToken, Nonce, UnixSeconds)), Mac.Span);

    private static RelayFixedRequest Create(RelayMessageKind kind, ReadOnlySpan<byte> serverKey, uint matchId, ulong hostToken, ulong nonce, long unixSeconds)
    {
        var bytes = Layout(kind, matchId, hostToken, nonce, unixSeconds);
        return new RelayFixedRequest(kind, matchId, hostToken, nonce, unixSeconds, Sign(serverKey, bytes));
    }

    private static byte[] Layout(RelayMessageKind kind, uint matchId, ulong hostToken, ulong nonce, long unixSeconds)
    {
        var bytes = RelayWire.NewRequest(kind);
        RelayWire.WriteUInt32(bytes.AsSpan(4), matchId);
        RelayWire.WriteUInt64(bytes.AsSpan(8), hostToken);
        RelayWire.WriteUInt64(bytes.AsSpan(16), nonce);
        BinaryPrimitives.WriteInt64BigEndian(bytes.AsSpan(24, 8), unixSeconds);
        return bytes;
    }

    private static byte[] Sign(ReadOnlySpan<byte> serverKey, byte[] layout)
    {
        if (serverKey.Length != ServerKeyLength)
        {
            throw new ArgumentException("La chiave del server è di 16 byte.", nameof(serverKey));
        }

        return HMACSHA256.HashData(serverKey, layout.AsSpan(0, SignedLength));
    }
}
