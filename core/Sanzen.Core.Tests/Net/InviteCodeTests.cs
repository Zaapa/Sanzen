using System.Net;
using Sanzen.Core.Net.Protocol;

namespace Sanzen.Core.Tests.Net;

/// <summary>
/// T-009 (formato confermato da T-059): il codice d'invito porta indirizzo pubblico, indirizzo di rete
/// locale e porta; decodificato restituisce gli stessi valori, e un testo rovinato non è un codice.
/// </summary>
public sealed class InviteCodeTests
{
    [Fact]
    public void WithoutPublicAddress_RoundTripsToTheLocalAddressAndPort()
    {
        var text = new InviteCode(null, IPAddress.Parse("192.168.1.20"), 27450).Encode();

        Assert.StartsWith("SNZ-", text, StringComparison.Ordinal);
        Assert.Equal(22, text.Length);
        Assert.True(InviteCode.TryDecode(text, out var code));
        Assert.Null(code!.PublicAddress);
        Assert.Equal(IPAddress.Parse("192.168.1.20"), code.LocalAddress);
        Assert.Equal(27450, code.Port);
    }

    [Fact]
    public void WithPublicAddress_RoundTripsAndThePublicAddressIsTriedFirst()
    {
        var text = new InviteCode(IPAddress.Parse("203.0.113.7"), IPAddress.Parse("10.0.0.5"), 47450).Encode();

        Assert.True(InviteCode.TryDecode(text, out var code));
        Assert.Equal(
            [new IPEndPoint(IPAddress.Parse("203.0.113.7"), 47450), new IPEndPoint(IPAddress.Parse("10.0.0.5"), 47450)],
            code!.Candidates());
    }

    [Fact]
    public void TheCodeOfTheNetworkProbe_StillDecodes()
    {
        // Il codice scritto dalla prova T-059 (docs/prove/T-059-rete.md): il formato non è cambiato.
        Assert.True(InviteCode.TryDecode("SNZ-AEAAAAAAP4AAAANZLI", out var code));
        Assert.Equal(new IPEndPoint(IPAddress.Loopback, 47450), Assert.Single(code!.Candidates()));
    }

    [Fact]
    public void SpacesAndLowerCase_AreAccepted()
    {
        var text = new InviteCode(null, IPAddress.Parse("192.168.1.20"), 27450).Encode();

        Assert.True(InviteCode.TryDecode("  " + text.ToLowerInvariant() + "\n", out var code));
        Assert.Equal(27450, code!.Port);
    }

    [Theory]
    [InlineData("")]
    [InlineData("SNZ-")]
    [InlineData("ABC-AEAAAAAAP4AAAANZLI")]
    [InlineData("SNZ-AEAAAAAAP4AAAANZL")]
    [InlineData("SNZ-AEAAAAAAP4AAAANZLIAA")]
    [InlineData("SNZ-AEAAAAAAP4AAAANZL1")]
    [InlineData("SNZ-AIAAAAAAP4AAAANZLI")]
    public void ADamagedText_IsNotACode(string text)
    {
        Assert.False(InviteCode.TryDecode(text, out var code));
        Assert.Null(code);
    }

    [Theory]
    [InlineData("SNZ-AEAAAAAAP4AAAANZLJ")]
    [InlineData("SNZ-AEAAAAAAP4AAAANZLIA")]
    [InlineData("SNZ-AEAAAAAAP4AAAANZLP")]
    public void ANonCanonicalSpelling_OfAValidCode_IsNotACode(string text)
    {
        // Gli stessi 11 byte di «SNZ-AEAAAAAAP4AAAANZLI», con bit di coda diversi o un carattere in più:
        // un codice ha una forma sola.
        Assert.False(InviteCode.TryDecode(text, out var code));
        Assert.Null(code);
    }

    [Fact]
    public void PortZero_IsNotACode()
    {
        // 11 byte: versione 1, pubblico 0.0.0.0, locale 127.0.0.1, porta 0.
        Assert.False(InviteCode.TryDecode("SNZ-AEAAAAAAP4AAAAAAAA", out _));
    }
}
