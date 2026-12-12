namespace Sanzen.Core.Net.Relay;

/// <summary>
/// <c>JOIN</c>: dal socket ENet del client (<c>ENetConnection.socket_send</c>) alla porta client del
/// relay, subito dopo aver creato il peer ENet. Il relay lega quell'<c>ip:porta</c> a una porta di
/// legame; non risponde. Un <c>JOIN</c> ripetuto da un client già legato non si inoltra.
/// Forma (64 byte): [intestazione 4][partita 4][segreto 8][zeri].
/// </summary>
public sealed record RelayJoin(uint MatchId, ulong MatchSecret)
{
    private const int UsedLength = 16;

    public byte[] Encode()
    {
        var bytes = RelayWire.NewRequest(RelayMessageKind.Join);
        RelayWire.WriteUInt32(bytes.AsSpan(4), MatchId);
        RelayWire.WriteUInt64(bytes.AsSpan(8), MatchSecret);
        return bytes;
    }

    public static bool TryDecode(ReadOnlySpan<byte> data, out RelayJoin? request)
    {
        request = RelayWire.IsMessage(data, RelayMessageKind.Join, RelayWire.RequestLength, UsedLength)
            ? new RelayJoin(RelayWire.ReadUInt32(data[4..]), RelayWire.ReadUInt64(data[8..]))
            : null;
        return request is not null;
    }
}
