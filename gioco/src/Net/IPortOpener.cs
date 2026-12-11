using System.Threading;

namespace Sanzen.Net;

/// <summary>
/// L'apertura della porta sul router (ARCHITETTURA §6.2, A-07) di <b>una</b> partita ospitata: ogni
/// sessione ne crea uno suo (<see cref="Transport.ITransportFactory.CreatePortOpener"/>) e toglie solo la
/// mappatura che ha aperto lui. Il gioco usa <see cref="UpnpPortOpener"/>; le prove automatiche ne mettono
/// uno finto (<c>gioco/test/rete/FakePortOpener</c>), perché nessuna corsa di un agente parla col router.
/// <see cref="Open"/> può bloccare per qualche secondo: <see cref="Session"/> la chiama su un thread.
/// </summary>
public interface IPortOpener
{
    /// <summary>
    /// Apre la porta. Se <paramref name="cancel"/> scatta prima della mappatura non la fa; se scatta
    /// durante, la toglie subito: in entrambi i casi l'esito è <see cref="PortOpenFailures.Cancelled"/>.
    /// </summary>
    PortOpenResult Open(int port, CancellationToken cancel);

    /// <summary>Toglie la mappatura aperta da <see cref="Open"/>; senza effetto se non c'è. Restituisce che cosa ha fatto, per il log.</summary>
    string Close(int port);
}
