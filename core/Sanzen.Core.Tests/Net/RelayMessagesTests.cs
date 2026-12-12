using Sanzen.Core.Net.Relay;

namespace Sanzen.Core.Tests.Net;

/// <summary>
/// R-2 (A-27, RELAY.md §5.1): i messaggi del relay. Ogni richiesta è di 64 byte e comincia con «SN»
/// (per ENet un peerID che nessun ospite ha), ogni risposta è più corta, l'apertura porta l'HMAC della
/// chiave del gruppo e una forma sola per messaggio.
/// </summary>
public sealed class RelayMessagesTests
{
    private static readonly byte[] Key = Convert.FromHexString("00112233445566778899AABBCCDDEEFF");

    public static TheoryData<string> Requests() => ["open", "poll", "close", "probe", "join", "bind", "release", "ask"];

    private static byte[] Request(string name) => name switch
    {
        "open" => RelayOpenRequest.Create(Key, UInt128.MaxValue - 7, 1_797_000_000).Encode(),
        "poll" => new RelayPoll(0xDEADBEEF, 42).Encode(),
        "close" => new RelayClose(0xDEADBEEF, 42).Encode(),
        "probe" => RelayProbe.Encode(),
        "join" => new RelayJoin(0xDEADBEEF, 0x0123456789ABCDEF).Encode(),
        "bind" => new RelayBind(0xDEADBEEF, 0x0123456789ABCDEF, 42, 27461).Encode(),
        "release" => new RelayRelease(0xDEADBEEF, 42, 27461).Encode(),
        "ask" => new RelayAsk(0xDEADBEEF, 0x0123456789ABCDEF).Encode(),
        _ => throw new ArgumentOutOfRangeException(nameof(name)),
    };

    [Theory]
    [MemberData(nameof(Requests))]
    public void EveryRequest_Is64BytesAndStartsWithSN_WhichEnetReadsAsAPeerNoHostHas(string name)
    {
        var bytes = Request(name);

        Assert.Equal(RelayWire.RequestLength, bytes.Length);
        Assert.Equal((byte)'S', bytes[0]);
        Assert.Equal((byte)'N', bytes[1]);
        Assert.Equal(RelayWire.ProtocolVersion, bytes[3]);
        var enetPeerId = ((bytes[0] << 8) | bytes[1]) & 0x0FFF;
        Assert.Equal(846, enetPeerId);
        Assert.True(RelayWire.TryReadRequestHeader(bytes, out _, out _));
    }

    [Fact]
    public void EveryReply_IsShorterThanEveryRequest()
    {
        byte[][] replies =
        [
            new RelayOpened(1, 2, 3).Encode(),
            new RelayPending([27460, 27461, 27462, 27463, 27464, 27465, 27466, 27467]).Encode(),
            new RelayClosed(1).Encode(),
            new RelayProbeReply(RelayWire.ProtocolVersion).Encode(),
            new RelayRefusal(RelayRefusalCode.Full).Encode(),
            new RelayRefusal(RelayRefusalCode.MatchFull).Encode(),
            new RelayReleased(1, 27475).Encode(),
        ];

        Assert.All(replies, r => Assert.True(r.Length < RelayWire.RequestLength, $"risposta di {r.Length} byte"));
    }

    [Fact]
    public void Requests_RoundTrip()
    {
        Assert.True(RelayJoin.TryDecode(new RelayJoin(7, 0xFEDCBA9876543210).Encode(), out var join));
        Assert.Equal(new RelayJoin(7, 0xFEDCBA9876543210), join);
        Assert.True(RelayBind.TryDecode(new RelayBind(7, 8, 9, 27475).Encode(), out var bind));
        Assert.Equal(new RelayBind(7, 8, 9, 27475), bind);
        Assert.True(RelayPoll.TryDecode(new RelayPoll(7, 9).Encode(), out var poll));
        Assert.Equal(new RelayPoll(7, 9), poll);
        Assert.True(RelayClose.TryDecode(new RelayClose(7, 9).Encode(), out var close));
        Assert.Equal(new RelayClose(7, 9), close);
        Assert.True(RelayProbe.IsProbe(RelayProbe.Encode()));
        Assert.True(RelayRelease.TryDecode(new RelayRelease(7, 9, 27475).Encode(), out var release));
        Assert.Equal(new RelayRelease(7, 9, 27475), release);
        Assert.True(RelayAsk.TryDecode(new RelayAsk(7, 0xFEDCBA9876543210).Encode(), out var ask));
        Assert.Equal(new RelayAsk(7, 0xFEDCBA9876543210), ask);
    }

    [Fact]
    public void Replies_RoundTrip()
    {
        Assert.True(RelayOpened.TryDecode(new RelayOpened(5, 6, 7).Encode(), out var opened));
        Assert.Equal(new RelayOpened(5, 6, 7), opened);
        Assert.True(RelayPending.TryDecode(new RelayPending([27460, 27463]).Encode(), out var pending));
        Assert.Equal([27460, 27463], pending!.Ports);
        Assert.True(RelayPending.TryDecode(new RelayPending([]).Encode(), out var none));
        Assert.Empty(none!.Ports);
        Assert.True(RelayClosed.TryDecode(new RelayClosed(5).Encode(), out var closed));
        Assert.Equal(5u, closed!.MatchId);
        Assert.True(RelayReleased.TryDecode(new RelayReleased(5, 27461).Encode(), out var released));
        Assert.Equal(new RelayReleased(5, 27461), released);
        Assert.True(RelayRefusal.TryDecode(new RelayRefusal(RelayRefusalCode.MatchFull).Encode(), out var full));
        Assert.Equal(RelayRefusalCode.MatchFull, full!.Code);
    }

    [Fact]
    public void RefusalAndProbeReply_AreReadFromARelayOfAnotherVersion()
    {
        Assert.True(RelayRefusal.TryDecode(new RelayRefusal(RelayRefusalCode.VersionMismatch, 9).Encode(), out var refusal));
        Assert.Equal(RelayRefusalCode.VersionMismatch, refusal!.Code);
        Assert.Equal(9, refusal.RelayVersion);
        Assert.True(RelayProbeReply.TryDecode(new RelayProbeReply(9).Encode(), out var probe));
        Assert.Equal(9, probe!.RelayVersion);
    }

    [Fact]
    public void Open_IsSignedWithTheGroupKey_AndTheKeyDoesNotTravel()
    {
        var bytes = RelayOpenRequest.Create(Key, 12345, 1_797_000_000).Encode();

        Assert.True(RelayOpenRequest.TryDecode(bytes, out var open));
        Assert.True(open!.IsSignedWith(Key));
        Assert.False(open.IsSignedWith(Convert.FromHexString("FF112233445566778899AABBCCDDEEFF")));
        Assert.Equal(-1, bytes.AsSpan().IndexOf(Key));
    }

    [Fact]
    public void Open_WithTheInstantChanged_IsNoLongerSigned()
    {
        var bytes = RelayOpenRequest.Create(Key, 12345, 1_797_000_000).Encode();
        bytes[27] ^= 1;

        Assert.True(RelayOpenRequest.TryDecode(bytes, out var open));
        Assert.False(open!.IsSignedWith(Key));
    }

    [Theory]
    [MemberData(nameof(Requests))]
    public void ARequest_WithAByteInThePaddingOrTheWrongLengthOrVersion_DoesNotDecode(string name)
    {
        var padded = Request(name);
        padded[^1] = 1;
        var shorter = Request(name)[..63];
        var otherVersion = Request(name);
        otherVersion[3] = RelayWire.ProtocolVersion + 1;

        foreach (var bytes in new[] { padded, shorter, otherVersion })
        {
            Assert.False(Decodes(bytes));
        }
    }

    [Fact]
    public void Bind_ToPortZero_DoesNotDecode()
    {
        var bytes = new RelayBind(1, 2, 3, 27460).Encode();
        bytes[24] = 0;
        bytes[25] = 0;

        Assert.False(RelayBind.TryDecode(bytes, out _));
    }

    private static bool Decodes(byte[] bytes) =>
        RelayOpenRequest.TryDecode(bytes, out _) || RelayPoll.TryDecode(bytes, out _) || RelayClose.TryDecode(bytes, out _)
        || (RelayProbe.IsProbe(bytes) && bytes[3] == RelayWire.ProtocolVersion) || RelayJoin.TryDecode(bytes, out _) || RelayBind.TryDecode(bytes, out _)
        || RelayRelease.TryDecode(bytes, out _) || RelayAsk.TryDecode(bytes, out _);
}
