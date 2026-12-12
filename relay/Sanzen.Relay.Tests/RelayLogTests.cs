using System.Net;
using System.Text.RegularExpressions;
using Sanzen.Core.Net.Relay;
using Sanzen.Relay.Tests.Support;

namespace Sanzen.Relay.Tests;

/// <summary>
/// RELAY.md §5.3: il log ha solo righe di servizio (avvio, partite aperte e chiuse coi numeri, rifiuti
/// riassunti al minuto), mai un indirizzo IP intero, una chiave, un segreto o un gettone.
/// </summary>
public sealed partial class RelayLogTests
{
    [Fact]
    public void AWholeEvening_LogsNoWholeIpAddressNorSecrets()
    {
        var relay = new RelayHarness();
        relay.Engine.LogStart();
        var clients = new[] { RelayHarness.Client(1), RelayHarness.Client(2), RelayHarness.Client(3) };
        var (match, ports) = relay.OpenWithClients(clients);
        for (var s = 0; s < 70; s++)
        {
            relay.Poll(match);
            for (var c = 0; c < clients.Length; c++)
            {
                relay.FromClient(clients[c], RelayHarness.Enet(60));
                relay.FromHost(RelayHarness.HostEnet, ports[c], RelayHarness.Enet(500, 2));
            }

            relay.Advance(TimeSpan.FromSeconds(1));
        }

        // Rifiuti e un blocco: JOIN col segreto sbagliato, chiave sbagliata, pacchetti a caso.
        var guesser = new IPEndPoint(IPAddress.Parse("100.64.23.45"), 61000);
        for (var i = 0; i < 6; i++)
        {
            relay.FromClient(guesser, new RelayJoin(match.MatchId, (ulong)i).Encode());
        }

        relay.Control(new IPEndPoint(IPAddress.Parse("100.64.99.7"), 61001), relay.OpenRequest(key: new byte[16]));
        relay.FromClient(new IPEndPoint(IPAddress.Parse("10.20.30.40"), 61002), RelayHarness.Enet(30));
        relay.Advance(TimeSpan.FromSeconds(61));
        relay.Engine.Stop();

        var lines = relay.Log.Lines;
        Assert.Contains(lines, l => l.StartsWith("avvio:", StringComparison.Ordinal));
        Assert.Contains(lines, l => l.Contains($"partita {match.MatchId} aperta", StringComparison.Ordinal));
        Assert.Contains(lines, l => l.Contains($"partita {match.MatchId} chiusa", StringComparison.Ordinal) && l.Contains("client 3", StringComparison.Ordinal));
        Assert.Contains(lines, l => l.StartsWith("rifiuti:", StringComparison.Ordinal));
        Assert.Contains(lines, l => l.Contains("100.64.23.x", StringComparison.Ordinal));

        var all = string.Join('\n', lines);
        Assert.DoesNotMatch(WholeIpv4(), all);
        foreach (var secret in new[] { match.MatchSecret, match.HostToken })
        {
            Assert.DoesNotContain(secret.ToString(System.Globalization.CultureInfo.InvariantCulture), all, StringComparison.Ordinal);
            Assert.DoesNotContain(secret.ToString("X", System.Globalization.CultureInfo.InvariantCulture), all, StringComparison.OrdinalIgnoreCase);
        }

        Assert.DoesNotContain(Convert.ToHexString(RelayHarness.Key), all, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Refusals_AreSummedUpOnceAMinute_NotOneLinePerPacket()
    {
        var relay = new RelayHarness();
        var match = relay.Open()!;
        for (var i = 0; i < 200; i++)
        {
            relay.FromClient(new IPEndPoint(IPAddress.Parse("198.18.0.1"), 1000 + i), RelayHarness.Enet(30));
        }

        relay.Poll(match);
        relay.Advance(TimeSpan.FromSeconds(20));
        relay.Poll(match);
        relay.Advance(TimeSpan.FromSeconds(20));
        relay.Poll(match);
        relay.Advance(TimeSpan.FromSeconds(20));

        var refusals = Assert.Single(relay.Log.Lines, l => l.StartsWith("rifiuti:", StringComparison.Ordinal));
        Assert.Contains("pacchetti da mittenti sconosciuti 200", refusals, StringComparison.Ordinal);
    }

    // Quattro numeri separati da punti: un IPv4 intero (il prefisso si scrive «a.b.c.x»).
    [GeneratedRegex(@"\b\d{1,3}\.\d{1,3}\.\d{1,3}\.\d{1,3}\b")]
    private static partial Regex WholeIpv4();
}
