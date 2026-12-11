using Godot;

namespace Sanzen.Tests.Net;

/// <summary>
/// Apertura vera con la classe <c>UPNP</c> di Godot: scoperta del gateway, indirizzo esterno,
/// mappatura UDP senza scadenza tolta da <see cref="Close"/>. Si usa SOLO con
/// <c>strumenti/test-net -Upnp vero</c>, lanciato dalla persona (lista di collaudo di T-059):
/// le corse degli agenti non parlano col router. <c>Discover</c> blocca fino a 2 s: in T-009 va
/// su un thread, non sul ciclo principale.
/// </summary>
public sealed class UpnpPortOpener : IPortOpener
{
    private const string Description = "Sanzen (prova T-059)";
    private readonly Upnp _upnp = new();
    private bool _mapped;

    public PortOpenResult Open(int port)
    {
        var discover = (Upnp.UpnpResult)_upnp.Discover(2000, 2, "InternetGatewayDevice");
        if (discover != Upnp.UpnpResult.Success)
        {
            return new PortOpenResult(false, null, $"scoperta del gateway fallita ({discover})");
        }

        var gateway = _upnp.GetGateway();
        if (gateway is null || !gateway.IsValidGateway())
        {
            return new PortOpenResult(false, null, "nessun gateway UPnP valido sulla rete");
        }

        var external = _upnp.QueryExternalAddress();
        var mapping = (Upnp.UpnpResult)_upnp.AddPortMapping(port, port, Description, "UDP", 0);
        if (mapping != Upnp.UpnpResult.Success)
        {
            return new PortOpenResult(false, external, $"mappatura della porta UDP {port} rifiutata ({mapping})");
        }

        _mapped = true;
        return new PortOpenResult(true, external, $"porta UDP {port} aperta sul gateway");
    }

    public string Close(int port)
    {
        if (!_mapped)
        {
            return "nessuna mappatura da togliere";
        }

        var result = (Upnp.UpnpResult)_upnp.DeletePortMapping(port, "UDP");
        _mapped = false;
        return $"mappatura della porta UDP {port} tolta ({result})";
    }
}
