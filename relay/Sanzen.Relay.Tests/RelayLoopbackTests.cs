using System.Net;
using System.Net.Sockets;
using Sanzen.Core.Net.Relay;
using Sanzen.Relay.Tests.Support;

namespace Sanzen.Relay.Tests;

/// <summary>
/// Il relay vero, coi suoi socket, su 127.0.0.1 e porte di prova (49950-49967, mai quelle del gioco), con
/// un client di prova .NET al posto dell'ospite e dei client ENet: apertura, JOIN, primo pacchetto
/// consegnato al BIND, inoltro nei due versi, JOIN ripetuto non inoltrato, chiusura, arresto.
/// </summary>
public sealed class RelayLoopbackTests
{
    private const int ClientPort = 49950;
    private const int ControlPort = 49951;
    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(3);

    [Fact]
    public async Task OnLoopback_AHostAndTwoClients_TalkThroughTheRelay()
    {
        var options = new RelayOptions
        {
            ListenAddress = "127.0.0.1",
            ClientPort = ClientPort,
            ControlPort = ControlPort,
            LinkPortFirst = 49960,
            LinkPortLast = 49967,
            GroupKeyFile = "non usato",
        };
        var log = new ListLog();
        using var stop = new CancellationTokenSource();
        using var server = new RelayServer(options, RelayHarness.Key, TimeProvider.System, new CryptoRelayRandom(), log);
        var run = server.RunAsync(stop.Token);
        await RelayConfigTests.WaitForLine(log, "avvio:");

        using var control = Udp();
        using var hostEnet = Udp();
        using var client1 = Udp();
        using var client2 = Udp();
        var relayClient = new IPEndPoint(IPAddress.Loopback, ClientPort);
        var relayControl = new IPEndPoint(IPAddress.Loopback, ControlPort);

        try
        {
            await control.SendToAsync(RelayOpenRequest.Create(RelayHarness.Key, 1, DateTimeOffset.UtcNow.ToUnixTimeSeconds()).Encode(), relayControl);
            var (openedBytes, _) = await Receive(control);
            Assert.True(RelayOpened.TryDecode(openedBytes, out var opened));
            var match = opened!;

            var connect1 = RelayHarness.Enet(48, 0xF1);
            var connect2 = RelayHarness.Enet(48, 0xF2);
            foreach (var (client, connect) in new[] { (client1, connect1), (client2, connect2) })
            {
                await client.SendToAsync(new RelayJoin(match.MatchId, match.MatchSecret).Encode(), relayClient);
                await client.SendToAsync(connect, relayClient);
            }

            var pending = await PollUntil(control, relayControl, match, 2);
            foreach (var port in pending)
            {
                await hostEnet.SendToAsync(new RelayBind(match.MatchId, match.MatchSecret, match.HostToken, port).Encode(), new IPEndPoint(IPAddress.Loopback, port));
            }

            // Al BIND l'ospite riceve subito i due pacchetti di connessione, ognuno dalla porta del suo client.
            var early = new Dictionary<int, byte[]>();
            for (var i = 0; i < 2; i++)
            {
                var (bytes, from) = await Receive(hostEnet);
                early[from.Port] = bytes;
            }

            Assert.Equal(pending.Order(), early.Keys.Order());
            Assert.Equal(2, early.Values.Count(v => v.AsSpan().SequenceEqual(connect1) || v.AsSpan().SequenceEqual(connect2)));
            var port1 = early.Single(e => e.Value.AsSpan().SequenceEqual(connect1)).Key;

            // Dall'ospite al client 1, attraverso la sua porta di legame.
            var down = RelayHarness.Enet(700, 3);
            await hostEnet.SendToAsync(down, new IPEndPoint(IPAddress.Loopback, port1));
            var (downBytes, downFrom) = await Receive(client1);
            Assert.Equal(down, downBytes);
            Assert.Equal(relayClient, downFrom);

            // Un JOIN ripetuto non arriva all'ospite; il traffico seguente sì, ed è il primo che arriva.
            await client1.SendToAsync(new RelayJoin(match.MatchId, match.MatchSecret).Encode(), relayClient);
            var up = RelayHarness.Enet(90, 4);
            await client1.SendToAsync(up, relayClient);
            var (upBytes, upFrom) = await Receive(hostEnet);
            Assert.Equal(up, upBytes);
            Assert.Equal(port1, upFrom.Port);

            await control.SendToAsync(new RelayClose(match.MatchId, match.HostToken).Encode(), relayControl);
            var (closedBytes, _) = await Receive(control);
            Assert.True(RelayClosed.TryDecode(closedBytes, out _));
        }
        finally
        {
            await stop.CancelAsync();
            await run.WaitAsync(Wait);
        }

        Assert.Contains(log.Lines, l => l.Contains("chiusa (ospite uscito)", StringComparison.Ordinal) && l.Contains("client 2", StringComparison.Ordinal));
        Assert.Equal("arresto", log.Lines[^1]);
    }

    [Fact]
    public async Task ADefectWhileHandlingADatagram_IsLogged_AndThePortKeepsAnswering()
    {
        var options = new RelayOptions
        {
            ListenAddress = "127.0.0.1",
            ClientPort = 49970,
            ControlPort = 49971,
            LinkPortFirst = 49972,
            LinkPortLast = 49973,
            GroupKeyFile = "non usato",
        };
        var log = new ThrowingLog("partita ");
        using var stop = new CancellationTokenSource();
        using var server = new RelayServer(options, RelayHarness.Key, TimeProvider.System, new CryptoRelayRandom(), log);
        var run = server.RunAsync(stop.Token);
        using var control = Udp();
        var relayControl = new IPEndPoint(IPAddress.Loopback, 49971);
        try
        {
            for (var i = 0; i < 100 && !log.Lines.Any(l => l.StartsWith("avvio:", StringComparison.Ordinal)); i++)
            {
                await Task.Delay(50);
            }

            // L'apertura fa scrivere «partita … aperta», e il log finto lancia: un difetto dentro il motore.
            await control.SendToAsync(RelayOpenRequest.Create(RelayHarness.Key, 1, DateTimeOffset.UtcNow.ToUnixTimeSeconds()).Encode(), relayControl);
            await Task.Delay(200);
            await control.SendToAsync(RelayProbe.Encode(), relayControl);
            var (bytes, _) = await Receive(control);

            Assert.True(RelayProbeReply.TryDecode(bytes, out _));
        }
        finally
        {
            await stop.CancelAsync();
            await run.WaitAsync(Wait);
        }

        var error = Assert.Single(log.Lines, l => l.StartsWith("errore interno", StringComparison.Ordinal));
        Assert.Contains("InvalidOperationException", error, StringComparison.Ordinal);
        Assert.DoesNotContain("127.0.0.1", error, StringComparison.Ordinal);
    }

    private static Socket Udp()
    {
        var socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
        socket.Bind(new IPEndPoint(IPAddress.Loopback, 0));
        return socket;
    }

    private static async Task<(byte[] Bytes, IPEndPoint From)> Receive(Socket socket)
    {
        var buffer = new byte[2048];
        using var timeout = new CancellationTokenSource(Wait);
        var result = await socket.ReceiveFromAsync(buffer, SocketFlags.None, new IPEndPoint(IPAddress.Any, 0), timeout.Token);
        return (buffer[..result.ReceivedBytes], (IPEndPoint)result.RemoteEndPoint);
    }

    private static async Task<IReadOnlyList<int>> PollUntil(Socket control, IPEndPoint relayControl, RelayOpened match, int count)
    {
        for (var i = 0; i < 20; i++)
        {
            await control.SendToAsync(new RelayPoll(match.MatchId, match.HostToken).Encode(), relayControl);
            var (bytes, _) = await Receive(control);
            Assert.True(RelayPending.TryDecode(bytes, out var pending));
            if (pending!.Ports.Count >= count)
            {
                return pending.Ports;
            }

            await Task.Delay(220);
        }

        throw new TimeoutException("i client non sono arrivati al relay");
    }
}
