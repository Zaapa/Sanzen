using System.Net;
using Sanzen.Core.Net.Protocol;

namespace Sanzen.Core.Tests.Net;

/// <summary>
/// T-009: «Unisciti» accetta il codice d'invito o l'indirizzo dell'ospite scritto a mano (rete privata
/// virtuale di ripiego, D-44); senza porta vale quella di default; un testo che non è né l'uno né
/// l'altro è un errore con un codice che la UI traduce.
/// </summary>
public sealed class JoinTargetTests
{
    [Fact]
    public void AnInviteCode_GivesItsAddresses()
    {
        var text = new InviteCode(IPAddress.Parse("203.0.113.7"), IPAddress.Parse("192.168.1.20"), 27450).Encode();

        var target = JoinTarget.Parse(text);

        Assert.True(target.IsSuccess);
        Assert.True(target.Value.FromInvite);
        Assert.Equal(2, target.Value.Candidates.Count);
    }

    [Theory]
    [InlineData("100.101.102.103:27460", "100.101.102.103", 27460)]
    [InlineData(" 192.168.1.5:27450 ", "192.168.1.5", 27450)]
    [InlineData("127.0.0.1:47450", "127.0.0.1", 47450)]
    [InlineData("100.101.102.103", "100.101.102.103", NetProtocol.DefaultPort)]
    [InlineData("[fd7a:115c:a1e0::1]:27450", "fd7a:115c:a1e0::1", 27450)]
    [InlineData("fd7a:115c:a1e0::1", "fd7a:115c:a1e0::1", NetProtocol.DefaultPort)]
    public void AnAddressWrittenByHand_IsTheOnlyCandidate(string text, string address, int port)
    {
        var target = JoinTarget.Parse(text);

        Assert.True(target.IsSuccess);
        Assert.False(target.Value.FromInvite);
        Assert.Equal(new IPEndPoint(IPAddress.Parse(address), port), Assert.Single(target.Value.Candidates));
    }

    [Theory]
    [InlineData("", JoinTarget.EmptyCode)]
    [InlineData("   ", JoinTarget.EmptyCode)]
    [InlineData(null, JoinTarget.EmptyCode)]
    [InlineData("SNZ-AEAAAAAA", JoinTarget.InvalidInviteCode)]
    [InlineData("snz-zzzz", JoinTarget.InvalidInviteCode)]
    [InlineData("1234", JoinTarget.InvalidAddressCode)]
    [InlineData("casa-di-mario", JoinTarget.InvalidAddressCode)]
    [InlineData("192.168.1.5:0", JoinTarget.InvalidAddressCode)]
    [InlineData("192.168.1.5:70000", JoinTarget.InvalidAddressCode)]
    [InlineData("192.168.1.5:", JoinTarget.InvalidAddressCode)]
    [InlineData("999.1.1.1:27450", JoinTarget.InvalidAddressCode)]
    [InlineData("0.0.0.0:27450", JoinTarget.InvalidAddressCode)]
    [InlineData("255.255.255.255:27450", JoinTarget.InvalidAddressCode)]
    [InlineData("224.0.0.1:27450", JoinTarget.InvalidAddressCode)]
    public void AnythingElse_IsAnErrorWithItsCode(string? text, string code)
    {
        var target = JoinTarget.Parse(text);

        Assert.False(target.IsSuccess);
        Assert.Equal(code, Assert.Single(target.Errors).Code);
    }
}
