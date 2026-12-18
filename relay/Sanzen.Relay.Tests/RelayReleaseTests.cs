using Sanzen.Core.Net.Relay;
using Sanzen.Relay.Tests.Support;

namespace Sanzen.Relay.Tests;

/// <summary>
/// SNZ-74: il legame di un client rifiutato dall'ospite o caduto si libera presto (<c>RELEASE</c> col gettone
/// dell'ospite), e a partita al completo il client lo sa (<c>ASK</c> → <see cref="RelayRefusalCode.MatchFull"/>)
/// invece di leggere «Partita chiusa». Versione 2 del protocollo del relay.
/// </summary>
public sealed class RelayReleaseTests
{
    [Fact]
    public void TheProtocolVersion_IsThree_AndTheProbeSaysIt()
    {
        var relay = new RelayHarness();

        relay.Control(RelayHarness.Client(1), RelayProbe.Encode());

        Assert.True(RelayProbeReply.TryDecode(relay.LastTo(RelayHarness.Client(1)) ?? [], out var reply));
        Assert.Equal(3, reply!.RelayVersion);
    }

    [Fact]
    public void ARelease_FromTheHost_FreesTheLinkAtOnce_SoTheNextClientGetsIn()
    {
        var relay = new RelayHarness();
        var (match, ports) = relay.OpenWithClients(RelayHarness.Client(1), RelayHarness.Client(2), RelayHarness.Client(3), RelayHarness.Client(4));
        relay.Join(RelayHarness.Client(5), match);
        Assert.Equal(1, relay.Engine.RefusalCount(RefusalKind.LinksFull));

        // Un secondo dopo: le richieste di controllo dell'apertura hanno già usato il limite al secondo.
        relay.Advance(TimeSpan.FromSeconds(1));
        relay.Sender.Sent.Clear();
        relay.Control(RelayHarness.HostControl, new RelayRelease(match.MatchId, match.HostToken, ports[0]).Encode());

        Assert.True(RelayReleased.TryDecode(relay.LastTo(RelayHarness.HostControl) ?? [], out var released));
        Assert.Equal(new RelayReleased(match.MatchId, ports[0]), released);
        Assert.Equal(3, relay.Engine.LinkCount);

        // Il client liberato non passa più; quello che aspettava entra.
        relay.FromClient(RelayHarness.Client(1), RelayHarness.Enet(40));
        Assert.DoesNotContain(relay.Sender.Sent, s => s.Data.Length == 40);
        relay.Join(RelayHarness.Client(5), match);
        Assert.Equal([ports[0]], relay.Poll(match));
    }

    [Fact]
    public void AReleaseWithTheWrongToken_DetachesNobody_AndCountsAsAWrongCredential()
    {
        var relay = new RelayHarness();
        var (match, ports) = relay.OpenWithClients(RelayHarness.Client(1));
        var stranger = RelayHarness.Client(7);

        relay.Control(stranger, new RelayRelease(match.MatchId, match.HostToken ^ 1, ports[0]).Encode());

        Assert.Equal(1, relay.Engine.LinkCount);
        Assert.Equal(1, relay.Engine.RefusalCount(RefusalKind.BadHostToken));
        Assert.False(RelayReleased.TryDecode(relay.LastTo(stranger) ?? [], out _));
    }

    [Fact]
    public void AHost_CannotRelease_TheLinkOfAnotherMatch_NorOneStillWaitingForItsBind()
    {
        var relay = new RelayHarness();
        var (other, otherPorts) = relay.OpenWithClients(RelayHarness.Client(1));
        var secondHost = new System.Net.IPEndPoint(System.Net.IPAddress.Parse("203.0.113.77"), 50000);
        var mine = relay.Open(secondHost)!;
        relay.Join(RelayHarness.Client(2), mine);
        var waiting = relay.Poll(mine, secondHost).Single();

        relay.Control(secondHost, new RelayRelease(mine.MatchId, mine.HostToken, otherPorts[0]).Encode());
        relay.Control(secondHost, new RelayRelease(mine.MatchId, mine.HostToken, waiting).Encode());

        Assert.Equal(2, relay.Engine.LinkCount);
        Assert.Equal([waiting], relay.Poll(mine, secondHost));
        relay.Sender.Sent.Clear();
        relay.FromClient(RelayHarness.Client(1), RelayHarness.Enet(40));
        Assert.Equal(otherPorts[0], Assert.Single(relay.Sender.Sent).FromPort);
        Assert.Equal(2, relay.Engine.MatchCount);
        Assert.NotEqual(other.MatchId, mine.MatchId);
    }

    [Fact]
    public void AnAsk_AfterAJoinRefusedForAFullMatch_GetsMatchFull()
    {
        var relay = new RelayHarness();
        var (match, _) = relay.OpenWithClients(RelayHarness.Client(1), RelayHarness.Client(2), RelayHarness.Client(3), RelayHarness.Client(4));
        var late = RelayHarness.Client(5);
        var lateProbeSocket = new System.Net.IPEndPoint(late.Address, late.Port + 1);
        relay.Join(late, match);
        relay.Sender.Sent.Clear();

        var ask = new RelayAsk(match.MatchId, match.MatchSecret).Encode();
        relay.Control(lateProbeSocket, ask);

        var reply = Assert.Single(relay.Sender.Sent);
        Assert.Equal(lateProbeSocket, reply.To);
        Assert.True(reply.Data.Length < ask.Length);
        Assert.True(RelayRefusal.TryDecode(reply.Data, out var refusal));
        Assert.Equal(RelayRefusalCode.MatchFull, refusal!.Code);
    }

    [Fact]
    public void AnAsk_WithoutARefusal_OrWithTheWrongSecret_GetsNoReply_AndBlocksNobody()
    {
        var relay = new RelayHarness();
        var (match, _) = relay.OpenWithClients(RelayHarness.Client(1), RelayHarness.Client(2), RelayHarness.Client(3), RelayHarness.Client(4));
        var other = RelayHarness.Client(6);
        relay.Join(RelayHarness.Client(5), match);
        relay.Sender.Sent.Clear();

        relay.Control(other, new RelayAsk(match.MatchId, match.MatchSecret).Encode());
        for (var i = 0; i < 10; i++)
        {
            relay.Advance(TimeSpan.FromSeconds(1));
            relay.Control(RelayHarness.Client(5), new RelayAsk(match.MatchId, match.MatchSecret ^ 1).Encode());
        }

        Assert.Empty(relay.Sender.Sent);

        // L'indirizzo non è bloccato: con la partita ancora piena e il segreto giusto la risposta arriva.
        relay.Join(RelayHarness.Client(5), match);
        relay.Control(RelayHarness.Client(5), new RelayAsk(match.MatchId, match.MatchSecret).Encode());
        Assert.True(RelayRefusal.TryDecode(relay.LastTo(RelayHarness.Client(5)) ?? [], out var refusal));
        Assert.Equal(RelayRefusalCode.MatchFull, refusal!.Code);
    }

    [Fact]
    public void TheFullRefusal_IsForgottenAfterAWhile()
    {
        var relay = new RelayHarness();
        var (match, _) = relay.OpenWithClients(RelayHarness.Client(1), RelayHarness.Client(2), RelayHarness.Client(3), RelayHarness.Client(4));
        relay.Join(RelayHarness.Client(5), match);

        // La partita resta viva (POLL), il rifiuto no.
        for (var i = 0; i < 20; i++)
        {
            relay.Advance(TimeSpan.FromSeconds(1));
            relay.Poll(match);
        }

        relay.Sender.Sent.Clear();
        relay.Control(RelayHarness.Client(5), new RelayAsk(match.MatchId, match.MatchSecret).Encode());

        Assert.Empty(relay.Sender.Sent);
    }
}
