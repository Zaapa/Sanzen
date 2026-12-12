namespace Sanzen.Core.Net.Relay;

/// <summary>
/// Il rifiuto di una richiesta di controllo ben formata (a un pacchetto non valido il relay non risponde).
/// Forma (8 byte): [intestazione 4, col quarto byte = versione del relay][codice 1][zeri 3]. Si legge
/// qualunque sia la versione, perché il rifiuto <see cref="RelayRefusalCode.VersionMismatch"/> arriva
/// proprio da un relay di un'altra versione.
/// </summary>
public sealed record RelayRefusal(RelayRefusalCode Code, byte RelayVersion = RelayWire.ProtocolVersion)
{
    public const int Length = 8;

    public byte[] Encode()
    {
        var bytes = RelayWire.NewMessage(RelayMessageKind.Refused, Length);
        bytes[3] = RelayVersion;
        bytes[4] = (byte)Code;
        return bytes;
    }

    public static bool TryDecode(ReadOnlySpan<byte> data, out RelayRefusal? reply)
    {
        reply = null;
        if (data.Length != Length || !RelayWire.HasMagic(data) || data[2] != (byte)RelayMessageKind.Refused
            || !Enum.IsDefined((RelayRefusalCode)data[4]) || data[5..].ContainsAnyExcept((byte)0))
        {
            return false;
        }

        reply = new RelayRefusal((RelayRefusalCode)data[4], data[3]);
        return true;
    }
}
