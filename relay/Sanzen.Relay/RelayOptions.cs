namespace Sanzen.Relay;

/// <summary>
/// La configurazione del relay, letta da un file JSON (<c>relay/relay.esempio.json</c> è l'esempio). La
/// chiave del gruppo non sta qui: sta nel file <see cref="GroupKeyFile"/>, fuori dal repository.
/// </summary>
public sealed record RelayOptions
{
    /// <summary>L'interruttore: <c>false</c> e il relay non apre nessuna porta.</summary>
    public bool Enabled { get; init; } = true;

    /// <summary>L'indirizzo IPv4 d'ascolto: 0.0.0.0 sul server, 127.0.0.1 nelle prove.</summary>
    public string ListenAddress { get; init; } = "0.0.0.0";

    /// <summary>La porta del traffico ENet dei client (e dei loro <c>JOIN</c>).</summary>
    public int ClientPort { get; init; } = 27450;

    /// <summary>La porta del canale di controllo (<c>OPEN</c>, <c>POLL</c>, <c>CLOSE</c>, <c>PROBE</c>).</summary>
    public int ControlPort { get; init; } = 27451;

    /// <summary>La prima porta di legame (una per client verso l'ospite).</summary>
    public int LinkPortFirst { get; init; } = 27460;

    /// <summary>L'ultima porta di legame, compresa.</summary>
    public int LinkPortLast { get; init; } = 27475;

    /// <summary>Il file con la chiave del gruppo: 32 cifre esadecimali (128 bit), leggibile solo dal relay.</summary>
    public string GroupKeyFile { get; init; } = string.Empty;

    public RelayLimits Limits { get; init; } = new();

    /// <summary>
    /// Le partite fisse del server dedicato (SNZ-295, docs/proposte/SERVER_DEDICATO.md §6.4): al più una nella Versione 1. Numero,
    /// segreto e chiave del server vengono dalla configurazione, quindi il codice d'invito del server non cambia; segreto e chiave
    /// stanno in due file a parte, come la chiave del gruppo.
    /// </summary>
    public IReadOnlyList<FixedMatchOptions> FixedMatches { get; init; } = [];

    public IEnumerable<int> LinkPorts => Enumerable.Range(LinkPortFirst, Math.Max(0, LinkPortLast - LinkPortFirst + 1));
}
