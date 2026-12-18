namespace Sanzen.Core.Net.Relay;

/// <summary>
/// Risposta a <c>RENEW</c> (dalla versione 3): l'affitto della partita fissa è rinnovato per tanti secondi, da quando il relay
/// risponde. Legami, numero, segreto e gettone non cambiano. Forma (12 byte): [intestazione 4][partita 4][affitto 4].
/// </summary>
public sealed record RelayRenewed(uint MatchId, uint LeaseSeconds)
{
    public const int Length = 12;

    public byte[] Encode()
    {
        var bytes = RelayWire.NewMessage(RelayMessageKind.Renewed, Length);
        RelayWire.WriteUInt32(bytes.AsSpan(4), MatchId);
        RelayWire.WriteUInt32(bytes.AsSpan(8), LeaseSeconds);
        return bytes;
    }

    public static bool TryDecode(ReadOnlySpan<byte> data, out RelayRenewed? reply)
    {
        reply = RelayWire.IsMessage(data, RelayMessageKind.Renewed, Length, Length)
            ? new RelayRenewed(RelayWire.ReadUInt32(data[4..]), RelayWire.ReadUInt32(data[8..]))
            : null;
        return reply is not null;
    }
}
