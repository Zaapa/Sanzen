namespace Sanzen.Relay;

/// <summary>Perché una partita si chiude (riga di chiusura del log, RELAY.md §5.3).</summary>
public enum CloseReason
{
    Idle,
    MaxDuration,
    HostLeft,
    Reopened,
    Shutdown,
}
