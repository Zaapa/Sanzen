namespace Sanzen.Net;

/// <summary>Lo stato della sessione di rete di questo PC.</summary>
public enum SessionState
{
    /// <summary>Nessuna partita in rete.</summary>
    Idle,

    /// <summary>Questo PC ospita una partita.</summary>
    Hosting,

    /// <summary>Questo PC sta entrando nella partita di un ospite.</summary>
    Connecting,

    /// <summary>Questo PC è dentro la partita di un ospite.</summary>
    Joined,
}
