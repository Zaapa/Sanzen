namespace Sanzen.Core.Net.Relay;

/// <summary>
/// <c>BIND</c>: dal socket ENet dell'ospite alla porta di legame <see cref="Port"/> del relay, per ogni
/// porta che <c>POLL</c> dà in attesa. Apre il NAT dell'ospite verso quella porta e dice al relay dove sta
/// l'ospite; da lì il relay inoltra. Porta il segreto di partita (RELAY.md §3.1) e il gettone
/// dell'ospite: chi ha solo il codice d'invito non può prendere il posto dell'ospite. Senza risposta.
/// Forma (64 byte): [intestazione 4][partita 4][segreto 8][gettone 8][porta 2][zeri].
/// </summary>
public sealed record RelayBind(uint MatchId, ulong MatchSecret, ulong HostToken, int Port)
{
    private const int UsedLength = 26;

    public byte[] Encode()
    {
        if (Port is <= 0 or > ushort.MaxValue)
        {
            throw new ArgumentOutOfRangeException(nameof(Port), Port, "La porta va da 1 a 65535.");
        }

        var bytes = RelayWire.NewRequest(RelayMessageKind.Bind);
        RelayWire.WriteUInt32(bytes.AsSpan(4), MatchId);
        RelayWire.WriteUInt64(bytes.AsSpan(8), MatchSecret);
        RelayWire.WriteUInt64(bytes.AsSpan(16), HostToken);
        bytes[24] = (byte)(Port >> 8);
        bytes[25] = (byte)(Port & 0xFF);
        return bytes;
    }

    public static bool TryDecode(ReadOnlySpan<byte> data, out RelayBind? request)
    {
        request = null;
        if (!RelayWire.IsMessage(data, RelayMessageKind.Bind, RelayWire.RequestLength, UsedLength))
        {
            return false;
        }

        var port = (data[24] << 8) | data[25];
        if (port == 0)
        {
            return false;
        }

        request = new RelayBind(RelayWire.ReadUInt32(data[4..]), RelayWire.ReadUInt64(data[8..]), RelayWire.ReadUInt64(data[16..]), port);
        return true;
    }
}
