namespace Sanzen.Relay;

/// <summary>Perché una partita si chiude (riga di chiusura del log, RELAY.md §5.3).</summary>
public enum CloseReason
{
    Idle,
    MaxDuration,
    HostLeft,
    Reopened,
    Shutdown,

    /// <summary>La partita fissa ripresa da un <c>CLAIM</c> valido (SNZ-295).</summary>
    TakenOver,

    /// <summary>La partita fissa senza un <c>RENEW</c> valido fino alla scadenza dell'affitto (SNZ-295).</summary>
    LeaseExpired,
}
