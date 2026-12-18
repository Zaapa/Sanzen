namespace Sanzen.Relay;

/// <summary>
/// I limiti di RELAY.md §5.1, dalla configurazione (sezione <c>limits</c>). I valori di default sono
/// quelli della proposta approvata; la banda per partita è ricalcolata sulla misura di R-1
/// (docs/prove/relay-prova.md: 0,9 Mbit/s per verso con ~32 corpi in movimento).
/// </summary>
public sealed record RelayLimits
{
    /// <summary>Partite aperte insieme, in tutto.</summary>
    public int MaxMatches { get; init; } = 4;

    /// <summary>Partite aperte insieme dallo stesso indirizzo IP dell'ospite; oltre, la più vecchia si chiude («riaperta»).</summary>
    public int MaxMatchesPerHostAddress { get; init; } = 1;

    /// <summary>Legami (client) per partita: 3 client più uno per ricevere «Partita piena» dall'ospite.</summary>
    public int MaxLinksPerMatch { get; init; } = 4;

    /// <summary>Banda per partita e per verso, in Mbit/s contati coi byte di UDP/IP; oltre, si scarta.</summary>
    public double MatchMbitPerSecond { get; init; } = 6.0;

    /// <summary>Una partita senza traffico dall'ospite, o un legame senza traffico, si chiude dopo tanti secondi.</summary>
    public int IdleSeconds { get; init; } = 30;

    /// <summary>Durata massima di una partita aperta con <c>OPEN</c>, in ore (non vale per la partita fissa: <see cref="FixedLeaseHours"/>).</summary>
    public double MaxMatchHours { get; init; } = 12;

    /// <summary>Richieste al relay (controllo, <c>JOIN</c>, <c>BIND</c>) al secondo per indirizzo IP.</summary>
    public int RequestsPerSecond { get; init; } = 5;

    /// <summary>Credenziali sbagliate (segreto, chiave, gettone) dopo le quali l'indirizzo è ignorato.</summary>
    public int FailuresBeforeBlock { get; init; } = 5;

    /// <summary>La finestra in cui si contano le credenziali sbagliate, in secondi.</summary>
    public int FailureWindowSeconds { get; init; } = 60;

    /// <summary>Per quanto un indirizzo bloccato è ignorato, in minuti.</summary>
    public int BlockMinutes { get; init; } = 10;

    /// <summary>Scarto massimo fra l'istante di <c>OPEN</c>, <c>CLAIM</c> o <c>RENEW</c> e l'orologio del relay, in secondi.</summary>
    public int ClockSkewSeconds { get; init; } = 60;

    /// <summary>
    /// L'affitto della partita fissa, in ore (SNZ-295): ogni <c>CLAIM</c> e ogni <c>RENEW</c> lo fanno ripartire; senza un rinnovo
    /// valido la partita fissa si chiude alla scadenza. Il server dedicato rinnova ogni ora.
    /// </summary>
    public double FixedLeaseHours { get; init; } = 12;
}
