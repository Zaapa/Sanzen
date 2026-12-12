namespace Sanzen.Core.Net.Relay;

/// <summary>La forma comune di <see cref="RelayPoll"/>, <see cref="RelayClose"/> e <see cref="RelayRelease"/>: partita e gettone dell'ospite.</summary>
internal static class RelayHostRequest
{
    private const int UsedLength = 16;

    public static byte[] Encode(RelayMessageKind kind, uint matchId, ulong hostToken)
    {
        var bytes = RelayWire.NewRequest(kind);
        RelayWire.WriteUInt32(bytes.AsSpan(4), matchId);
        RelayWire.WriteUInt64(bytes.AsSpan(8), hostToken);
        return bytes;
    }

    public static bool TryDecode(ReadOnlySpan<byte> data, RelayMessageKind kind, out uint matchId, out ulong hostToken)
    {
        matchId = 0;
        hostToken = 0;
        if (!RelayWire.IsMessage(data, kind, RelayWire.RequestLength, UsedLength))
        {
            return false;
        }

        matchId = RelayWire.ReadUInt32(data[4..]);
        hostToken = RelayWire.ReadUInt64(data[8..]);
        return true;
    }
}
