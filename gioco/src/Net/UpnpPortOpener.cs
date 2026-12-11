using System.Threading;
using Godot;

namespace Sanzen.Net;

/// <summary>
/// L'apertura vera con la classe <c>UPNP</c> di Godot (dalla prova T-059) per una partita ospitata:
/// scoperta del gateway, indirizzo esterno, mappatura UDP senza scadenza, tolta da <see cref="Close"/>
/// quando la partita si chiude. Ogni sessione ha il suo oggetto (e la sua mappatura): la chiusura di una
/// partita non tocca quella di un'altra. <see cref="Open"/> blocca fino a 2 s nella scoperta e si
/// annulla con il token (prima della mappatura, o togliendola subito dopo). Le prove automatiche non la
/// usano mai: la prova vera è nella lista di collaudo della persona.
/// </summary>
public sealed class UpnpPortOpener : IPortOpener
{
    private const string Description = "Sanzen";
    private const int DiscoverTimeoutMsec = 2000;
    private const int DiscoverTtl = 2;
    private readonly Upnp _upnp = new();
    private readonly Lock _lock = new();
    private bool _mapped;

    public PortOpenResult Open(int port, CancellationToken cancel)
    {
        var discover = (Upnp.UpnpResult)_upnp.Discover(DiscoverTimeoutMsec, DiscoverTtl, "InternetGatewayDevice");
        if (cancel.IsCancellationRequested)
        {
            return Cancelled(port);
        }

        if (discover != Upnp.UpnpResult.Success)
        {
            return new PortOpenResult(false, null, PortOpenFailures.DiscoveryFailed, $"scoperta del gateway fallita ({discover})");
        }

        var gateway = _upnp.GetGateway();
        if (gateway is null || !gateway.IsValidGateway())
        {
            return new PortOpenResult(false, null, PortOpenFailures.NoGateway, "nessun gateway UPnP valido sulla rete");
        }

        var external = _upnp.QueryExternalAddress();
        lock (_lock)
        {
            if (cancel.IsCancellationRequested)
            {
                return Cancelled(port);
            }

            var mapping = (Upnp.UpnpResult)_upnp.AddPortMapping(port, port, Description, "UDP", 0);
            if (mapping != Upnp.UpnpResult.Success)
            {
                return new PortOpenResult(false, external, PortOpenFailures.MappingRefused, $"mappatura della porta UDP {port} rifiutata ({mapping})");
            }

            _mapped = true;
        }

        // Annullata mentre si apriva: la mappatura appena fatta si toglie subito.
        if (cancel.IsCancellationRequested)
        {
            Close(port);
            return Cancelled(port);
        }

        return new PortOpenResult(true, external, null, $"porta UDP {port} aperta sul gateway");
    }

    public string Close(int port)
    {
        lock (_lock)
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

    private static PortOpenResult Cancelled(int port) =>
        new(false, null, PortOpenFailures.Cancelled, $"apertura della porta UDP {port} annullata: la partita si è chiusa");
}
