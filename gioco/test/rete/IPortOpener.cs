namespace Sanzen.Tests.Net;

/// <summary>
/// Apertura della porta sul router (A-07). La prova automatica usa solo <see cref="FakePortOpener"/>:
/// nessuna corsa di un agente parla col router. <see cref="UpnpPortOpener"/> e' per la lista di
/// collaudo della persona.
/// </summary>
public interface IPortOpener
{
    PortOpenResult Open(int port);

    /// <summary>Toglie la mappatura aperta da <see cref="Open"/>; senza effetto se non c'e'.</summary>
    string Close(int port);
}

/// <param name="Success">La porta e' aperta.</param>
/// <param name="PublicAddress">L'indirizzo pubblico letto dal router, se c'e'.</param>
/// <param name="Detail">Il motivo del fallimento, o che cosa e' stato fatto.</param>
public sealed record PortOpenResult(bool Success, string? PublicAddress, string Detail);
