using System.Net;
using System.Net.Sockets;
using System.Text;

namespace Sanzen.Core.Net.Protocol;

/// <summary>
/// Il codice d'invito (ARCHITETTURA §6.2): <c>SNZ-</c> seguito dalla codifica Base32 (RFC 4648, alfabeto
/// maiuscolo, senza <c>=</c>) di un contenuto il cui primo byte è la versione del formato; big-endian.
/// <list type="bullet">
/// <item>Formato 1 (T-009, 11 byte): [versione 1][IPv4 pubblico 4][IPv4 di rete locale 4][porta 2]; il
/// pubblico assente (apertura della porta col router non riuscita) vale 0.0.0.0.</item>
/// <item>Formato 2 (dalla 1.3, A-27, 25 byte): [versione 2][IPv4 del relay 4][porta client del relay 2]
/// [numero di partita 4][segreto di partita 8][IPv4 di rete locale dell'ospite 4][porta locale 2]. Non ha
/// l'indirizzo pubblico: con il relay non serve.</item>
/// </list>
/// Il server dedicato (A-46, SNZ-292) si raggiunge solo dal relay: il suo codice di formato 2 porta <c>0.0.0.0</c> porta <c>0</c> come
/// indirizzo di rete locale (<see cref="RelayOnly"/>), e chi entra va subito al relay. Altrove <c>0.0.0.0</c> e la porta 0 restano
/// rifiutati, e l'uno senza l'altra anche qui.
/// Una forma canonica sola per codice (quella che scrive <see cref="Encode"/>). Solo IPv4. Il codice di
/// formato 2 porta il segreto di partita: chi lo scrive in un log scrive <see cref="ToString"/>, che non
/// lo contiene.
/// </summary>
public sealed record InviteCode(IPAddress? PublicAddress, IPAddress LocalAddress, int Port, RelayInvite? Relay = null)
{
    public const string Prefix = "SNZ-";
    private const byte DirectFormat = 1;
    private const byte RelayFormat = 2;
    private const int DirectLength = 11;
    private const int RelayLength = 25;
    private const string Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";

    /// <summary>La versione del formato che <see cref="Encode"/> scrive: 2 con il relay, 1 senza.</summary>
    public int Format => Relay is null ? DirectFormat : RelayFormat;

    /// <summary>Se l'ospite si raggiunge solo dal relay (il server dedicato): formato 2 con <c>0.0.0.0:0</c> come indirizzo di rete locale.</summary>
    public bool IsRelayOnly => Relay is not null && LocalAddress.Equals(IPAddress.Any) && Port == 0;

    /// <summary>Il codice del server dedicato (SNZ-292): formato 2, senza indirizzo di rete locale (<c>0.0.0.0:0</c>).</summary>
    public static InviteCode RelayOnly(RelayInvite relay)
    {
        ArgumentNullException.ThrowIfNull(relay);
        return new InviteCode(null, IPAddress.Any, 0, relay);
    }

    /// <summary>Se il testo comincia come un codice d'invito (maiuscole o minuscole).</summary>
    public static bool LooksLikeInvite(string text) =>
        text.Trim().StartsWith(Prefix, StringComparison.OrdinalIgnoreCase);

    public string Encode()
    {
        if (!IsRelayOnly)
        {
            CheckPort(Port, nameof(Port));
        }

        if (Relay is null)
        {
            var direct = new byte[DirectLength];
            direct[0] = DirectFormat;
            WriteIPv4(PublicAddress ?? IPAddress.Any, direct, 1);
            WriteIPv4(LocalAddress, direct, 5);
            WritePort(Port, direct, 9);
            return Prefix + ToBase32(direct);
        }

        if (PublicAddress is not null)
        {
            throw new ArgumentException("Il codice di formato 2 non porta l'indirizzo pubblico.", nameof(PublicAddress));
        }

        CheckPort(Relay.Endpoint.Port, nameof(Relay));
        var bytes = new byte[RelayLength];
        bytes[0] = RelayFormat;
        WriteIPv4(Relay.Endpoint.Address, bytes, 1);
        WritePort(Relay.Endpoint.Port, bytes, 5);
        System.Buffers.Binary.BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(7), Relay.Ticket.MatchId);
        System.Buffers.Binary.BinaryPrimitives.WriteUInt64BigEndian(bytes.AsSpan(11), Relay.Ticket.MatchSecret);
        WriteIPv4(LocalAddress, bytes, 19);
        WritePort(Port, bytes, 23);
        return Prefix + ToBase32(bytes);
    }

    /// <summary>
    /// Il codice letto dal testo (spazi in testa e in coda e minuscole ammessi), o <c>false</c> se non è
    /// un codice valido: prefisso, alfabeto, lunghezza, versione del formato (1 o 2), porte diverse da 0,
    /// indirizzi diversi da 0.0.0.0 (salvo il pubblico del formato 1 e l'ospite di rete locale del formato 2
    /// quando è <c>0.0.0.0:0</c>, <see cref="IsRelayOnly"/>), e la forma canonica (quella che scrive <see cref="Encode"/>).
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
        var decoded = bytes switch
        {
            { Length: DirectLength } when bytes[0] == DirectFormat => DecodeDirect(bytes),
            { Length: RelayLength } when bytes[0] == RelayFormat => DecodeRelay(bytes),
            _ => null,
        };

        // Una forma sola per codice: un carattere in più o bit di coda diversi danno gli stessi byte, ma
        // non sono il codice che l'ospite ha scritto.
        if (decoded is null || !string.Equals(decoded.Encode(), trimmed, StringComparison.Ordinal))
        {
            return false;
        }

        code = decoded;
        return true;
    }

    /// <summary>
    /// Gli indirizzi diretti del formato 1, nell'ordine: prima il pubblico (chi si unisce da un'altra
    /// casa), poi quello di rete locale (chi è nella stessa casa, se il router non fa passare dal pubblico).
    /// Per il formato 2 l'ordine lo dà <see cref="Destinations"/>.
    /// </summary>
    public IReadOnlyList<IPEndPoint> Candidates() => PublicAddress is null
        ? [new IPEndPoint(LocalAddress, Port)]
        : [new IPEndPoint(PublicAddress, Port), new IPEndPoint(LocalAddress, Port)];

    /// <summary>
    /// Le destinazioni di «Unisciti», nell'ordine di ARCHITETTURA §6.2. Formato 1: quelle di
    /// <see cref="Candidates"/>, dirette. Formato 2: se fra <paramref name="localAddresses"/> (gli IPv4 di
    /// chi entra) ce n'è uno nella stessa sottorete /24 dell'indirizzo di rete locale dell'ospite, prima il
    /// diretto col tempo breve e poi il relay; altrimenti subito il relay.
    /// </summary>
    public IReadOnlyList<JoinDestination> Destinations(IEnumerable<IPAddress> localAddresses)
    {
        ArgumentNullException.ThrowIfNull(localAddresses);
        if (Relay is null)
        {
            return [.. Candidates().Select(JoinDestination.Direct)];
        }

        var viaRelay = new JoinDestination(Relay.Endpoint, Relay.Ticket, false);
        if (IsRelayOnly)
        {
            return [viaRelay];
        }

        return localAddresses.Any(address => SameSubnet24(address, LocalAddress))
            ? [new JoinDestination(new IPEndPoint(LocalAddress, Port), null, true), viaRelay]
            : [viaRelay];
    }

    /// <summary>Il codice senza il segreto di partita: si può scrivere in un log.</summary>
    public override string ToString() => Relay is null
        ? Encode()
        : $"codice d'invito di formato 2 (relay {Relay.Endpoint}, {Relay.Ticket}, {(IsRelayOnly ? "ospite solo dal relay, 0.0.0.0:0" : $"ospite {LocalAddress}:{Port}")})";

    private static bool SameSubnet24(IPAddress a, IPAddress b)
    {
        if (a.AddressFamily != AddressFamily.InterNetwork || b.AddressFamily != AddressFamily.InterNetwork)
        {
            return false;
        }

        var x = a.GetAddressBytes();
        var y = b.GetAddressBytes();
        return x[0] == y[0] && x[1] == y[1] && x[2] == y[2];
    }

    private static InviteCode? DecodeDirect(byte[] bytes)
    {
        var port = ReadPort(bytes, 9);
        var local = new IPAddress(bytes.AsSpan(5, 4));
        if (port == 0 || local.Equals(IPAddress.Any))
        {
            return null;
        }

        var publicAddress = new IPAddress(bytes.AsSpan(1, 4));
        return new InviteCode(publicAddress.Equals(IPAddress.Any) ? null : publicAddress, local, port);
    }

    private static InviteCode? DecodeRelay(byte[] bytes)
    {
        var relayAddress = new IPAddress(bytes.AsSpan(1, 4));
        var relayPort = ReadPort(bytes, 5);
        var local = new IPAddress(bytes.AsSpan(19, 4));
        var port = ReadPort(bytes, 23);
        var relayOnly = port == 0 && local.Equals(IPAddress.Any);
        if (relayPort == 0 || relayAddress.Equals(IPAddress.Any) || (!relayOnly && (port == 0 || local.Equals(IPAddress.Any))))
        {
            return null;
        }

        var ticket = new RelayTicket(
            System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(7)),
            System.Buffers.Binary.BinaryPrimitives.ReadUInt64BigEndian(bytes.AsSpan(11)));
        return new InviteCode(null, local, port, new RelayInvite(new IPEndPoint(relayAddress, relayPort), ticket));
    }

    private static void CheckPort(int port, string name)
    {
        if (port is <= 0 or > 65535)
        {
            throw new ArgumentOutOfRangeException(name, port, "La porta va da 1 a 65535.");
        }
    }

    private static void WritePort(int port, byte[] target, int offset)
    {
        target[offset] = (byte)(port >> 8);
        target[offset + 1] = (byte)(port & 0xFF);
    }

    private static int ReadPort(byte[] source, int offset) => (source[offset] << 8) | source[offset + 1];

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
