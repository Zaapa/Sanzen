namespace Sanzen.Core.Net.Relay;

/// <summary>
/// Risposta a <c>RELEASE</c>: la porta <see cref="Port"/> della partita non ha più un legame (liberato ora o
/// già prima); l'ospite smette di ripetere la richiesta. Forma (12 byte): [intestazione 4][partita 4][porta 2][zeri 2].
/// </summary>
public sealed record RelayReleased(uint MatchId, int Port)
{
    public const int Length = 12;

    public byte[] Encode()
    {
        if (Port is <= 0 or > ushort.MaxValue)
        {
            throw new ArgumentOutOfRangeException(nameof(Port), Port, "La porta va da 1 a 65535.");
        }

        var bytes = RelayWire.NewMessage(RelayMessageKind.Released, Length);
        RelayWire.WriteUInt32(bytes.AsSpan(4), MatchId);
        bytes[8] = (byte)(Port >> 8);
        bytes[9] = (byte)(Port & 0xFF);
        return bytes;
    }

    public static bool TryDecode(ReadOnlySpan<byte> data, out RelayReleased? reply)
    {
        reply = null;
        if (!RelayWire.IsMessage(data, RelayMessageKind.Released, Length, 10))
        {
            return false;
        }

        var port = (data[8] << 8) | data[9];
        if (port == 0)
        {
            return false;
        }

        reply = new RelayReleased(RelayWire.ReadUInt32(data[4..]), port);
        return true;
    }
}
