namespace Sanzen.Core.Net.Relay;

/// <summary>
/// Risposta a <c>CLAIM</c> (dalla versione 3): il numero e il segreto della partita fissa (dalla configurazione del relay, quindi
/// sempre gli stessi: il codice d'invito del server non cambia), un gettone dell'ospite nuovo e la durata dell'affitto in secondi,
/// contata da quando il relay risponde. Forma (28 byte): [intestazione 4][partita 4][segreto 8][gettone 8][affitto 4].
/// </summary>
public sealed record RelayClaimed(uint MatchId, ulong MatchSecret, ulong HostToken, uint LeaseSeconds)
{
    public const int Length = 28;

    public byte[] Encode()
    {
        var bytes = RelayWire.NewMessage(RelayMessageKind.Claimed, Length);
        RelayWire.WriteUInt32(bytes.AsSpan(4), MatchId);
        RelayWire.WriteUInt64(bytes.AsSpan(8), MatchSecret);
        RelayWire.WriteUInt64(bytes.AsSpan(16), HostToken);
        RelayWire.WriteUInt32(bytes.AsSpan(24), LeaseSeconds);
        return bytes;
    }

    public static bool TryDecode(ReadOnlySpan<byte> data, out RelayClaimed? reply)
    {
        reply = RelayWire.IsMessage(data, RelayMessageKind.Claimed, Length, Length)
            ? new RelayClaimed(RelayWire.ReadUInt32(data[4..]), RelayWire.ReadUInt64(data[8..]), RelayWire.ReadUInt64(data[16..]), RelayWire.ReadUInt32(data[24..]))
            : null;
        return reply is not null;
    }
}
