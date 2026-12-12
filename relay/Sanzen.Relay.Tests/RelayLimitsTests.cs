using System.Net;
using Sanzen.Core.Net.Relay;
using Sanzen.Relay.Tests.Support;

namespace Sanzen.Relay.Tests;

/// <summary>
/// Ogni limite di RELAY.md §5.1, coi valori di default della configurazione e l'orologio finto: partite,
/// legami, banda, inattività, durata, richieste al secondo, blocco dopo le credenziali sbagliate.
/// </summary>
public sealed class RelayLimitsTests
{
    private static IPEndPoint Host(int n) => new(IPAddress.Parse($"192.0.2.{10 + n}"), 50000 + n);

    /// <summary>Il tempo passa a passi di 10 s, con l'ospite che interroga: la partita resta aperta.</summary>
    private static void KeepAlive(RelayHarness relay, RelayOpened match, TimeSpan total)
    {
        for (var t = TimeSpan.Zero; t < total; t += TimeSpan.FromSeconds(10))
        {
            relay.Poll(match);
            relay.Advance(TimeSpan.FromSeconds(10));
        }
    }

    [Fact]
    public void Matches_AtMostFourTogether_TheFifthIsRefusedFull()
    {
        var relay = new RelayHarness();
        for (var i = 1; i <= 4; i++)
        {
            Assert.NotNull(relay.Open(Host(i)));
        }

        relay.Control(Host(5), relay.OpenRequest());

        Assert.True(RelayRefusal.TryDecode(relay.LastTo(Host(5)), out var refusal));
        Assert.Equal(RelayRefusalCode.Full, refusal!.Code);
        Assert.Equal(4, relay.Engine.MatchCount);
    }

    [Fact]
    public void Matches_OnePerHostAddress_ASecondOpenClosesTheFirst()
    {
        var relay = new RelayHarness();
        var first = relay.Open(Host(1))!;
        var sameAddressOtherPort = new IPEndPoint(Host(1).Address, 50999);

        var second = relay.Open(sameAddressOtherPort);

        Assert.NotNull(second);
        Assert.Equal(1, relay.Engine.MatchCount);
        relay.Join(RelayHarness.Client(1), first);
        Assert.Equal(0, relay.Engine.LinkCount);
        Assert.Contains(relay.Log.Lines, l => l.Contains($"partita {first.MatchId} chiusa (riaperta", StringComparison.Ordinal));
    }

    [Fact]
    public void Links_AtMostFourPerMatch_TheFifthClientGetsNoPort()
    {
        var relay = new RelayHarness();
        var match = relay.Open()!;

        for (var i = 1; i <= 5; i++)
        {
            relay.Join(RelayHarness.Client(i), match);
        }

        Assert.Equal(4, relay.Poll(match).Count);
        Assert.Equal(4, relay.Engine.LinkCount);
    }

    [Fact]
    public void Bandwidth_ClientToHost_AtMostSixMbitPerSecondPerMatch_ThenDropped()
    {
        var relay = new RelayHarness();
        var client = RelayHarness.Client(1);
        relay.OpenWithClients(client);
        var datagram = RelayHarness.Enet(1172); // 1200 byte con UDP/IP

        for (var i = 0; i < 1000; i++)
        {
            relay.FromClient(client, datagram);
        }

        // 6 Mbit/s = 750 000 byte/s: in un istante passa un secondo di banda, 625 datagrammi da 1200.
        Assert.Equal(625, relay.Sender.Sent.Count);
        Assert.Equal(375, relay.Engine.RefusalCount(RefusalKind.BandwidthDropped));

        relay.Sender.Sent.Clear();
        relay.Advance(TimeSpan.FromMilliseconds(100));
        for (var i = 0; i < 100; i++)
        {
            relay.FromClient(client, datagram);
        }

        Assert.Equal(62, relay.Sender.Sent.Count);
    }

    [Fact]
    public void Bandwidth_HostToClients_IsCountedForTheWholeMatch()
    {
        var relay = new RelayHarness();
        var (_, ports) = relay.OpenWithClients(RelayHarness.Client(1), RelayHarness.Client(2));
        var datagram = RelayHarness.Enet(1172);

        for (var i = 0; i < 500; i++)
        {
            relay.FromHost(RelayHarness.HostEnet, ports[0], datagram);
            relay.FromHost(RelayHarness.HostEnet, ports[1], datagram);
        }

        Assert.Equal(625, relay.Sender.Sent.Count);
    }

    [Fact]
    public void Bandwidth_OfOneMatch_DoesNotTakeFromAnother()
    {
        var relay = new RelayHarness();
        var (_, portsA) = relay.OpenWithClients(RelayHarness.Client(1));
        var hostB = Host(2);
        var matchB = relay.Open(hostB)!;
        relay.Join(RelayHarness.Client(2), matchB);
        var portB = relay.Poll(matchB, hostB).Single();
        relay.Bind(matchB, portB, new IPEndPoint(hostB.Address, 27450));
        relay.Sender.Sent.Clear();
        var datagram = RelayHarness.Enet(1172);

        for (var i = 0; i < 700; i++)
        {
            relay.FromHost(RelayHarness.HostEnet, portsA[0], datagram);
        }

        relay.FromHost(new IPEndPoint(hostB.Address, 27450), portB, datagram);

        Assert.Contains(relay.Sender.Sent, s => s.To.Equals(RelayHarness.Client(2)));
    }

    [Fact]
    public void Idle_AMatchWithoutTrafficFromTheHostFor30Seconds_Closes()
    {
        var relay = new RelayHarness();
        var client = RelayHarness.Client(1);
        var (match, _) = relay.OpenWithClients(client);

        // Il client da solo non tiene viva la partita.
        for (var s = 0; s < 31; s++)
        {
            relay.FromClient(client, RelayHarness.Enet(40));
            relay.Advance(TimeSpan.FromSeconds(1));
        }

        Assert.Equal(0, relay.Engine.MatchCount);
        Assert.Contains(relay.Log.Lines, l => l.Contains($"partita {match.MatchId} chiusa (inattività)", StringComparison.Ordinal));
    }

    [Fact]
    public void Idle_PollsFromTheHost_KeepAMatchWithNoClientsOpen()
    {
        var relay = new RelayHarness();
        var match = relay.Open()!;

        for (var s = 0; s < 120; s++)
        {
            relay.Poll(match);
            relay.Advance(TimeSpan.FromSeconds(1));
        }

        Assert.Equal(1, relay.Engine.MatchCount);
    }

    [Fact]
    public void Idle_ALinkNotBoundWithin30Seconds_FreesItsPort()
    {
        var relay = new RelayHarness();
        var match = relay.Open()!;
        relay.Join(RelayHarness.Client(1), match);

        for (var s = 0; s < 31; s++)
        {
            relay.Poll(match);
            relay.Advance(TimeSpan.FromSeconds(1));
        }

        Assert.Empty(relay.Poll(match));
        Assert.Equal(0, relay.Engine.LinkCount);
    }

    [Fact]
    public void Idle_ALinkWithoutTrafficFor30Seconds_ClosesWhileTheMatchStays()
    {
        var relay = new RelayHarness();
        var (match, _) = relay.OpenWithClients(RelayHarness.Client(1));

        for (var s = 0; s < 31; s++)
        {
            relay.Poll(match);
            relay.Advance(TimeSpan.FromSeconds(1));
        }

        Assert.Equal(1, relay.Engine.MatchCount);
        Assert.Equal(0, relay.Engine.LinkCount);
    }

    [Fact]
    public void Duration_AMatchCloses_After12HoursEvenWithTraffic()
    {
        var relay = new RelayHarness();
        var match = relay.Open()!;

        for (var t = 0; t < (12 * 360) - 1; t++)
        {
            relay.Poll(match);
            relay.Advance(TimeSpan.FromSeconds(10));
        }

        Assert.Equal(1, relay.Engine.MatchCount);
        relay.Poll(match);
        relay.Advance(TimeSpan.FromSeconds(10));
        Assert.Equal(0, relay.Engine.MatchCount);
        Assert.Contains(relay.Log.Lines, l => l.Contains($"partita {match.MatchId} chiusa (durata massima)", StringComparison.Ordinal));
    }

    [Fact]
    public void Requests_AtMostFivePerSecondPerAddress_TheRestGetsNoReply()
    {
        var relay = new RelayHarness();
        var asker = RelayHarness.Client(1);

        for (var i = 0; i < 8; i++)
        {
            relay.Control(asker, RelayProbe.Encode());
        }

        Assert.Equal(5, relay.Sender.Sent.Count);
        relay.Advance(TimeSpan.FromSeconds(1));
        relay.Control(asker, RelayProbe.Encode());
        Assert.Equal(6, relay.Sender.Sent.Count);
        relay.Control(RelayHarness.Client(2), RelayProbe.Encode());
        Assert.Equal(7, relay.Sender.Sent.Count);
    }

    [Fact]
    public void WrongSecret_FiveJoinsInAMinute_IgnoreTheAddressFor10Minutes()
    {
        var relay = new RelayHarness();
        var match = relay.Open()!;
        var guesser = RelayHarness.Client(1);
        for (var i = 0; i < 5; i++)
        {
            relay.FromClient(guesser, new RelayJoin(match.MatchId, (ulong)i).Encode());
            relay.Advance(TimeSpan.FromSeconds(5));
        }

        // Ora anche il segreto giusto, da una porta qualunque dello stesso indirizzo, è ignorato.
        var sameAddress = new IPEndPoint(guesser.Address, 41999);
        relay.Join(sameAddress, match);
        Assert.Equal(0, relay.Engine.LinkCount);

        KeepAlive(relay, match, TimeSpan.FromMinutes(9));
        relay.Join(sameAddress, match);
        Assert.Equal(0, relay.Engine.LinkCount);

        KeepAlive(relay, match, TimeSpan.FromMinutes(1));
        relay.Join(sameAddress, match);
        Assert.Equal(1, relay.Engine.LinkCount);
    }

    [Fact]
    public void WrongSecret_FourJoinsInAMinute_DoNotBlock()
    {
        var relay = new RelayHarness();
        var match = relay.Open()!;
        var guesser = RelayHarness.Client(1);
        for (var i = 0; i < 4; i++)
        {
            relay.FromClient(guesser, new RelayJoin(match.MatchId, (ulong)i).Encode());
        }

        relay.Join(guesser, match);

        Assert.Equal(1, relay.Engine.LinkCount);
    }

    [Fact]
    public void ABlockedAddress_KeepsTheLinksItAlreadyHas()
    {
        var relay = new RelayHarness();
        var client = RelayHarness.Client(1);
        var (match, _) = relay.OpenWithClients(client);
        var sameHouse = new IPEndPoint(client.Address, 41999);
        for (var i = 0; i < 5; i++)
        {
            relay.FromClient(sameHouse, new RelayJoin(match.MatchId, (ulong)i).Encode());
        }

        relay.Sender.Sent.Clear();
        relay.FromClient(client, RelayHarness.Enet(40));

        Assert.Single(relay.Sender.Sent);
    }
    [Fact]
    public void AddressTable_WhenFull_ANewSenderIsRefusedWithoutPruning_TheTickPrunes()
    {
        var relay = new RelayHarness();
        for (var n = 0; n < AddressGuard.MaxTracked; n++)
        {
            relay.Control(new IPEndPoint(new IPAddress([10, (byte)(n >> 16), (byte)(n >> 8), (byte)n]), 40000), RelayProbe.Encode());
        }

        Assert.Equal(AddressGuard.MaxTracked, relay.Sender.Sent.Count);

        // Le voci ormai si potrebbero dimenticare, ma un pacchetto non fa scorrere tutta la tabella
        // (RELAY §6: chi manda mittenti finti non deve fermare l'inoltro): il nuovo è rifiutato.
        relay.Time.Advance(TimeSpan.FromSeconds(2));
        var newcomer = new IPEndPoint(IPAddress.Parse("10.200.0.1"), 40000);
        relay.Sender.Sent.Clear();
        relay.Control(newcomer, RelayProbe.Encode());
        Assert.Empty(relay.Sender.Sent);

        // La potatura è del passo periodico: dopo, il nuovo mittente entra.
        relay.Engine.Tick();
        relay.Control(newcomer, RelayProbe.Encode());
        Assert.Single(relay.Sender.Sent);
    }

    /// <summary>Un'ondata di mittenti nuovi (finti), a passi: ogni passo ne manda tanti da riempire la tabella.</summary>
    private static int FakeSenders(RelayHarness relay, int start, int count)
    {
        for (var n = start; n < start + count; n++)
        {
            relay.Control(new IPEndPoint(new IPAddress([10, (byte)(n >> 16), (byte)(n >> 8), (byte)n]), 40000), RelayProbe.Encode());
        }

        return start + count;
    }

    [Fact]
    public void AddressTable_UnderAFloodOfFakeSenders_TheHostOfAnOpenMatchIsAlwaysAnswered_AndAClientWithTheCodeJoins()
    {
        var relay = new RelayHarness();
        var client = RelayHarness.Client(1);
        var (match, ports) = relay.OpenWithClients(client);
        var next = FakeSenders(relay, 0, AddressGuard.MaxTracked);

        // 40 s d'ondata a passi di 250 ms: il passo periodico pota, l'ondata riempie di nuovo la tabella fra
        // un POLL dell'ospite e l'altro (SNZ-72).
        var joiner = RelayHarness.Client(2);
        for (var step = 0; step < 160; step++)
        {
            next = FakeSenders(relay, next, AddressGuard.MaxTracked);
            if (step == 80)
            {
                relay.Join(joiner, match);
            }

            if (step % 4 == 0)
            {
                var pending = relay.Poll(match);
                Assert.True(RelayPending.TryDecode(relay.LastTo(RelayHarness.HostControl) ?? [], out _), $"POLL dell'ospite senza risposta al passo {step}");
                if (step == 84)
                {
                    var port = Assert.Single(pending);
                    relay.Bind(match, port);
                }
            }

            relay.FromHost(RelayHarness.HostEnet, ports[0], RelayHarness.Enet(20));
            relay.Advance(TimeSpan.FromMilliseconds(250));
        }

        Assert.Equal(1, relay.Engine.MatchCount);
        Assert.Equal(2, relay.Engine.LinkCount);
        relay.Sender.Sent.Clear();
        relay.FromClient(joiner, RelayHarness.Enet(30));
        Assert.Single(relay.Sender.Sent);

        // La tabella non cresce per i mittenti finti: al più il tetto e gli indirizzi delle partite aperte.
        Assert.True(relay.Engine.TrackedAddressCount <= AddressGuard.MaxTracked + 3);
    }

    [Fact]
    public void AddressTable_TheHostAddress_IsForgottenAgain_WhenItsMatchCloses()
    {
        var relay = new RelayHarness();
        var (match, _) = relay.OpenWithClients(RelayHarness.Client(1));
        relay.Advance(TimeSpan.FromSeconds(2));
        Assert.Equal(1, relay.Engine.TrackedAddressCount);

        relay.Control(RelayHarness.HostControl, new RelayClose(match.MatchId, match.HostToken).Encode());
        relay.Advance(TimeSpan.FromSeconds(2));

        Assert.Equal(0, relay.Engine.TrackedAddressCount);
    }
}
