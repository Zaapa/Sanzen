namespace Sanzen.Core.Net.Relay;

/// <summary>
/// Risposta a <c>PROBE</c>: la versione del protocollo del relay. Forma (8 byte): [intestazione 4, col
/// quarto byte = versione del relay][zeri 4]. Si legge qualunque sia la versione.
/// </summary>
public sealed record RelayProbeReply(byte RelayVersion)
{
    public const int Length = 8;

    public byte[] Encode()
    {
        var bytes = RelayWire.NewMessage(RelayMessageKind.ProbeReply, Length);
        bytes[3] = RelayVersion;
        return bytes;
    }

    public static bool TryDecode(ReadOnlySpan<byte> data, out RelayProbeReply? reply)
    {
        reply = data.Length == Length && RelayWire.HasMagic(data) && data[2] == (byte)RelayMessageKind.ProbeReply
            && !data[RelayWire.HeaderLength..].ContainsAnyExcept((byte)0)
            ? new RelayProbeReply(data[3])
            : null;
        return reply is not null;
    }
}
