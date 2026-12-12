using System;
using System.Collections.Generic;
using System.Net;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Parameters;
using Sanzen.Core.Net.Protocol;
using Sanzen.Core.Net.Relay;
using Sanzen.Net;
using Sanzen.Net.Transport;
using Sanzen.Tests.Net;

namespace Sanzen.Tests;

/// <summary>
/// Livello 2 di R-3 (SNZ-68), senza il relay vero: un relay finto è un socket UDP su 127.0.0.1 (la terza
/// porta di strumenti/test-game, dove nessuno ascolta). Il canale di controllo dell'ospite crede solo al
/// relay (indirizzo e porta di controllo): un datagramma di un altro mittente non lo fa fallire né gli
/// cambia partita, e a partita aperta un <c>OPENED</c> di un'altra partita si ignora; un <c>OPENED</c>
/// arrivato dopo il tempo d'attesa riceve subito un <c>CLOSE</c>. Sul client, un ingresso via relay non
/// riuscito (relay muto) o lasciato a metà non lascia aperto il socket del <c>PROBE</c>.
/// </summary>
public static class RelayCheck
{
    private static readonly byte[] Key = Convert.FromHexString("00112233445566778899AABBCCDDEEFF");

    public static async Task<List<string>> Run(Node host, PackedScene mainScene)
    {
        var port = HostJoinCheck.PortFromCommandLine();
        if (port is null)
        {
            return ["relay: la prova non ha la porta (--net-port=… dopo --)"];
        }

        var failures = new List<string>();
        failures.AddRange(await TheHostBelievesOnlyTheRelay(host, port.Value, port.Value + 2));
        failures.AddRange(await ALateOpenedIsClosed(host, port.Value, port.Value + 2));
        failures.AddRange(await AFailedJoinClosesItsSockets(host, mainScene, port.Value, port.Value + 2));
        return failures;
    }

    private static RelayParameters Relay(int relayPort, double openTimeout) => new("127.0.0.1", relayPort, relayPort, 2.0, openTimeout, 0.2);

    private static RelayTransport NewTransport() => new(new EnetUpnpTransport(() => new FakePortOpener(false, string.Empty)));

    private static async Task<List<string>> TheHostBelievesOnlyTheRelay(Node host, int port, int relayPort)
    {
        var failures = new List<string>();
        var enet = new ENetMultiplayerPeer();
        enet.SetBindIP("127.0.0.1");
        var fake = new PacketPeerUdp();
        var stranger = new PacketPeerUdp();
        var transport = NewTransport();
        try
        {
            if (enet.CreateServer(port, 4) != Error.Ok || fake.Bind(relayPort, "127.0.0.1") != Error.Ok || stranger.Bind(0, "127.0.0.1") != Error.Ok)
            {
                return ["relay: le porte della prova non si aprono"];
            }

            var relayHost = transport.OpenRelay(enet, Relay(relayPort, 5.0), Key, "127.0.0.1")!;
            var open = await Receive(host, transport, fake, data => RelayOpenRequest.TryDecode(data, out var r) && r!.IsSignedWith(Key));
            if (open is null)
            {
                return ["relay: l'ospite non manda OPEN firmato con la chiave del gruppo"];
            }

            var channel = open.Value.Port;
            stranger.SetDestAddress("127.0.0.1", channel);
            fake.SetDestAddress("127.0.0.1", channel);

            // Un altro mittente finge un rifiuto e un'apertura: l'ospite aspetta ancora il relay.
            stranger.PutPacket(new RelayRefusal(RelayRefusalCode.Full).Encode());
            stranger.PutPacket(new RelayOpened(666, 1, 2).Encode());
            await Frames(host, transport, 10);
            if (relayHost.Status != RelayHostStatus.Opening)
            {
                failures.Add($"relay: un datagramma di un altro mittente cambia lo stato dell'ospite ({relayHost.Status}, {relayHost.FailureCode}, {relayHost.Ticket})");
            }

            fake.PutPacket(new RelayOpened(7, 70, 700).Encode());
            await Until(host, transport, () => relayHost.Status != RelayHostStatus.Opening, 2);
            if (relayHost.Status != RelayHostStatus.Open || relayHost.Ticket != new RelayTicket(7, 70))
            {
                failures.Add($"relay: l'OPENED del relay non apre la partita 7 ({relayHost.Status}, {relayHost.Ticket})");
                return failures;
            }

            // A partita aperta: un'altra partita dal relay stesso e un rifiuto di un altro mittente si ignorano.
            fake.PutPacket(new RelayOpened(8, 80, 800).Encode());
            stranger.PutPacket(new RelayRefusal(RelayRefusalCode.UnknownMatch).Encode());
            await Frames(host, transport, 10);
            if (relayHost.Status != RelayHostStatus.Open || relayHost.Ticket?.MatchId != 7)
            {
                failures.Add($"relay: a partita aperta un OPENED d'altra partita o un rifiuto falso la cambiano ({relayHost.Status}, {relayHost.Ticket})");
            }

            if (await Receive(host, transport, fake, data => RelayPoll.TryDecode(data, out var p) && p == new RelayPoll(7, 700)) is null)
            {
                failures.Add("relay: l'ospite non interroga la partita 7 col suo gettone");
            }

            relayHost.Close();
            if (await Receive(host, transport, fake, data => RelayClose.TryDecode(data, out var c) && c == new RelayClose(7, 700)) is null)
            {
                failures.Add("relay: chiudendo, l'ospite non manda CLOSE della partita 7 col suo gettone");
            }
        }
        finally
        {
            transport.Close();
            enet.Close();
            fake.Close();
            stranger.Close();
        }

        return failures;
    }

    private static async Task<List<string>> ALateOpenedIsClosed(Node host, int port, int relayPort)
    {
        var failures = new List<string>();
        var enet = new ENetMultiplayerPeer();
        enet.SetBindIP("127.0.0.1");
        var fake = new PacketPeerUdp();
        var transport = NewTransport();
        try
        {
            if (enet.CreateServer(port, 4) != Error.Ok || fake.Bind(relayPort, "127.0.0.1") != Error.Ok)
            {
                return ["relay: le porte della prova non si aprono"];
            }

            var relayHost = transport.OpenRelay(enet, Relay(relayPort, 0.5), Key, "127.0.0.1")!;
            var open = await Receive(host, transport, fake, data => RelayOpenRequest.TryDecode(data, out _));
            await Until(host, transport, () => relayHost.Status != RelayHostStatus.Opening, 2);
            if (open is null || relayHost.FailureCode != RelayErrors.Unreachable)
            {
                return [$"relay: senza risposta entro il tempo l'ospite non dice «relay non raggiungibile» ({relayHost.FailureCode})"];
            }

            fake.SetDestAddress("127.0.0.1", open.Value.Port);
            fake.PutPacket(new RelayOpened(9, 90, 900).Encode());
            if (await Receive(host, transport, fake, data => RelayClose.TryDecode(data, out var c) && c == new RelayClose(9, 900)) is null)
            {
                failures.Add("relay: un OPENED arrivato dopo l'attesa non riceve subito CLOSE (la partita resterebbe aperta fino all'inattività)");
            }

            if (relayHost.Status != RelayHostStatus.Failed)
            {
                failures.Add($"relay: un OPENED in ritardo riapre la partita ({relayHost.Status})");
            }
        }
        finally
        {
            transport.Close();
            enet.Close();
            fake.Close();
        }

        return failures;
    }

    private static async Task<List<string>> AFailedJoinClosesItsSockets(Node host, PackedScene mainScene, int port, int relayPort)
    {
        var failures = new List<string>();
        var main = mainScene.Instantiate<Main>();
        host.AddChild(main);
        try
        {
            await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
            var session = main.Session;
            var transport = NewTransport();
            session.Settings = NetworkSettings.Loopback(port, port + 1);
            session.Transport = transport;
            session.Relay = Relay(relayPort, 5.0);
            session.JoinAddresses = () => [];
            var code = new InviteCode(null, IPAddress.Parse("10.255.255.1"), port,
                new RelayInvite(new IPEndPoint(IPAddress.Loopback, relayPort), new RelayTicket(5, 55))).Encode();

            string? failed = null;
            session.JoinFailed += reason => failed = reason;
            if (session.Join(code) is not null || !transport.HasClientSockets)
            {
                failures.Add("relay: «Unisciti» col codice di formato 2 non parte via relay");
            }

            var deadline = Time.GetTicksMsec() + 10_000;
            while (failed is null && Time.GetTicksMsec() < deadline)
            {
                await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
            }

            if (failed != RelayErrors.JoinUnreachable || transport.HasClientSockets)
            {
                failures.Add($"relay: col relay muto l'ingresso dice «{failed}» (atteso {RelayErrors.JoinUnreachable}) e tiene aperto il socket del PROBE: {transport.HasClientSockets}");
            }

            session.Join(code);
            await host.ToSignal(host.GetTree().CreateTimer(0.3), SceneTreeTimer.SignalName.Timeout);
            session.Leave();
            if (transport.HasClientSockets)
            {
                failures.Add("relay: lasciando l'ingresso a metà resta aperto il socket del PROBE");
            }
        }
        finally
        {
            host.RemoveChild(main);
            main.Free();
        }

        return failures;
    }

    private static async Task<(byte[] Data, int Port)?> Receive(Node host, ITransportFactory transport, PacketPeerUdp socket, Func<byte[], bool> wanted)
    {
        var deadline = Time.GetTicksMsec() + 2000;
        while (Time.GetTicksMsec() < deadline)
        {
            transport.Poll();
            while (socket.GetAvailablePacketCount() > 0)
            {
                var data = socket.GetPacket();
                if (wanted(data))
                {
                    return (data, socket.GetPacketPort());
                }
            }

            await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
        }

        return null;
    }

    private static async Task Frames(Node host, ITransportFactory transport, int count)
    {
        for (var i = 0; i < count; i++)
        {
            transport.Poll();
            await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
        }
    }

    private static async Task Until(Node host, ITransportFactory transport, Func<bool> condition, double seconds)
    {
        var deadline = Time.GetTicksMsec() + (ulong)(seconds * 1000);
        while (!condition() && Time.GetTicksMsec() < deadline)
        {
            transport.Poll();
            await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
        }
    }
}
