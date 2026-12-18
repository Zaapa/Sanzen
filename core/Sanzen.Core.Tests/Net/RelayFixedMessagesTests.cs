using Sanzen.Core.Net.Relay;

namespace Sanzen.Core.Tests.Net;

/// <summary>
/// SNZ-295 (docs/proposte/SERVER_DEDICATO.md §6.4, S-3 e R-1 del parere di sicurezza): <c>CLAIM</c> e <c>RENEW</c> della partita
/// fissa e le loro risposte, nella versione 3 del protocollo del relay. L'HMAC della chiave del server copre il tipo, il numero, il
/// gettone, il nonce e l'istante: una firma non vale per un altro tipo.
/// </summary>
public sealed class RelayFixedMessagesTests
{
    private static readonly byte[] ServerKey = Convert.FromHexString("00112233445566778899AABBCCDDEEFF");

    [Fact]
    public void TheRelayProtocol_IsVersion3()
    {
        Assert.Equal(3, RelayWire.ProtocolVersion);
    }

    [Fact]
    public void ClaimAndRenew_Are64Bytes_RoundTrip_AndTheKeyDoesNotTravel()
    {
        var claim = RelayFixedRequest.Claim(ServerKey, 0xC0FFEE, 77, 1_797_000_000).Encode();
        var renew = RelayFixedRequest.Renew(ServerKey, 0xC0FFEE, 0x1122334455667788, 78, 1_797_000_001).Encode();

        Assert.Equal(RelayWire.RequestLength, claim.Length);
        Assert.Equal(RelayWire.RequestLength, renew.Length);
        Assert.Equal((byte)'F', claim[2]);
        Assert.Equal((byte)'N', renew[2]);
        Assert.Equal(-1, claim.AsSpan().IndexOf(ServerKey));
        Assert.True(RelayFixedRequest.TryDecode(claim, RelayMessageKind.Claim, out var c));
        Assert.Equal((0xC0FFEEu, 0ul, 77ul, 1_797_000_000L), (c!.MatchId, c.HostToken, c.Nonce, c.UnixSeconds));
        Assert.True(c.IsSignedWith(ServerKey));
        Assert.True(RelayFixedRequest.TryDecode(renew, RelayMessageKind.Renew, out var r));
        Assert.Equal((0xC0FFEEu, 0x1122334455667788ul, 78ul), (r!.MatchId, r.HostToken, r.Nonce));
        Assert.True(r.IsSignedWith(ServerKey));
        Assert.False(r.IsSignedWith(Convert.FromHexString("FF112233445566778899AABBCCDDEEFF")));
    }

    [Fact]
    public void AClaimSignature_DoesNotValidateARenewNorAnOpen()
    {
        var claim = RelayFixedRequest.Claim(ServerKey, 5, 9, 1_797_000_000).Encode();
        var asRenew = (byte[])claim.Clone();
        asRenew[2] = (byte)RelayMessageKind.Renew;

        Assert.True(RelayFixedRequest.TryDecode(asRenew, RelayMessageKind.Renew, out var renew));
        Assert.False(renew!.IsSignedWith(ServerKey));
        Assert.False(RelayOpenRequest.TryDecode(claim, out _));
    }

    [Theory]
    [InlineData(4)] // numero
    [InlineData(16)] // nonce
    [InlineData(31)] // istante
    public void AChangedField_IsNoLongerSigned(int offset)
    {
        var renew = RelayFixedRequest.Renew(ServerKey, 5, 6, 9, 1_797_000_000).Encode();
        renew[offset] ^= 1;

        Assert.True(RelayFixedRequest.TryDecode(renew, RelayMessageKind.Renew, out var request));
        Assert.False(request!.IsSignedWith(ServerKey));
    }

    [Fact]
    public void AClaimWithAToken_OrMatchZero_OrAnotherVersion_DoesNotDecode()
    {
        var withToken = RelayFixedRequest.Claim(ServerKey, 5, 9, 1).Encode();
        withToken[15] = 1;
        var zero = RelayFixedRequest.Claim(ServerKey, 0, 9, 1).Encode();
        var otherVersion = RelayFixedRequest.Claim(ServerKey, 5, 9, 1).Encode();
        otherVersion[3] = 2;

        Assert.False(RelayFixedRequest.TryDecode(withToken, RelayMessageKind.Claim, out _));
        Assert.False(RelayFixedRequest.TryDecode(zero, RelayMessageKind.Claim, out _));
        Assert.False(RelayFixedRequest.TryDecode(otherVersion, RelayMessageKind.Claim, out _));
        Assert.False(RelayFixedRequest.TryDecode(RelayFixedRequest.Claim(ServerKey, 5, 9, 1).Encode()[..63], RelayMessageKind.Claim, out _));
    }

    [Fact]
    public void Replies_RoundTrip_AndAreShorterThanARequest()
    {
        var claimed = new RelayClaimed(0xC0FFEE, 0x0123456789ABCDEF, 42, 43_200).Encode();
        var renewed = new RelayRenewed(0xC0FFEE, 43_200).Encode();

        Assert.True(claimed.Length < RelayWire.RequestLength && renewed.Length < RelayWire.RequestLength);
        Assert.True(RelayClaimed.TryDecode(claimed, out var c));
        Assert.Equal(new RelayClaimed(0xC0FFEE, 0x0123456789ABCDEF, 42, 43_200), c);
        Assert.True(RelayRenewed.TryDecode(renewed, out var r));
        Assert.Equal(new RelayRenewed(0xC0FFEE, 43_200), r);
        Assert.True(RelayRefusal.TryDecode(new RelayRefusal(RelayRefusalCode.TakenOver).Encode(), out var refusal));
        Assert.Equal(RelayRefusalCode.TakenOver, refusal!.Code);
    }
}
