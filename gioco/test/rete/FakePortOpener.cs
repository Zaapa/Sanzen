using System.Threading;
using Sanzen.Net;

namespace Sanzen.Tests.Net;

/// <summary>
/// Sostituto di <see cref="UpnpPortOpener"/> per le prove automatiche (T-059, T-009): apre e toglie le
/// mappature sul <see cref="FakeRouter"/>, senza parlare con la rete, con la stessa regola del vero (ogni
/// apritore toglie solo la mappatura che ha aperto, e un'apertura annullata non ne lascia). Fallendo dà
/// il motivo del router vero della persona, «nessun gateway».
/// </summary>
public sealed class FakePortOpener(FakeRouter router) : IPortOpener
{
    private readonly Lock _lock = new();
    private bool _mapped;

    public FakePortOpener(bool succeed, string publicAddress)
        : this(new FakeRouter(succeed, publicAddress))
    {
    }

    public PortOpenResult Open(int port, CancellationToken cancel)
    {
        router.BeginOpen();
        try
        {
            if (router.OpenDelayMsec > 0)
            {
                Thread.Sleep(router.OpenDelayMsec);
            }

            lock (_lock)
            {
                if (cancel.IsCancellationRequested)
                {
                    return new PortOpenResult(false, null, PortOpenFailures.Cancelled, $"apertura della porta {port} annullata (router finto)");
                }

                if (!router.Succeed)
                {
                    return new PortOpenResult(false, null, PortOpenFailures.NoGateway, "nessun gateway UPnP trovato (router finto: fallimento simulato)");
                }

                router.Map(port);
                _mapped = true;
                return new PortOpenResult(true, router.PublicAddress, null, $"porta UDP {port} aperta (router finto)");
            }
        }
        finally
        {
            router.EndOpen();
        }
    }

    public string Close(int port)
    {
        lock (_lock)
        {
            if (!_mapped)
            {
                router.CountClose();
                return "nessuna mappatura da togliere";
            }

            _mapped = false;
            return router.Unmap(port)
                ? $"mappatura della porta {port} tolta (router finto)"
                : $"la mappatura della porta {port} non c'era più (router finto)";
        }
    }
}
