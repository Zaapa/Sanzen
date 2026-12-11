namespace Sanzen.Core.Net.Protocol;

/// <summary>
/// Le frequenze della sincronizzazione (ARCHITETTURA §6.3, T-010). Non sono numeri di bilanciamento:
/// sono la forma del protocollo, come <see cref="NetProtocol"/>, e cambiarle cambia ciò che si vede in
/// rete, non la partita.
/// </summary>
public static class NetTiming
{
    /// <summary>Ogni quanto il client manda all'ospite posizione e direzione del proprio personaggio (30 Hz).</summary>
    public const int OwnStateIntervalMsec = 33;

    /// <summary>Ogni quanto l'ospite manda lo stato delle entità mobili ai client (20 Hz).</summary>
    public const double StateIntervalSec = 0.05;

    /// <summary>Il ritardo con cui chi riceve mostra uno stato, per avere sempre due campioni fra cui interpolare.</summary>
    public const int InterpolationDelayMsec = 100;

    /// <summary>Quanto passato tiene il registro degli stati di un'entità.</summary>
    public const int HistoryMsec = 3000;
}
