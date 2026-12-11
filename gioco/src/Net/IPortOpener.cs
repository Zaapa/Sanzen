namespace Sanzen.Net;

/// <summary>
/// L'apertura della porta sul router (ARCHITETTURA §6.2, A-07). Il gioco usa <see cref="UpnpPortOpener"/>;
/// le prove automatiche ne mettono uno finto al suo posto (<c>gioco/test/rete/FakePortOpener</c>), perché
/// nessuna corsa di un agente parla col router. <see cref="Open"/> può bloccare per qualche secondo:
/// <see cref="Session"/> la chiama fuori dal ciclo principale.
/// </summary>
public interface IPortOpener
{
    PortOpenResult Open(int port);

    /// <summary>Toglie la mappatura aperta da <see cref="Open"/>; senza effetto se non c'è. Restituisce che cosa ha fatto, per il log.</summary>
    string Close(int port);
}
