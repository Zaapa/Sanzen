using System;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace Sanzen.Tests.Net;

/// <summary>
/// Codice d'invito della prova T-059 (ARCHITETTURA §6.2): <c>SNZ-</c> seguito dalla codifica
/// Base32 (RFC 4648, alfabeto maiuscolo, senza <c>=</c>) di 11 byte:
/// [versione del formato 1][IPv4 pubblico 4][IPv4 di rete locale 4][porta 2, big-endian].
/// L'indirizzo pubblico assente (UPnP fallito) vale 0.0.0.0. Codice puro, senza Godot: in T-009
/// va in Sanzen.Core/Net/Protocol.
/// </summary>
public sealed record InviteCode(IPAddress? PublicAddress, IPAddress LocalAddress, int Port)
{
    public const string Prefix = "SNZ-";
    private const byte FormatVersion = 1;
    private const int PayloadLength = 11;
    private const string Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";

    public string Encode()
    {
        var bytes = new byte[PayloadLength];
        bytes[0] = FormatVersion;
        WriteIPv4(PublicAddress ?? IPAddress.Any, bytes, 1);
        WriteIPv4(LocalAddress, bytes, 5);
        bytes[9] = (byte)(Port >> 8);
        bytes[10] = (byte)(Port & 0xFF);
        return Prefix + ToBase32(bytes);
    }

    public static bool TryDecode(string text, out InviteCode? code, out string error)
    {
        code = null;
        var trimmed = text.Trim().ToUpperInvariant();
        if (!trimmed.StartsWith(Prefix, StringComparison.Ordinal))
        {
            error = "il codice non comincia con SNZ-";
            return false;
        }

        var bytes = FromBase32(trimmed[Prefix.Length..]);
        if (bytes is null || bytes.Length != PayloadLength)
        {
            error = "il codice non e' Base32 valido o ha la lunghezza sbagliata";
            return false;
        }

        if (bytes[0] != FormatVersion)
        {
            error = $"versione del codice sconosciuta ({bytes[0]})";
            return false;
        }

        var publicAddress = new IPAddress(bytes.AsSpan(1, 4));
        var port = (bytes[9] << 8) | bytes[10];
        if (port == 0)
        {
            error = "porta 0";
            return false;
        }

        code = new InviteCode(
            publicAddress.Equals(IPAddress.Any) ? null : publicAddress,
            new IPAddress(bytes.AsSpan(5, 4)),
            port);
        error = string.Empty;
        return true;
    }

    private static void WriteIPv4(IPAddress address, byte[] target, int offset)
    {
        if (address.AddressFamily != AddressFamily.InterNetwork)
        {
            throw new ArgumentException($"Il codice d'invito porta solo IPv4, non {address}.");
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
