namespace Sanzen.Core.Net.Relay;

/// <summary>
/// Risposta a <c>POLL</c>: le porte di legame dei client che hanno mandato <c>JOIN</c> e aspettano il
/// <c>BIND</c> dell'ospite. Forma (24 byte): [intestazione 4][quante 1][porte, 2 byte ciascuna, al più 8][zeri].
/// </summary>
public sealed record RelayPending(IReadOnlyList<int> Ports)
{
    public const int Length = 24;

    /// <summary>Quante porte stanno in una risposta: il limite dei legami per partita non lo supera.</summary>
    public const int MaxPorts = 8;

    public byte[] Encode()
    {
        if (Ports.Count > MaxPorts)
        {
            throw new InvalidOperationException($"Al più {MaxPorts} porte in attesa.");
        }

        var bytes = RelayWire.NewMessage(RelayMessageKind.Pending, Length);
        bytes[4] = (byte)Ports.Count;
        for (var i = 0; i < Ports.Count; i++)
        {
            if (Ports[i] is <= 0 or > ushort.MaxValue)
            {
                throw new InvalidOperationException("Una porta va da 1 a 65535.");
            }

            bytes[5 + (2 * i)] = (byte)(Ports[i] >> 8);
            bytes[6 + (2 * i)] = (byte)(Ports[i] & 0xFF);
        }

        return bytes;
    }

    public static bool TryDecode(ReadOnlySpan<byte> data, out RelayPending? reply)
    {
        reply = null;
        if (data.Length != Length || data[4] > MaxPorts
            || !RelayWire.IsMessage(data, RelayMessageKind.Pending, Length, 5 + (2 * data[4])))
        {
            return false;
        }

        var ports = new int[data[4]];
        for (var i = 0; i < ports.Length; i++)
        {
            ports[i] = (data[5 + (2 * i)] << 8) | data[6 + (2 * i)];
            if (ports[i] == 0)
            {
                return false;
            }
        }

        reply = new RelayPending(ports);
        return true;
    }
}
