namespace Sanzen.Tests.Net;

/// <summary>Sostituto del router per la prova automatica: riesce o fallisce come gli si dice.</summary>
public sealed class FakePortOpener(bool succeed, string publicAddress) : IPortOpener
{
    public PortOpenResult Open(int port) => succeed
        ? new PortOpenResult(true, publicAddress, $"porta UDP {port} aperta (router finto)")
        : new PortOpenResult(false, null, "nessun gateway UPnP trovato (router finto: fallimento simulato)");

    public string Close(int port) => succeed
        ? $"mappatura della porta {port} tolta (router finto)"
        : "nessuna mappatura da togliere";
}
