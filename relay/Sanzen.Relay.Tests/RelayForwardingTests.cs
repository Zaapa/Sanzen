using Sanzen.Core.Net.Relay;
using Sanzen.Relay.Tests.Support;

namespace Sanzen.Relay.Tests;

/// <summary>
/// RELAY.md §3.1: JOIN dal client, POLL e BIND dall'ospite, poi l'inoltro dei datagrammi ENet senza
/// leggerli, solo fra i due capi che si sono presentati. Con le indicazioni della prova R-1: il primo
/// pacchetto prima del BIND si consegna al BIND, un JOIN ripetuto non si inoltra.
/// </summary>
public sealed class RelayForwardingTests
{
    [Fact]
    public void JoinThenBind_ForwardsBothWays_ThroughTheClientsOwnLinkPort()
    {
        var relay = new RelayHarness();
        var client = RelayHarness.Client(1);
        var (_, ports) = relay.OpenWithClients(client);
        var up = RelayHarness.Enet(80);
        var down = RelayHarness.Enet(500, 2);

        relay.FromClient(client, up);
        relay.FromHost(RelayHarness.HostEnet, ports[0], down);

        Assert.Equal(
            [new SentDatagram(ports[0], RelayHarness.HostEnet, up), new SentDatagram(27450, client, down)],
            relay.Sender.Sent,
            SentComparer.Instance);
    }

    [Fact]
    public void EachClient_GetsAPortOfItsOwn_SoTheHostSeesDistinctPeers()
    {
        var relay = new RelayHarness();
        var (_, ports) = relay.OpenWithClients(RelayHarness.Client(1), RelayHarness.Client(2), RelayHarness.Client(3));

        Assert.Equal(3, ports.Distinct().Count());
        Assert.All(ports, p => Assert.InRange(p, 27460, 27475));
    }

    [Fact]
    public void TheFirstEnetPacketBeforeTheBind_IsDeliveredAtTheBind()
    {
        var relay = new RelayHarness();
        var client = RelayHarness.Client(1);
        var match = relay.Open()!;
        relay.Join(client, match);
        var connect = RelayHarness.Enet(48, 0xFF);
        relay.FromClient(client, connect);
        var port = relay.Poll(match).Single();
        relay.Sender.Sent.Clear();

        relay.Bind(match, port);

        var sent = Assert.Single(relay.Sender.Sent);
        Assert.Equal(new SentDatagram(port, RelayHarness.HostEnet, connect), sent, SentComparer.Instance);
    }

    [Fact]
    public void ARepeatedJoin_FromALinkedClient_IsNotForwardedAndTakesNoSecondPort()
    {
        var relay = new RelayHarness();
        var client = RelayHarness.Client(1);
        var (match, _) = relay.OpenWithClients(client);

        relay.Join(client, match);

        Assert.Empty(relay.Sender.Sent);
        Assert.Equal(1, relay.Engine.LinkCount);
    }

    [Fact]
    public void AJoinWithTheWrongSecret_GetsNoLink()
    {
        var relay = new RelayHarness();
        var match = relay.Open()!;

        relay.FromClient(RelayHarness.Client(1), new RelayJoin(match.MatchId, match.MatchSecret ^ 1).Encode());

        Assert.Empty(relay.Poll(match));
        Assert.Equal(0, relay.Engine.LinkCount);
    }

    [Fact]
    public void ABindWithTheSecretButNotTheHostToken_DoesNotTakeTheHostsPlace()
    {
        var relay = new RelayHarness();
        var match = relay.Open()!;
        relay.Join(RelayHarness.Client(1), match);
        var port = relay.Poll(match).Single();
        var intruder = RelayHarness.Client(2);

        relay.FromHost(intruder, port, new RelayBind(match.MatchId, match.MatchSecret, 0, port).Encode());
        relay.FromClient(RelayHarness.Client(1), RelayHarness.Enet(40));

        Assert.DoesNotContain(relay.Sender.Sent, s => s.To.Equals(intruder));
        Assert.Equal([port], relay.Poll(match));
    }

    [Fact]
    public void TrafficToALinkPort_FromAnyoneButTheBoundHost_IsDropped()
    {
        var relay = new RelayHarness();
        var (_, ports) = relay.OpenWithClients(RelayHarness.Client(1));

        relay.FromHost(RelayHarness.Client(2), ports[0], RelayHarness.Enet(100));
        relay.FromHost(RelayHarness.HostEnet, 27470, RelayHarness.Enet(100));

        Assert.Empty(relay.Sender.Sent);
    }

    [Fact]
    public void TrafficFromAnUnknownClient_IsDropped()
    {
        var relay = new RelayHarness();
        relay.OpenWithClients(RelayHarness.Client(1));

        relay.FromClient(RelayHarness.Client(9), RelayHarness.Enet(100));

        Assert.Empty(relay.Sender.Sent);
    }

    [Fact]
    public void Close_FromTheHost_EndsTheMatchAndFreesItsPorts()
    {
        var relay = new RelayHarness();
        var client = RelayHarness.Client(1);
        var (match, _) = relay.OpenWithClients(client);

        relay.Control(RelayHarness.HostControl, new RelayClose(match.MatchId, match.HostToken).Encode());
        relay.Sender.Sent.Clear();
        relay.FromClient(client, RelayHarness.Enet(40));

        Assert.Empty(relay.Sender.Sent);
        Assert.Equal(0, relay.Engine.MatchCount);
        Assert.Equal(0, relay.Engine.LinkCount);
        Assert.Contains(relay.Log.Lines, l => l.Contains("ospite uscito", StringComparison.Ordinal));
    }

    [Fact]
    public void Probe_TellsTheRelayVersion_EvenToAnotherVersion()
    {
        var relay = new RelayHarness();
        var probe = RelayProbe.Encode();
        probe[3] = RelayWire.ProtocolVersion + 1;

        relay.Control(RelayHarness.Client(1), probe);

        Assert.True(RelayProbeReply.TryDecode(relay.LastTo(RelayHarness.Client(1)), out var reply));
        Assert.Equal(RelayWire.ProtocolVersion, reply!.RelayVersion);
    }

    [Fact]
    public void AControlRequestOfAnotherVersion_IsRefusedWithVersionMismatch()
    {
        var relay = new RelayHarness();
        var open = relay.OpenRequest();
        open[3] = RelayWire.ProtocolVersion + 1;

        relay.Control(RelayHarness.HostControl, open);

        Assert.True(RelayRefusal.TryDecode(relay.LastTo(RelayHarness.HostControl), out var refusal));
        Assert.Equal(RelayRefusalCode.VersionMismatch, refusal!.Code);
    }
}
