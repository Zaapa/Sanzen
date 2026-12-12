using System.Buffers.Binary;

namespace Sanzen.Prova.Relay;

/// <summary>
/// I messaggi del relay di PROVA (R-1), non il formato di R-2. Tutti cominciano con «SNZ»: per ENet i
/// primi due byte (0x53 0x4E) sono un'intestazione con peerID 0x34E (846), più alto del numero di peer
/// di un ospite del gioco, quindi un ENet che li riceve li scarta senza guardarli.
/// <list type="bullet">
/// <item><c>JOIN</c> = "SNZJ" + partita (u32 BE) + segreto (8 byte): 16 byte, dal socket ENet del client;</item>
/// <item><c>BIND</c> = "SNZB" + partita + segreto + porta del legame (u16 BE): 18 byte, dal socket ENet dell'ospite;</item>
/// <item><c>POLL</c> = "SNZQ" + partita + segreto: 16 byte, dal canale di controllo dell'ospite;</item>
/// <item>risposta = "SNZP" + le porte in attesa di <c>BIND</c> (u16 BE ciascuna).</item>
/// </list>
/// </summary>
public static class RelayMessages
{
    public const int JoinLength = 16;
    public const int BindLength = 18;
    public const int PollLength = 16;

    public static bool IsKind(ReadOnlySpan<byte> data, char kind) =>
        data.Length >= 4 && data[0] == (byte)'S' && data[1] == (byte)'N' && data[2] == (byte)'Z' && data[3] == (byte)kind;

    /// <summary>Vero se partita e segreto (dal byte 4) sono quelli giusti.</summary>
    public static bool HasCredentials(ReadOnlySpan<byte> data, uint match, ReadOnlySpan<byte> secret) =>
        data.Length >= 16 && BinaryPrimitives.ReadUInt32BigEndian(data[4..8]) == match && data[8..16].SequenceEqual(secret);

    public static int BindPort(ReadOnlySpan<byte> data) => BinaryPrimitives.ReadUInt16BigEndian(data[16..18]);

    public static byte[] PollReply(IReadOnlyList<int> ports)
    {
        var reply = new byte[4 + (2 * ports.Count)];
        "SNZP"u8.CopyTo(reply);
        for (var i = 0; i < ports.Count; i++)
        {
            BinaryPrimitives.WriteUInt16BigEndian(reply.AsSpan(4 + (2 * i)), (ushort)ports[i]);
        }

        return reply;
    }
}
