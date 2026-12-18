using System.Net;
using System.Net.Sockets;

namespace Sanzen.Relay;

/// <summary>
/// I socket UDP del relay attorno a <see cref="RelayEngine"/>: la porta client, quella di controllo e le
/// porte di legame, tutte aperte all'avvio sull'indirizzo d'ascolto della configurazione (nessun'altra
/// porta). Un ciclo di ricezione per socket, il motore sotto un lucchetto, un passo ogni 250 ms.
/// </summary>
public sealed class RelayServer : IDisposable, IRelaySender
{
    private static readonly TimeSpan TickPeriod = TimeSpan.FromMilliseconds(250);

    private readonly Lock _lock = new();
    private readonly Dictionary<int, Socket> _sockets = [];
    private readonly RelayOptions _options;
    private readonly RelayEngine _engine;
    private readonly TimeProvider _time;
    private readonly IRelayLog _log;
    private long _internalErrors;
    private long _lastInternalErrorLog;

    public RelayServer(RelayOptions options, byte[] groupKey, TimeProvider time, IRelayRandom random, IRelayLog log, IReadOnlyList<FixedMatch>? fixedMatches = null)
    {
        _options = options;
        _time = time;
        _log = log;
        _engine = new RelayEngine(options, groupKey, time, random, this, log, fixedMatches);
    }

    /// <summary>
    /// Apre i socket e inoltra finché <paramref name="stop"/> non scatta; poi chiude le partite e scrive la
    /// riga d'arresto. Se una porta non si apre lancia <see cref="SocketException"/> senza lasciarne aperte.
    /// </summary>
    public async Task RunAsync(CancellationToken stop)
    {
        Open();
        lock (_lock)
        {
            _engine.LogStart();
        }

        var loops = _sockets.Select(s => Task.Run(() => ReceiveLoopAsync(s.Key, s.Value, stop), CancellationToken.None)).ToList();
        try
        {
            using var timer = new PeriodicTimer(TickPeriod);
            while (await timer.WaitForNextTickAsync(stop).ConfigureAwait(false))
            {
                lock (_lock)
                {
                    _engine.Tick();
                }
            }
        }
        catch (OperationCanceledException)
        {
        }

        await Task.WhenAll(loops).ConfigureAwait(false);
        lock (_lock)
        {
            _engine.Stop();
        }

        Dispose();
    }

    public void Send(int localPort, IPEndPoint to, ReadOnlySpan<byte> data)
    {
        if (!_sockets.TryGetValue(localPort, out var socket))
        {
            return;
        }

        try
        {
            socket.SendTo(data, SocketFlags.None, to);
        }
        catch (SocketException)
        {
            // Un invio che non parte (destinazione irraggiungibile) è un datagramma perso, come in rete.
        }
        catch (ObjectDisposedException)
        {
        }
    }

    public void Dispose()
    {
        foreach (var socket in _sockets.Values)
        {
            socket.Dispose();
        }

        _sockets.Clear();
    }

    private void Open()
    {
        var address = IPAddress.Parse(_options.ListenAddress);
        try
        {
            foreach (var port in new[] { _options.ClientPort, _options.ControlPort }.Concat(_options.LinkPorts))
            {
                var socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
                _sockets[port] = socket;
                if (OperatingSystem.IsWindows())
                {
                    // SIO_UDP_CONNRESET spento: su Windows un ICMP «porta irraggiungibile» farebbe fallire la
                    // ricezione successiva sullo stesso socket (prova R-1).
                    socket.IOControl(unchecked((int)0x9800000C), [0, 0, 0, 0], null);
                }

                socket.Bind(new IPEndPoint(address, port));
            }
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    private void InternalError(int port, Exception error)
    {
        _internalErrors++;
        var now = _time.GetTimestamp();
        if (_lastInternalErrorLog != 0 && _time.GetElapsedTime(_lastInternalErrorLog, now) < TimeSpan.FromMinutes(1))
        {
            return;
        }

        _lastInternalErrorLog = now;
        try
        {
            _log.Write($"errore interno sulla porta {port}: {error.GetType().Name} (errori interni dall'avvio {_internalErrors})");
        }
        catch (Exception e) when (e is not OutOfMemoryException)
        {
            // Anche il log può fallire: la porta resta viva comunque.
        }
    }

    private async Task ReceiveLoopAsync(int port, Socket socket, CancellationToken stop)
    {
        var buffer = new byte[65536];
        EndPoint any = new IPEndPoint(IPAddress.Any, 0);
        while (!stop.IsCancellationRequested)
        {
            SocketReceiveFromResult received;
            try
            {
                received = await socket.ReceiveFromAsync(buffer, SocketFlags.None, any, stop).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (ObjectDisposedException)
            {
                return;
            }
            catch (SocketException)
            {
                continue;
            }

            lock (_lock)
            {
                try
                {
                    _engine.OnDatagram(port, (IPEndPoint)received.RemoteEndPoint, buffer.AsSpan(0, received.ReceivedBytes));
                }
                catch (Exception e) when (e is not OutOfMemoryException)
                {
                    // Un difetto nel trattare un datagramma non spegne la porta: si conta e si scrive (al più
                    // una riga al minuto, col solo tipo dell'errore, mai l'indirizzo).
                    InternalError(port, e);
                }
            }
        }
    }
}
