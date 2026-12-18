using System;
using System.IO;
using Godot;
using Sanzen.Core.Data.Parameters;
using Sanzen.Core.Net.Protocol;
using Sanzen.Net;
using Sanzen.Net.Transport;

namespace Sanzen.Tests.Net;

/// <summary>
/// Il trasporto di un client che tiene da parte tutto ciò che riceve (SNZ-306): quello di <paramref name="inner"/>, col peer
/// del client avvolto in <see cref="ReceivedPackets"/>, che scrive ogni pacchetto intero arrivato (RPC, stati, nascite) in
/// <paramref name="file"/>. strumenti/test-membri ci cerca poi i <c>memberId</c> degli altri giocatori: un client non deve
/// mai riceverli. Solo per le prove.
/// </summary>
public sealed class RecordingTransport(ITransportFactory inner, string file) : ITransportFactory
{
    public IPortOpener CreatePortOpener() => inner.CreatePortOpener();

    public Error CreateHost(string bindAddress, int port, int maxClients, out MultiplayerPeer? peer) =>
        inner.CreateHost(bindAddress, port, maxClients, out peer);

    public Error CreateClient(JoinDestination destination, string? bindAddress, int localPort, int relayControlPort, out MultiplayerPeer? peer)
    {
        var error = inner.CreateClient(destination, bindAddress, localPort, relayControlPort, out var created);
        peer = error == Error.Ok && created is not null ? new ReceivedPackets(created, file) : created;
        return error;
    }

    public IRelayHost? OpenRelay(MultiplayerPeer hostPeer, RelayParameters relay, byte[] groupKey, string bindAddress, uint fixedMatch = 0) =>
        inner.OpenRelay(hostPeer, relay, groupKey, bindAddress, fixedMatch);

    public void Poll() => inner.Poll();

    public string? JoinFailureCode() => inner.JoinFailureCode();

    public void Close() => inner.Close();
}

/// <summary>
/// Un peer che passa tutto a quello vero e scrive in coda a un file ogni pacchetto che riceve, così com'è arrivato a
/// <see cref="SceneMultiplayer"/>. I pacchetti si scrivono interi: un identificativo non si spezza fra due frammenti.
/// </summary>
public partial class ReceivedPackets : MultiplayerPeerExtension
{
    private readonly MultiplayerPeer _inner = null!;
    private readonly string _file = string.Empty;

    // Godot crea il tipo anche da sé, senza argomenti.
    public ReceivedPackets()
    {
    }

    public ReceivedPackets(MultiplayerPeer inner, string file)
    {
        _inner = inner;
        _file = file;
        _inner.PeerConnected += id => EmitSignal(MultiplayerPeer.SignalName.PeerConnected, id);
        _inner.PeerDisconnected += id => EmitSignal(MultiplayerPeer.SignalName.PeerDisconnected, id);
    }

    public override byte[] _GetPacketScript()
    {
        var packet = _inner.GetPacket();
        using (var stream = new FileStream(_file, FileMode.Append, System.IO.FileAccess.Write, FileShare.Read))
        {
            stream.Write(packet);
        }

        return packet;
    }

    public override Error _PutPacketScript(byte[] pBuffer) => _inner.PutPacket(pBuffer);

    public override int _GetAvailablePacketCount() => _inner.GetAvailablePacketCount();

    public override int _GetMaxPacketSize() => 1 << 24;

    public override int _GetPacketChannel() => _inner.GetPacketChannel();

    public override TransferModeEnum _GetPacketMode() => _inner.GetPacketMode();

    public override void _SetTransferChannel(int pChannel) => _inner.TransferChannel = pChannel;

    public override int _GetTransferChannel() => _inner.TransferChannel;

    public override void _SetTransferMode(TransferModeEnum pMode) => _inner.TransferMode = pMode;

    public override TransferModeEnum _GetTransferMode() => _inner.TransferMode;

    public override void _SetTargetPeer(int pPeer) => _inner.SetTargetPeer(pPeer);

    public override int _GetPacketPeer() => _inner.GetPacketPeer();

    public override bool _IsServer() => _inner.GetUniqueId() == 1;

    public override void _Poll() => _inner.Poll();

    public override void _Close() => _inner.Close();

    public override void _DisconnectPeer(int pPeer, bool pForce) => _inner.DisconnectPeer(pPeer, pForce);

    public override int _GetUniqueId() => _inner.GetUniqueId();

    public override void _SetRefuseNewConnections(bool pEnable) => _inner.RefuseNewConnections = pEnable;

    public override bool _IsRefusingNewConnections() => _inner.RefuseNewConnections;

    public override bool _IsServerRelaySupported() => _inner.IsServerRelaySupported();

    public override ConnectionStatus _GetConnectionStatus() => _inner.GetConnectionStatus();
}
