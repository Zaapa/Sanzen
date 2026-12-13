using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Threading;

namespace Sanzen.Tests.Net;

/// <summary>
/// Una rete lenta finta, per le prove a più processi (SNZ-92): un passacarte UDP sul loopback fra un client e l'ospite,
/// che tiene ogni pacchetto per un tempo fisso, in tutti e due i versi, senza cambiarne l'ordine e, se non gli si chiede, senza
/// perderne. Il client si collega a <paramref name="port"/> invece che all'ospite. Solo 127.0.0.1.
/// </summary>
/// <param name="port">La porta a cui si collega il client.</param>
/// <param name="hostSide">La porta da cui l'ospite vede arrivare il client.</param>
/// <param name="hostPort">La porta dell'ospite.</param>
/// <param name="delayMsec">Il ritardo di un verso, in millisecondi.</param>
/// <param name="lossPercent">Quanti pacchetti su cento si perdono, in tutti e due i versi (SNZ-23).</param>
public sealed class DelayedLoopback(int port, int hostSide, int hostPort, int delayMsec, int lossPercent = 0) : IDisposable
{
    // Su Windows un pacchetto verso una porta chiusa fa fallire la lettura seguente: qui non interessa.
    private const int SioUdpConnReset = -1744830452;

    private readonly Socket _toClient = Open(port);
    private readonly Socket _toHost = Open(hostSide);
    private readonly Queue<(long Due, bool FromClient, byte[] Data)> _waiting = new();
    private readonly byte[] _buffer = new byte[65536];
    private readonly Random _luck = new(port);
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private EndPoint? _client;
    private Thread? _thread;
    private volatile bool _stopped;

    public void Start()
    {
        _thread = new Thread(Run) { IsBackground = true, Name = "rete lenta" };
        _thread.Start();
    }

    public void Dispose()
    {
        _stopped = true;
        _thread?.Join(1000);
        _toClient.Dispose();
        _toHost.Dispose();
    }

    private static Socket Open(int port)
    {
        var socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp) { Blocking = false };
        if (OperatingSystem.IsWindows())
        {
            socket.IOControl(SioUdpConnReset, [0], null);
        }

        socket.Bind(new IPEndPoint(IPAddress.Loopback, port));
        return socket;
    }

    private void Run()
    {
        var host = new IPEndPoint(IPAddress.Loopback, hostPort);
        while (!_stopped)
        {
            Receive(_toClient, true);
            Receive(_toHost, false);
            while (_waiting.TryPeek(out var next) && next.Due <= _clock.ElapsedMilliseconds)
            {
                _waiting.Dequeue();
                if (next.FromClient)
                {
                    _toHost.SendTo(next.Data, host);
                }
                else if (_client is not null)
                {
                    _toClient.SendTo(next.Data, _client);
                }
            }

            Thread.Sleep(1);
        }
    }

    private void Receive(Socket socket, bool fromClient)
    {
        while (socket.Available > 0)
        {
            EndPoint from = new IPEndPoint(IPAddress.Any, 0);
            var length = socket.ReceiveFrom(_buffer, ref from);
            if (fromClient)
            {
                _client = from;
            }

            if (_luck.Next(100) < lossPercent)
            {
                continue;
            }

            _waiting.Enqueue((_clock.ElapsedMilliseconds + delayMsec, fromClient, _buffer[..length]));
        }
    }
}
