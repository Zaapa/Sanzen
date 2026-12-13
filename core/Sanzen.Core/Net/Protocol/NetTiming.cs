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

    /// <summary>
    /// Di quanto una richiesta può arrivare prima che sull'ospite finisca la ricarica: sul client è finita, ma la rete
    /// porta un messaggio più in fretta del precedente. Lo stesso margine di <see cref="MoveAuthority.ClockMarginMsec"/>.
    /// </summary>
    public const int CooldownMarginMsec = 250;

    /// <summary>
    /// Al più quanto dopo l'ospite decide un colpo su chi è collegato (SNZ-113): il giro della rete più <see cref="InterpolationDelayMsec"/>,
    /// fino a questo tetto. Con un giro più lungo di 200 ms la schivata va fatta un poco prima di ciò che si vede.
    /// </summary>
    public const int MaxBlowDelayMsec = 300;

    /// <summary>Ogni quanto l'ospite ridice l'ora della partita ai client, in secondi (SNZ-23).</summary>
    public const double TimeIntervalSec = 2;

    /// <summary>Dopo quanto silenzio dell'ospite un client ferma la sua ora, in secondi: più di due messaggi, uno può tardare.</summary>
    public const double TimeSilenceSec = 5;

    /// <summary>Quanto passato tiene il registro degli stati di un'entità.</summary>
    public const int HistoryMsec = 3000;
}
