namespace Sanzen.Core.Net.Relay;

/// <summary>
/// Risposta a <c>OPEN</c>: il numero di partita e il segreto di partita (vanno nel codice d'invito), e il
/// gettone dell'ospite, che resta all'ospite e serve per <c>POLL</c>, <c>BIND</c> e <c>CLOSE</c>: chi ha
/// solo il codice d'invito non può legare né chiudere. Forma (24 byte):
/// [intestazione 4][partita 4][segreto 8][gettone 8].
/// </summary>
public sealed record RelayOpened(uint MatchId, ulong MatchSecret, ulong HostToken)
{
    public const int Length = 24;

    public byte[] Encode()
    {
        var bytes = RelayWire.NewMessage(RelayMessageKind.Opened, Length);
        RelayWire.WriteUInt32(bytes.AsSpan(4), MatchId);
        RelayWire.WriteUInt64(bytes.AsSpan(8), MatchSecret);
        RelayWire.WriteUInt64(bytes.AsSpan(16), HostToken);
        return bytes;
    }

    public static bool TryDecode(ReadOnlySpan<byte> data, out RelayOpened? reply)
    {
        reply = null;
        if (!RelayWire.IsMessage(data, RelayMessageKind.Opened, Length, Length))
        {
            return false;
        }

        reply = new RelayOpened(RelayWire.ReadUInt32(data[4..]), RelayWire.ReadUInt64(data[8..]), RelayWire.ReadUInt64(data[16..]));
        return true;
    }
}
