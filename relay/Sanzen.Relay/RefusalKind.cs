namespace Sanzen.Relay;

/// <summary>I rifiuti che il log conta e riassume una volta al minuto (RELAY.md §5.3), mai uno per riga.</summary>
public enum RefusalKind
{
    JoinBadSecret,
    OpenBadKey,
    OpenClockSkew,
    BadHostToken,
    InvalidRequest,
    RateLimited,
    BlockedAddress,
    MatchesFull,
    LinksFull,
    BandwidthDropped,
    UnknownSender,
    AskBadSecret,
    ClaimBadKey,
    RenewBadKey,
    ClaimClockSkew,
    ClaimReplayed,
}
