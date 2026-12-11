using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Net.Sockets;

namespace Sanzen.Prova.Relay;

/// <summary>
/// Il relay di PROVA di R-1 (SNZ-66), solo su 127.0.0.1: inoltra i datagrammi ENet senza leggerli, con una
/// porta propria per client verso l'ospite (RELAY.md §3.1), e misura il traffico per verso. Non ha limiti,
/// HMAC, chiave del gruppo né log ridotti: sono di R-2.
/// </summary>
public sealed class Relay(RelayOptions options) : IDisposable
{
    private const int UdpIpHeaderBytes = 28;
    private readonly Lock _lock = new();
    private readonly Dictionary<IPEndPoint, RelayLink> _links = [];
    private readonly Dictionary<IPEndPoint, int> _early = [];
    private readonly List<Sample> _samples = [];
    private readonly List<Socket> _sockets = [];
    private Socket _clientSocket = null!;
    private Socket _controlSocket = null!;
    private int _nextPort;
    private long _upBytes;
    private long _upPackets;
    private long _downBytes;
    private long _downPackets;
    private long _droppedBeforeBind;
    private long _droppedUnknown;
    private long _forwardTicks;
    private long _forwardMaxTicks;
    private long _forwards;
    private long _lastTrafficTicks;
    private int _binds;
    private bool _junkSent;
    private long _junkAtTicks;

    public int Run()
    {
        _nextPort = options.FirstLinkPort;
        _clientSocket = Open(options.ClientPort);
        _controlSocket = Open(options.ControlPort);
        Log($"in ascolto su 127.0.0.1: client {options.ClientPort}, controllo {options.ControlPort}, legami {options.FirstLinkPort}-{options.LastLinkPort}");
        Listen(_clientSocket, OnClientDatagram);
        Listen(_controlSocket, OnControlDatagram);

        var start = Stopwatch.GetTimestamp();
        var lastSample = start;
        long upB = 0, upP = 0, downB = 0, downP = 0;
        while (true)
        {
            Thread.Sleep(50);
            var now = Stopwatch.GetTimestamp();
            lock (_lock)
            {
                if (!_junkSent && _junkAtTicks != 0 && now >= _junkAtTicks)
                {
                    SendJunk();
                }

                if (Stopwatch.GetElapsedTime(lastSample, now).TotalSeconds >= 1)
                {
                    var seconds = Stopwatch.GetElapsedTime(lastSample, now).TotalSeconds;
                    var active = _links.Values.Count(l => l.Host is not null
                        && Stopwatch.GetElapsedTime(l.LastUpTicks, now).TotalSeconds < 1.5
                        && Stopwatch.GetElapsedTime(l.LastDownTicks, now).TotalSeconds < 1.5);
                    var sample = new Sample(active, (_upBytes - upB) / seconds, (_upPackets - upP) / seconds, (_downBytes - downB) / seconds, (_downPackets - downP) / seconds);
                    _samples.Add(sample);
                    if (_samples.Count % 5 == 0)
                    {
                        Log($"t={_samples.Count} s: legami attivi {active}, client->ospite {sample.UpBytes / 1024:F1} KB/s ({sample.UpPackets:F0} pacchetti/s), ospite->client {sample.DownBytes / 1024:F1} KB/s ({sample.DownPackets:F0} pacchetti/s)");
                    }

                    (upB, upP, downB, downP, lastSample) = (_upBytes, _upPackets, _downBytes, _downPackets, now);
                }

                var idle = _binds > 0 && Stopwatch.GetElapsedTime(_lastTrafficTicks, now).TotalSeconds > options.IdleExitSec;
                var expired = Stopwatch.GetElapsedTime(start, now).TotalSeconds > options.TimeoutSec;
                if (idle || expired)
                {
                    Log(idle ? $"nessun traffico da {options.IdleExitSec} s: chiudo" : "tempo scaduto: chiudo");
                    Summarize();
                    return idle ? 0 : 3;
                }
            }
        }
    }

    public void Dispose()
    {
        foreach (var socket in _sockets)
        {
            socket.Dispose();
        }
    }

    private Socket Open(int port)
    {
        var socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
        if (OperatingSystem.IsWindows())
        {
            // SIO_UDP_CONNRESET spento: un ICMP «porta irraggiungibile» non fa fallire la ricezione.
            socket.IOControl(unchecked((int)0x9800000C), [0, 0, 0, 0], null);
        }

        socket.Bind(new IPEndPoint(IPAddress.Loopback, port));
        _sockets.Add(socket);
        return socket;
    }

    private void Listen(Socket socket, Action<Socket, IPEndPoint, byte[], int, long> handler)
    {
        var thread = new Thread(() =>
        {
            var buffer = new byte[65536];
            while (true)
            {
                EndPoint from = new IPEndPoint(IPAddress.Any, 0);
                int length;
                try
                {
                    length = socket.ReceiveFrom(buffer, ref from);
                }
                catch (SocketException e) when (e.SocketErrorCode == SocketError.ConnectionReset)
                {
                    continue;
                }
                catch (ObjectDisposedException)
                {
                    return;
                }

                var received = Stopwatch.GetTimestamp();
                lock (_lock)
                {
                    handler(socket, (IPEndPoint)from, buffer, length, received);
                }
            }
        })
        { IsBackground = true };
        thread.Start();
    }

    private void OnClientDatagram(Socket socket, IPEndPoint from, byte[] buffer, int length, long received)
    {
        var data = buffer.AsSpan(0, length);
        _links.TryGetValue(from, out var link);
        if (RelayMessages.IsKind(data, 'J') && length == RelayMessages.JoinLength)
        {
            if (!RelayMessages.HasCredentials(data, options.Match, options.Secret))
            {
                Log($"JOIN da {from} con partita o segreto sbagliati: ignorato");
                return;
            }

            if (link is null)
            {
                if (_nextPort > options.LastLinkPort)
                {
                    Log($"JOIN da {from}: porte dei legami finite");
                    return;
                }

                var port = _nextPort++;
                link = new RelayLink(from, Open(port), port, _early.GetValueOrDefault(from)) { JoinTicks = received };
                _links[from] = link;
                Listen(link.Socket, OnLinkDatagram);
                Log($"JOIN da {from}: legame sulla porta {port} ({link.EarlyDatagrams} datagrammi dallo stesso ip:porta prima del JOIN)");
                _lastTrafficTicks = received;
            }

            return;
        }

        if (link is not null && !link.EnetSeen)
        {
            link.EnetSeen = true;
            Log($"primo datagramma ENet ({length} byte) da {from}, lo stesso ip:porta del JOIN: JOIN e ENet partono dallo stesso socket");
        }

        if (link?.Host is null)
        {
            if (link is null && !_early.ContainsKey(from))
            {
                Log($"datagramma da {from} senza JOIN: scartato");
            }

            _early[from] = _early.GetValueOrDefault(from) + 1;
            _droppedBeforeBind++;
            return;
        }

        if (!link.Forwarding)
        {
            link.Forwarding = true;
            Log($"primo inoltro {link.Client} -> ospite a {Stopwatch.GetElapsedTime(link.JoinTicks, received).TotalMilliseconds:F0} ms dal JOIN ({_early.GetValueOrDefault(from)} datagrammi ENet scartati in attesa del BIND)");
        }

        link.Socket.SendTo(data, link.Host);
        link.LastUpTicks = received;
        _upBytes += length;
        _upPackets++;
        Forwarded(received);
    }

    private void OnLinkDatagram(Socket socket, IPEndPoint from, byte[] buffer, int length, long received)
    {
        var link = _links.Values.First(l => l.Socket == socket);
        var data = buffer.AsSpan(0, length);
        if (RelayMessages.IsKind(data, 'B') && length == RelayMessages.BindLength)
        {
            if (!RelayMessages.HasCredentials(data, options.Match, options.Secret) || RelayMessages.BindPort(data) != link.Port)
            {
                Log($"BIND sulla porta {link.Port} da {from} non valido: ignorato");
                return;
            }

            if (link.Host is null)
            {
                link.Host = from;
                _binds++;
                _lastTrafficTicks = received;
                var same = options.HostEnetPort == 0 ? "porta ENet dell'ospite non data" : from.Port == options.HostEnetPort
                    ? $"è la porta ENet dell'ospite ({options.HostEnetPort}): il BIND parte dal socket ENet"
                    : $"NON è la porta ENet dell'ospite ({options.HostEnetPort})";
                Log($"BIND sulla porta {link.Port} da {from}: {same}; inoltro {link.Client} <-> {from} (legami {_binds})");
                if (_binds == options.JunkAfterBinds && options.JunkDelaySec >= 0)
                {
                    _junkAtTicks = received + (long)(options.JunkDelaySec * Stopwatch.Frequency);
                }
            }

            return;
        }

        if (link.Host is null || !from.Equals(link.Host))
        {
            _droppedUnknown++;
            return;
        }

        _clientSocket.SendTo(data, link.Client);
        link.LastDownTicks = received;
        _downBytes += length;
        _downPackets++;
        Forwarded(received);
    }

    private void OnControlDatagram(Socket socket, IPEndPoint from, byte[] buffer, int length, long received)
    {
        var data = buffer.AsSpan(0, length);
        if (!RelayMessages.IsKind(data, 'Q') || length != RelayMessages.PollLength || !RelayMessages.HasCredentials(data, options.Match, options.Secret))
        {
            return;
        }

        var pending = _links.Values.Where(l => l.Host is null).Select(l => l.Port).ToList();
        socket.SendTo(RelayMessages.PollReply(pending), from);
    }

    private void Forwarded(long received)
    {
        var elapsed = Stopwatch.GetTimestamp() - received;
        _forwardTicks += elapsed;
        _forwardMaxTicks = Math.Max(_forwardMaxTicks, elapsed);
        _forwards++;
        _lastTrafficTicks = received;
    }

    /// <summary>
    /// Datagrammi non ENet verso l'ospite (RELAY.md §3.1, punto c): dalla porta del primo legame (un
    /// indirizzo che l'ospite conosce come peer) e da una porta sconosciuta.
    /// </summary>
    private void SendJunk()
    {
        _junkSent = true;
        var link = _links.Values.Where(l => l.Host is not null).OrderBy(l => l.Port).First();
        var random = new Random(66);
        var noise = new byte[1200];
        random.NextBytes(noise);
        byte[][] junk =
        [
            [],
            [0xFF],
            "SNZJ_non_ENet___"u8.ToArray(),
            "ciao, sono un datagramma che non e' ENet"u8.ToArray(),
            [0x0F, 0xFF, 0x12, 0x34, 0x99, 0x00, 0x00, 0x01],
            noise[..64],
            noise,
        ];
        using var stranger = Open(options.JunkPort);
        var count = 0;
        foreach (var datagram in junk)
        {
            link.Socket.SendTo(datagram, link.Host!);
            stranger.SendTo(datagram, link.Host!);
            count += 2;
        }

        _sockets.Remove(stranger);
        Log($"mandati all'ospite {link.Host} {count} datagrammi non ENet ({junk.Length} forme, da 0 a 1200 byte): metà dalla porta del legame {link.Port}, metà dalla porta sconosciuta {options.JunkPort}");
    }

    private void Summarize()
    {
        var full = _samples.Where(s => s.ActiveLinks >= options.FullLinks).ToList();
        Log($"totale: client->ospite {_upBytes} byte in {_upPackets} pacchetti, ospite->client {_downBytes} byte in {_downPackets} pacchetti; scartati prima del BIND {_droppedBeforeBind}, da indirizzi sconosciuti {_droppedUnknown}; legami {_links.Count}, BIND {_binds}");
        var forwardMicro = _forwards == 0 ? 0 : _forwardTicks * 1_000_000.0 / Stopwatch.Frequency / _forwards;
        Log($"tempo d'inoltro nel relay: medio {forwardMicro:F1} µs, massimo {_forwardMaxTicks * 1_000_000.0 / Stopwatch.Frequency:F1} µs su {_forwards} datagrammi");
        if (full.Count == 0)
        {
            Log($"MISURA: nessun secondo con {options.FullLinks} legami attivi");
            return;
        }

        var up = full.Average(s => s.UpBytes);
        var upP = full.Average(s => s.UpPackets);
        var down = full.Average(s => s.DownBytes);
        var downP = full.Average(s => s.DownPackets);
        var wireUp = up + (upP * UdpIpHeaderBytes);
        var wireDown = down + (downP * UdpIpHeaderBytes);
        Log(string.Create(CultureInfo.InvariantCulture,
            $"MISURA su {full.Count} s con {options.FullLinks} legami attivi: client->ospite {up / 1024:F1} KB/s di dati UDP ({upP:F0} pacchetti/s, {up / Math.Max(upP, 1):F0} byte a pacchetto), ospite->client {down / 1024:F1} KB/s ({downP:F0} pacchetti/s, {down / Math.Max(downP, 1):F0} byte a pacchetto); "
            + $"con le intestazioni UDP/IP: entrata nel relay {(wireUp + wireDown) / 1024:F1} KB/s = {(wireUp + wireDown) * 8 / 1_000_000:F2} Mbit/s, uscita uguale; "
            + $"picco al secondo {full.Max(s => s.UpBytes + s.DownBytes) / 1024:F1} KB/s; in 3 ore {(wireUp + wireDown) * 3 * 3600 / 1e9:F2} GB per verso"));
    }

    private sealed record Sample(int ActiveLinks, double UpBytes, double UpPackets, double DownBytes, double DownPackets);

    private static void Log(string message)
    {
        Console.WriteLine($"[relay-prova] {message}");
        Console.Out.Flush();
    }
}
