using System.Threading;

namespace Sanzen.Net;

/// <summary>
/// L'apritore del server dedicato (SNZ-291): non parla col router. La persona ha deciso che al server si entra sempre col
/// relay, senza porte aperte (SNZ-288), quindi il server non prova l'UPnP e lo scrive nel registro.
/// </summary>
public sealed class NoPortOpener : IPortOpener
{
    public PortOpenResult Open(int port, CancellationToken cancel) =>
        new(false, null, null, $"server dedicato: la porta {port} non si apre sul router, si entra col relay");

    public string Close(int port) => "nessuna mappatura da togliere";
}
