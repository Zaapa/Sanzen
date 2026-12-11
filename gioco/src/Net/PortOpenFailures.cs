namespace Sanzen.Net;

/// <summary>I motivi per cui la porta non si apre sul router; la UI li traduce con <c>error.&lt;codice&gt;</c>.</summary>
public static class PortOpenFailures
{
    /// <summary>La ricerca del router sulla rete non è riuscita.</summary>
    public const string DiscoveryFailed = "port.discovery_failed";

    /// <summary>Nessun router compatibile (UPnP spento, o rete senza UPnP).</summary>
    public const string NoGateway = "port.no_gateway";

    /// <summary>Il router ha rifiutato la mappatura della porta.</summary>
    public const string MappingRefused = "port.mapping_refused";

    /// <summary>La partita si è chiusa mentre la porta si apriva: nessuna mappatura resta sul router.</summary>
    public const string Cancelled = "port.cancelled";
}
