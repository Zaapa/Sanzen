namespace Sanzen.Net;

/// <summary>I codici degli esiti della sessione che non vengono dal protocollo; la UI li traduce con <c>error.&lt;codice&gt;</c>.</summary>
public static class SessionErrors
{
    /// <summary>L'ospite non ha potuto ascoltare sulla porta (già usata da un altro programma).</summary>
    public const string ListenFailed = "host.listen_failed";

    /// <summary>Nessun indirizzo dell'ospite ha risposto.</summary>
    public const string Unreachable = "join.unreachable";

    /// <summary>Una partita in rete è già aperta su questo PC.</summary>
    public const string Busy = "session.busy";
}
