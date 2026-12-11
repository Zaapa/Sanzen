using Sanzen.Net;

namespace Sanzen.Tests.Net;

/// <summary>
/// Sostituto del router per le prove automatiche (T-059, T-009): riesce o fallisce come gli si dice,
/// senza parlare con la rete. Fallendo dà il motivo del router vero della persona, «nessun gateway».
/// </summary>
public sealed class FakePortOpener(bool succeed, string publicAddress) : IPortOpener
{
    public PortOpenResult Open(int port) => succeed
        ? new PortOpenResult(true, publicAddress, null, $"porta UDP {port} aperta (router finto)")
        : new PortOpenResult(false, null, PortOpenFailures.NoGateway, "nessun gateway UPnP trovato (router finto: fallimento simulato)");

    public string Close(int port) => succeed
        ? $"mappatura della porta {port} tolta (router finto)"
        : "nessuna mappatura da togliere";
}
