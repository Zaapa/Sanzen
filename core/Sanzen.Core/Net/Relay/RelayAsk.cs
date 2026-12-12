namespace Sanzen.Core.Net.Relay;

/// <summary>
/// <c>ASK</c>, dal client al canale di controllo (dalla versione 2 del protocollo del relay, SNZ-74): il
/// <c>JOIN</c> non ha risposta, e un socket ENet non legge i messaggi del relay; se l'ingresso non si è
/// ancora collegato, il client chiede dal socket del <c>PROBE</c> se il relay ha rifiutato il suo
/// <c>JOIN</c> perché la partita ha tutti i legami. Il relay risponde solo col rifiuto
/// <see cref="RelayRefusalCode.MatchFull"/>, e solo se la partita e il segreto tornano e da quell'indirizzo è
/// arrivato da poco un <c>JOIN</c> rifiutato per partita al completo; in ogni altro caso tace (nessun oracolo
/// sul segreto). Forma (64 byte): [intestazione 4][partita 4][segreto 8][zeri].
/// </summary>
public sealed record RelayAsk(uint MatchId, ulong MatchSecret)
{
    private const int UsedLength = 16;

    public byte[] Encode()
    {
        var bytes = RelayWire.NewRequest(RelayMessageKind.Ask);
        RelayWire.WriteUInt32(bytes.AsSpan(4), MatchId);
        RelayWire.WriteUInt64(bytes.AsSpan(8), MatchSecret);
        return bytes;
    }

    public static bool TryDecode(ReadOnlySpan<byte> data, out RelayAsk? request)
    {
        request = RelayWire.IsMessage(data, RelayMessageKind.Ask, RelayWire.RequestLength, UsedLength)
            ? new RelayAsk(RelayWire.ReadUInt32(data[4..]), RelayWire.ReadUInt64(data[8..]))
            : null;
        return request is not null;
    }
}
