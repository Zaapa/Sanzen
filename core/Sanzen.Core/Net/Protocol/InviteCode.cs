using System.Net;
using System.Net.Sockets;
using System.Text;

namespace Sanzen.Core.Net.Protocol;

/// <summary>
/// Il codice d'invito (ARCHITETTURA §6.2, formato confermato dalla prova T-059): <c>SNZ-</c> seguito
/// dalla codifica Base32 (RFC 4648, alfabeto maiuscolo, senza <c>=</c>) di 11 byte:
/// [versione del formato 1][IPv4 pubblico 4][IPv4 di rete locale 4][porta 2, big-endian].
/// L'indirizzo pubblico assente (apertura della porta col router non riuscita) vale 0.0.0.0. Solo IPv4.
/// </summary>
public sealed record InviteCode(IPAddress? PublicAddress, IPAddress LocalAddress, int Port)
{
    public const string Prefix = "SNZ-";
    private const byte FormatVersion = 1;
    private const int PayloadLength = 11;
    private const string Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";

    /// <summary>Se il testo comincia come un codice d'invito (maiuscole o minuscole).</summary>
    public static bool LooksLikeInvite(string text) =>
        text.Trim().StartsWith(Prefix, StringComparison.OrdinalIgnoreCase);

    public string Encode()
    {
        if (Port is <= 0 or > 65535)
        {
            throw new ArgumentOutOfRangeException(nameof(Port), Port, "La porta va da 1 a 65535.");
        }

        var bytes = new byte[PayloadLength];
        bytes[0] = FormatVersion;
        WriteIPv4(PublicAddress ?? IPAddress.Any, bytes, 1);
        WriteIPv4(LocalAddress, bytes, 5);
        bytes[9] = (byte)(Port >> 8);
        bytes[10] = (byte)(Port & 0xFF);
        return Prefix + ToBase32(bytes);
    }

    /// <summary>
    /// Il codice letto dal testo (spazi in testa e in coda e minuscole ammessi), o <c>false</c> se non è
    /// un codice valido: prefisso, alfabeto, lunghezza, versione del formato, porta diversa da 0, e la
    /// forma canonica (quella che scrive <see cref="Encode"/>).
    /// </summary>
    public static bool TryDecode(string? text, out InviteCode? code)
    {
        code = null;
        var trimmed = (text ?? string.Empty).Trim().ToUpperInvariant();
        if (!trimmed.StartsWith(Prefix, StringComparison.Ordinal))
        {
            return false;
        }

        var bytes = FromBase32(trimmed[Prefix.Length..]);
        if (bytes is null || bytes.Length != PayloadLength || bytes[0] != FormatVersion)
        {
            return false;
        }

        var port = (bytes[9] << 8) | bytes[10];
        var local = new IPAddress(bytes.AsSpan(5, 4));
        if (port == 0 || local.Equals(IPAddress.Any))
        {
            return false;
        }

        var publicAddress = new IPAddress(bytes.AsSpan(1, 4));
        var decoded = new InviteCode(publicAddress.Equals(IPAddress.Any) ? null : publicAddress, local, port);

        // Una forma sola per codice: un carattere in più o bit di coda diversi danno gli stessi byte, ma
        // non sono il codice che l'ospite ha scritto.
        if (!string.Equals(decoded.Encode(), trimmed, StringComparison.Ordinal))
        {
            return false;
        }

        code = decoded;
        return true;
    }

    /// <summary>
    /// Gli indirizzi da provare, nell'ordine: prima il pubblico (chi si unisce da un'altra casa), poi
    /// quello di rete locale (chi è nella stessa casa, se il router non fa passare dal pubblico).
    /// </summary>
    public IReadOnlyList<IPEndPoint> Candidates() => PublicAddress is null
        ? [new IPEndPoint(LocalAddress, Port)]
        : [new IPEndPoint(PublicAddress, Port), new IPEndPoint(LocalAddress, Port)];

    private static void WriteIPv4(IPAddress address, byte[] target, int offset)
    {
        if (address.AddressFamily != AddressFamily.InterNetwork)
        {
            throw new ArgumentException($"Il codice d'invito porta solo IPv4, non {address}.", nameof(address));
        }

        address.GetAddressBytes().CopyTo(target, offset);
    }

    private static string ToBase32(byte[] data)
    {
        var builder = new StringBuilder();
        int buffer = 0, bits = 0;
        foreach (var b in data)
        {
            buffer = (buffer << 8) | b;
            bits += 8;
            while (bits >= 5)
            {
                builder.Append(Alphabet[(buffer >> (bits - 5)) & 31]);
                bits -= 5;
            }
        }

        if (bits > 0)
        {
            builder.Append(Alphabet[(buffer << (5 - bits)) & 31]);
        }

        return builder.ToString();
    }

    private static byte[]? FromBase32(string text)
    {
        var output = new byte[text.Length * 5 / 8];
        int buffer = 0, bits = 0, index = 0;
        foreach (var c in text)
        {
            var value = Alphabet.IndexOf(c, StringComparison.Ordinal);
            if (value < 0)
            {
                return null;
            }

            buffer = (buffer << 5) | value;
            bits += 5;
            if (bits >= 8)
            {
                output[index++] = (byte)((buffer >> (bits - 8)) & 0xFF);
                bits -= 8;
            }
        }

        return output;
    }
}
