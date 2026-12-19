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
/// riuscito (relay muto) o lasciato a metà non lascia aperto il socket del <c>PROBE</c>. Dalla SNZ-74:
/// l'ospite manda <c>RELEASE</c> col suo gettone per la porta di un client legato che non c'è più (uscito
/// subito, o mai arrivato dopo il <c>BIND</c>), e smette quando il relay risponde; il client a cui il relay
/// dice «partita al completo» (rifiuto all'<c>ASK</c>) legge «Partita al completo», non «Partita chiusa».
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
        failures.AddRange(await TheHostReleasesTheLinksOfGoneClients(host, port.Value, port.Value + 2));
        failures.AddRange(await AFullMatchIsToldAsFull(host, mainScene, port.Value, port.Value + 2));
        return failures;
    }

    private static RelayParameters Relay(int relayPort, double openTimeout) => new("127.0.0.1", relayPort, relayPort, 2.0, openTimeout, 0.2, 10.0);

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

    private static async Task<List<string>> TheHostReleasesTheLinksOfGoneClients(Node host, int port, int relayPort)
    {
        var failures = new List<string>();
        var enet = new ENetMultiplayerPeer();
        enet.SetBindIP("127.0.0.1");
        var client = new ENetMultiplayerPeer();
        var fake = new PacketPeerUdp();
        var transport = NewTransport();
        var linkPort = port + 1;
        try
        {
            if (enet.CreateServer(port, 4) != Error.Ok || fake.Bind(relayPort, "127.0.0.1") != Error.Ok)
            {
                return ["relay: le porte della prova non si aprono"];
            }

            var relayHost = transport.OpenRelay(enet, Relay(relayPort, 5.0), Key, "127.0.0.1")!;
            var open = await Receive(host, transport, fake, data => RelayOpenRequest.TryDecode(data, out _));
            if (open is null)
            {
                return ["relay: l'ospite non manda OPEN"];
            }

            fake.SetDestAddress("127.0.0.1", open.Value.Port);
            fake.PutPacket(new RelayOpened(11, 110, 1100).Encode());
            await Until(host, transport, () => relayHost.Status == RelayHostStatus.Open, 2);

            // Il client «via relay» è un peer ENet che dall'ospite arriva dalla porta di legame linkPort (qui il
            // relay è 127.0.0.1, come il client); la porta del relay finto è un legame dove nessuno arriva mai.
            if (client.CreateClient("127.0.0.1", port, 0, 0, 0, linkPort) != Error.Ok)
            {
                return ["relay: il client della prova non parte"];
            }

            if (await Receive(host, transport, fake, data => RelayPoll.TryDecode(data, out _)) is null)
            {
                return ["relay: l'ospite non interroga la partita"];
            }

            fake.PutPacket(new RelayPending([linkPort, relayPort]).Encode());
            var connected = await Until(host, transport, () => client.GetConnectionStatus() == MultiplayerPeer.ConnectionStatus.Connected, 3, enet, client);
            if (!connected)
            {
                return ["relay: il client della prova non si collega all'ospite"];
            }

            // Un secondo collegato: nessun RELEASE per lui.
            var early = await Receive(host, transport, fake, data => RelayRelease.TryDecode(data, out var r) && r!.Port == linkPort, 1.0, enet, client);
            if (early is not null)
            {
                failures.Add("relay: l'ospite manda RELEASE per un client ancora collegato");
            }

            client.Close();
            var closedAt = Time.GetTicksMsec();
            var release = await Receive(host, transport, fake, data => RelayRelease.TryDecode(data, out var r) && r == new RelayRelease(11, 1100, linkPort), 3.0, enet);
            if (release is null)
            {
                failures.Add("relay: uscito il client, l'ospite non manda RELEASE della sua porta col gettone (il legame resterebbe 30 s)");
            }
            else if (Time.GetTicksMsec() - closedAt > 2000)
            {
                failures.Add($"relay: il RELEASE arriva {Time.GetTicksMsec() - closedAt} ms dopo l'uscita del client (atteso entro 2 s)");
            }

            // Il legame dove nessuno è mai arrivato dopo il BIND si libera anch'esso, dopo l'attesa.
            if (await Receive(host, transport, fake, data => RelayRelease.TryDecode(data, out var r) && r == new RelayRelease(11, 1100, relayPort), 5.0, enet) is null)
            {
                failures.Add("relay: un legame senza nessun client dopo il BIND non riceve RELEASE");
            }

            // Il relay risponde: l'ospite non lo ripete più.
            fake.PutPacket(new RelayReleased(11, linkPort).Encode());
            fake.PutPacket(new RelayReleased(11, relayPort).Encode());
            await Frames(host, transport, 5);
            while (fake.GetAvailablePacketCount() > 0)
            {
                fake.GetPacket();
            }

            if (await Receive(host, transport, fake, data => RelayRelease.TryDecode(data, out _), 1.0, enet) is not null)
            {
                failures.Add("relay: l'ospite ripete RELEASE anche dopo la risposta del relay");
            }
        }
        finally
        {
            transport.Close();
            client.Close();
            enet.Close();
            fake.Close();
        }

        return failures;
    }

    private static async Task<List<string>> AFullMatchIsToldAsFull(Node host, PackedScene mainScene, int port, int relayPort)
    {
        var failures = new List<string>();
        var main = mainScene.Instantiate<Main>();
        var fake = new PacketPeerUdp();
        host.AddChild(main);
        try
        {
            await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
            if (fake.Bind(relayPort, "127.0.0.1") != Error.Ok)
            {
                return ["relay: la porta del relay finto non si apre"];
            }

            var session = main.Session;
            var transport = NewTransport();
            session.Settings = NetworkSettings.Loopback(port, port + 1);
            session.Transport = transport;
            session.Relay = Relay(relayPort, 5.0);
            session.JoinAddresses = () => [];
            var code = new InviteCode(null, IPAddress.Parse("10.255.255.1"), port,
                new RelayInvite(new IPEndPoint(IPAddress.Loopback, relayPort), new RelayTicket(6, 66))).Encode();

            string? failed = null;
            session.JoinFailed += reason => failed = reason;
            session.Join(code);

            // Il relay finto: risponde al PROBE con la sua versione e all'ASK della partita 6 col rifiuto «al
            // completo»; il JOIN dal socket ENet resta senza risposta, come sul relay vero.
            var asked = false;
            var deadline = Time.GetTicksMsec() + 10_000;
            while (failed is null && Time.GetTicksMsec() < deadline)
            {
                while (fake.GetAvailablePacketCount() > 0)
                {
                    var data = fake.GetPacket();
                    fake.SetDestAddress(fake.GetPacketIP(), fake.GetPacketPort());
                    if (RelayProbe.IsProbe(data))
                    {
                        fake.PutPacket(new RelayProbeReply(RelayWire.ProtocolVersion).Encode());
                    }
                    else if (RelayAsk.TryDecode(data, out var ask) && ask == new RelayAsk(6, 66))
                    {
                        asked = true;
                        fake.PutPacket(new RelayRefusal(RelayRefusalCode.MatchFull).Encode());
                    }
                }

                await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
            }

            if (!asked)
            {
                failures.Add("relay: l'ingresso via relay non collegato non manda ASK della sua partita col segreto");
            }

            if (failed != RelayErrors.JoinMatchFull)
            {
                failures.Add($"relay: col relay che dice «partita al completo» l'ingresso dice «{failed}» (atteso {RelayErrors.JoinMatchFull})");
            }

            session.Leave();
        }
        finally
        {
            fake.Close();
            host.RemoveChild(main);
            main.Free();
        }

        return failures;
    }

    private static async Task<(byte[] Data, int Port)?> Receive(Node host, ITransportFactory transport, PacketPeerUdp socket, Func<byte[], bool> wanted,
        double seconds = 2.0, params MultiplayerPeer[] peers)
    {
        var deadline = Time.GetTicksMsec() + (ulong)(seconds * 1000);
        while (Time.GetTicksMsec() < deadline)
        {
            transport.Poll();
            PollPeers(peers);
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

    private static async Task<bool> Until(Node host, ITransportFactory transport, Func<bool> condition, double seconds, params MultiplayerPeer[] peers)
    {
        var deadline = Time.GetTicksMsec() + (ulong)(seconds * 1000);
        while (!condition() && Time.GetTicksMsec() < deadline)
        {
            transport.Poll();
            PollPeers(peers);
            await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
        }

        return condition();
    }

    private static void PollPeers(MultiplayerPeer[] peers)
    {
        foreach (var peer in peers)
        {
            if (peer.GetConnectionStatus() != MultiplayerPeer.ConnectionStatus.Disconnected)
            {
                peer.Poll();
            }
        }
    }
}
