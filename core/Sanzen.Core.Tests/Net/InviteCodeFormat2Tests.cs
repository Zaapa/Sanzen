using System.Net;
using Sanzen.Core.Net.Protocol;

namespace Sanzen.Core.Tests.Net;

/// <summary>
/// R-3 (ARCHITETTURA §6.2, A-27): il codice d'invito di formato 2 porta relay, partita, segreto e
/// l'indirizzo di rete locale dell'ospite; 40 caratteri dopo «SNZ-»; una forma sola; il testo per i log
/// non porta il segreto. Il formato 1 resta com'era (InviteCodeTests).
/// </summary>
public sealed class InviteCodeFormat2Tests
{
    private static readonly RelayTicket Ticket = new(0xDEADBEEF, 0x0123456789ABCDEF);

    private static InviteCode Code(string relay = "203.0.113.9", int relayPort = 27450, string local = "192.168.1.20", int port = 27450) =>
        new(null, IPAddress.Parse(local), port, new RelayInvite(new IPEndPoint(IPAddress.Parse(relay), relayPort), Ticket));

    [Fact]
    public void Format2_RoundTrips_With40CharactersAfterThePrefix()
    {
        var text = Code().Encode();

        Assert.StartsWith("SNZ-", text, StringComparison.Ordinal);
        Assert.Equal(4 + 40, text.Length);
        Assert.True(InviteCode.TryDecode(text, out var code));
        Assert.Equal(2, code!.Format);
        Assert.Equal(Code(), code with { Relay = code.Relay });
        Assert.Equal(new IPEndPoint(IPAddress.Parse("203.0.113.9"), 27450), code.Relay!.Endpoint);
        Assert.Equal(Ticket, code.Relay.Ticket);
        Assert.Equal((IPAddress.Parse("192.168.1.20"), 27450), (code.LocalAddress, code.Port));
        Assert.Null(code.PublicAddress);
    }

    [Fact]
    public void Format2_HasTheLayoutOfArchitecture62()
    {
        // [2][203.0.113.9][27450][DEADBEEF][0123456789ABCDEF][192.168.1.20][27451], Base32 senza «=».
        var text = Code(port: 27451).Encode();

        Assert.Equal("SNZ-ALFQA4IJNM5N5LN654ASGRLHRGV4336AVAARI2Z3", text);
    }

    [Fact]
    public void Format1_StillEncodesAsBefore()
    {
        Assert.Equal("SNZ-AEAAAAAAP4AAAANZLI", new InviteCode(null, IPAddress.Loopback, 47450).Encode());
        Assert.Equal(1, new InviteCode(null, IPAddress.Loopback, 47450).Format);
    }

    [Fact]
    public void LowerCaseAndSpaces_AreAccepted()
    {
        var text = Code().Encode();

        Assert.True(InviteCode.TryDecode("  " + text.ToLowerInvariant() + "\t", out var code));
        Assert.Equal(Ticket, code!.Relay!.Ticket);
    }

    [Fact]
    public void ACharacterMoreOrLess_IsNotACode()
    {
        // 25 byte sono 200 bit, 40 caratteri esatti: niente bit di coda, ma un carattere in più o in meno no.
        var text = Code().Encode();

        Assert.False(InviteCode.TryDecode(text[..^1], out _));
        Assert.False(InviteCode.TryDecode(text + "A", out _));
        Assert.False(InviteCode.TryDecode(text + "AAAAAAAA", out _));
    }

    [Fact]
    public void AnUnknownFormatVersion_IsNotACode()
    {
        // Lo stesso contenuto di 25 byte con la versione 3 al posto della 2.
        var text = Code().Encode();
        var bytes = text[4..].ToCharArray();
        bytes[0] = 'A';
        bytes[1] = 'P';

        Assert.False(InviteCode.TryDecode("SNZ-" + new string(bytes), out var code));
        Assert.Null(code);
    }

    [Theory]
    [InlineData("0.0.0.0", 27450, "192.168.1.20", 27450)]
    [InlineData("203.0.113.9", 27450, "0.0.0.0", 27450)]
    public void AZeroAddress_IsNotACode(string relay, int relayPort, string local, int port)
    {
        var bytes = new byte[25];
        bytes[0] = 2;
        IPAddress.Parse(relay).GetAddressBytes().CopyTo(bytes, 1);
        bytes[5] = (byte)(relayPort >> 8);
        bytes[6] = (byte)relayPort;
        IPAddress.Parse(local).GetAddressBytes().CopyTo(bytes, 19);
        bytes[23] = (byte)(port >> 8);
        bytes[24] = (byte)port;

        Assert.False(InviteCode.TryDecode("SNZ-" + Base32(bytes), out _));
    }

    [Fact]
    public void TheServerCode_IsFormat2WithZeroLocalAddressAndPort_AndGoesStraightToTheRelay()
    {
        // SNZ-292 (SERVER_DEDICATO §6.1): il server dedicato si raggiunge solo dal relay.
        var relay = new RelayInvite(new IPEndPoint(IPAddress.Parse("203.0.113.9"), 27450), Ticket);
        var text = InviteCode.RelayOnly(relay).Encode();

        Assert.Equal(4 + 40, text.Length);
        Assert.True(InviteCode.TryDecode(text, out var code));
        Assert.Equal(2, code!.Format);
        Assert.True(code.IsRelayOnly);
        Assert.Equal((IPAddress.Any, 0), (code.LocalAddress, code.Port));
        var destinations = code.Destinations([IPAddress.Parse("0.0.0.7"), IPAddress.Loopback, IPAddress.Parse("192.168.1.30")]);
        Assert.Equal([new JoinDestination(relay.Endpoint, Ticket, false)], destinations);
        Assert.DoesNotContain(text[4..], code.ToString(), StringComparison.Ordinal);
        Assert.Contains("0.0.0.0:0", code.ToString(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("0.0.0.0", 27450)]
    [InlineData("192.168.1.20", 0)]
    public void HalfAZeroLocalAddress_IsNotACode(string local, int port)
    {
        var bytes = new byte[25];
        bytes[0] = 2;
        IPAddress.Parse("203.0.113.9").GetAddressBytes().CopyTo(bytes, 1);
        bytes[5] = 27450 >> 8;
        bytes[6] = 27450 & 0xFF;
        IPAddress.Parse(local).GetAddressBytes().CopyTo(bytes, 19);
        bytes[23] = (byte)(port >> 8);
        bytes[24] = (byte)port;

        Assert.False(InviteCode.TryDecode("SNZ-" + Base32(bytes), out _));
        Assert.Throws<ArgumentOutOfRangeException>(() => new InviteCode(null, IPAddress.Parse("192.168.1.20"), 0, new RelayInvite(new IPEndPoint(IPAddress.Parse("203.0.113.9"), 27450), Ticket)).Encode());
    }

    [Fact]
    public void TheTextForTheLogs_DoesNotCarryTheSecret()
    {
        var code = Code();

        Assert.DoesNotContain(Ticket.MatchSecret.ToString(System.Globalization.CultureInfo.InvariantCulture), code.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain(code.Encode()[4..], code.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain("0123456789", Ticket.ToString(), StringComparison.OrdinalIgnoreCase);
        Assert.Contains(Ticket.MatchId.ToString(System.Globalization.CultureInfo.InvariantCulture), code.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void Format2_DoesNotCarryAPublicAddress()
    {
        var code = Code() with { PublicAddress = IPAddress.Parse("198.51.100.4") };

        Assert.Throws<ArgumentException>(code.Encode);
    }

    private static string Base32(byte[] data)
    {
        const string alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
        var builder = new System.Text.StringBuilder();
        int buffer = 0, bits = 0;
        foreach (var b in data)
        {
            buffer = (buffer << 8) | b;
            bits += 8;
            while (bits >= 5)
            {
                builder.Append(alphabet[(buffer >> (bits - 5)) & 31]);
                bits -= 5;
            }
        }

        if (bits > 0)
        {
            builder.Append(alphabet[(buffer << (5 - bits)) & 31]);
        }

        return builder.ToString();
    }
}
