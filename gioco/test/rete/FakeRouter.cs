using System.Collections.Generic;
using System.Threading;

namespace Sanzen.Tests.Net;

/// <summary>
/// Il router finto delle prove: come quello vero, ha una mappatura per porta e la toglie chiunque la
/// chieda (non sa quale partita l'ha aperta). Conta le aperture e le chiusure chieste, così una prova vede
/// se la porta resta aperta dopo la chiusura della partita, il cambio di sessione o l'uscita.
/// </summary>
public sealed class FakeRouter(bool succeed, string publicAddress, int openDelayMsec = 0)
{
    private readonly Lock _lock = new();
    private readonly HashSet<int> _mapped = [];

    public bool Succeed { get; } = succeed;

    public string PublicAddress { get; } = publicAddress;

    /// <summary>Quanto dura un'apertura: con un ritardo la prova può chiudere mentre è in corso.</summary>
    public int OpenDelayMsec { get; set; } = openDelayMsec;

    public int OpenCalls { get; private set; }

    /// <summary>Le aperture non ancora finite: all'uscita dal gioco devono essere zero.</summary>
    public int OpensInProgress { get; private set; }

    public int CloseCalls { get; private set; }

    public int Mapped
    {
        get
        {
            lock (_lock)
            {
                return _mapped.Count;
            }
        }
    }

    public bool IsMapped(int port)
    {
        lock (_lock)
        {
            return _mapped.Contains(port);
        }
    }

    internal void BeginOpen()
    {
        lock (_lock)
        {
            OpenCalls++;
            OpensInProgress++;
        }
    }

    internal void EndOpen()
    {
        lock (_lock)
        {
            OpensInProgress--;
        }
    }

    internal void Map(int port)
    {
        lock (_lock)
        {
            _mapped.Add(port);
        }
    }

    internal bool Unmap(int port)
    {
        lock (_lock)
        {
            CloseCalls++;
            return _mapped.Remove(port);
        }
    }

    internal void CountClose()
    {
        lock (_lock)
        {
            CloseCalls++;
        }
    }
}
