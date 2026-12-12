namespace Sanzen.Core.Net.Relay;

/// <summary>Risposta a <c>CLOSE</c>: la partita è chiusa. Forma (8 byte): [intestazione 4][partita 4].</summary>
public sealed record RelayClosed(uint MatchId)
{
    public const int Length = 8;

    public byte[] Encode()
    {
        var bytes = RelayWire.NewMessage(RelayMessageKind.Closed, Length);
        RelayWire.WriteUInt32(bytes.AsSpan(4), MatchId);
        return bytes;
    }

    public static bool TryDecode(ReadOnlySpan<byte> data, out RelayClosed? reply)
    {
        reply = RelayWire.IsMessage(data, RelayMessageKind.Closed, Length, Length) ? new RelayClosed(RelayWire.ReadUInt32(data[4..])) : null;
        return reply is not null;
    }
}
