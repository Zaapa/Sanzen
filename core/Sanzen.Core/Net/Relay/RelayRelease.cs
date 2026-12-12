namespace Sanzen.Core.Net.Relay;

/// <summary>
/// <c>RELEASE</c>, dal canale di controllo dell'ospite (dalla versione 2 del protocollo del relay, SNZ-74):
/// il client legato sulla porta <see cref="Port"/> non c'è più (rifiutato dall'ospite, uscito o caduto), e
/// il relay libera subito il legame invece di aspettare i 30 s d'inattività. Porta il gettone dell'ospite:
/// chi ha solo il codice d'invito non può staccare i client altrui. Il relay libera solo un legame già
/// legato col <c>BIND</c> e di quella partita. Forma (64 byte): [intestazione 4][partita 4][gettone 8][porta 2][zeri].
/// </summary>
public sealed record RelayRelease(uint MatchId, ulong HostToken, int Port)
{
    private const int UsedLength = 18;

    public byte[] Encode()
    {
        if (Port is <= 0 or > ushort.MaxValue)
        {
            throw new ArgumentOutOfRangeException(nameof(Port), Port, "La porta va da 1 a 65535.");
        }

        var bytes = RelayHostRequest.Encode(RelayMessageKind.Release, MatchId, HostToken);
        bytes[16] = (byte)(Port >> 8);
        bytes[17] = (byte)(Port & 0xFF);
        return bytes;
    }

    public static bool TryDecode(ReadOnlySpan<byte> data, out RelayRelease? request)
    {
        request = null;
        if (!RelayWire.IsMessage(data, RelayMessageKind.Release, RelayWire.RequestLength, UsedLength))
        {
            return false;
        }

        var port = (data[16] << 8) | data[17];
        if (port == 0)
        {
            return false;
        }

        request = new RelayRelease(RelayWire.ReadUInt32(data[4..]), RelayWire.ReadUInt64(data[8..]), port);
        return true;
    }
}
