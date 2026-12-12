using System.Net;
using Sanzen.Core.Net.Relay;
using Sanzen.Relay.Tests.Support;

namespace Sanzen.Relay.Tests;

/// <summary>
/// RELAY.md §5.1, «nessuna amplificazione»: ogni risposta del relay è più corta della richiesta che la
/// causa, va solo a chi l'ha mandata, e a un pacchetto non valido non si risponde.
/// </summary>
public sealed class RelayAmplificationTests
{
    [Fact]
    public void EveryReply_IsShorterThanItsRequest_AndGoesOnlyToTheSender()
    {
        var relay = new RelayHarness();
        var host = RelayHarness.HostControl;
        var stranger = RelayHarness.Client(7);
        var otherVersion = RelayProbe.Encode();
        otherVersion[3] = 9;
        var match = relay.Open()!;
        relay.Join(RelayHarness.Client(1), match);
        relay.Sender.Sent.Clear();

        (IPEndPoint From, byte[] Request)[] requests =
        [
            (stranger, RelayProbe.Encode()),
            (stranger, otherVersion),
            (stranger, relay.OpenRequest(key: new byte[16])),
            (stranger, relay.OpenRequest(unixSeconds: 0)),
            (stranger, new RelayPoll(match.MatchId, 1).Encode()),
            (stranger, new RelayClose(12345, 1).Encode()),
            (host, new RelayPoll(match.MatchId, match.HostToken).Encode()),
            (stranger, new RelayRelease(match.MatchId, 1, 27460).Encode()),
            (host, new RelayRelease(match.MatchId, match.HostToken, 27460).Encode()),
            (RelayHarness.Client(8), relay.OpenRequest()),
            (host, new RelayClose(match.MatchId, match.HostToken).Encode()),
        ];

        foreach (var (from, request) in requests)
        {
            relay.Advance(TimeSpan.FromSeconds(1));
            relay.Sender.Sent.Clear();
            relay.Control(from, request);

            var reply = Assert.Single(relay.Sender.Sent);
            Assert.Equal(from, reply.To);
            Assert.True(reply.Data.Length < request.Length, $"risposta di {reply.Data.Length} byte a una richiesta di {request.Length}");
        }
    }

    [Fact]
    public void JoinAndBind_GetNoReplyAtAll()
    {
        var relay = new RelayHarness();
        var match = relay.Open()!;
        relay.Sender.Sent.Clear();

        relay.Join(RelayHarness.Client(1), match);
        relay.FromClient(RelayHarness.Client(2), new RelayJoin(match.MatchId, 0).Encode());
        relay.Bind(match, 27460);
        relay.FromHost(RelayHarness.Client(3), 27461, new RelayBind(match.MatchId, 0, 0, 27461).Encode());

        Assert.Empty(relay.Sender.Sent);
    }

    [Fact]
    public void InvalidPackets_OnEveryPort_GetNoReply()
    {
        var relay = new RelayHarness();
        relay.Open();
        relay.Sender.Sent.Clear();
        var random = new Random(67);
        var sender = RelayHarness.Client(4);
        var ports = new[] { relay.Options.ClientPort, relay.Options.ControlPort, relay.Options.LinkPortFirst, relay.Options.LinkPortLast };

        for (var i = 0; i < 2000; i++)
        {
            var bytes = new byte[random.Next(0, 1400)];
            random.NextBytes(bytes);
            if (i % 2 == 0 && bytes.Length >= 4)
            {
                // Metà comincia come un messaggio del relay, con un tipo e una versione qualunque.
                bytes[0] = (byte)'S';
                bytes[1] = (byte)'N';
            }

            if (i % 10 == 0)
            {
                bytes = new byte[RelayWire.RequestLength];
                random.NextBytes(bytes.AsSpan(2));
                bytes[0] = (byte)'S';
                bytes[1] = (byte)'N';
                bytes[2] = (byte)"OPCJB"[random.Next(5)];
            }

            relay.Engine.OnDatagram(ports[i % ports.Length], sender, bytes);
            relay.Advance(TimeSpan.FromMilliseconds(300));
        }

        Assert.All(relay.Sender.Sent, s => Assert.True(s.Data.Length < RelayWire.RequestLength));
        Assert.All(relay.Sender.Sent, s => Assert.True(RelayRefusal.TryDecode(s.Data, out _), "a un pacchetto a caso si risponde al più con un rifiuto"));
    }
}
