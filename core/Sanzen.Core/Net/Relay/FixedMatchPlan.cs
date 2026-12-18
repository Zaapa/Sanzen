namespace Sanzen.Core.Net.Relay;

/// <summary>
/// I tempi del server dedicato verso la partita fissa del relay (docs/proposte/SERVER_DEDICATO.md §6.4 punto 7; R-2 e R-3 del parere
/// di sicurezza), senza socket: chi la usa (il canale di controllo del gioco) chiede <see cref="Next"/> a ogni passo, manda ciò che
/// dice e le racconta le risposte.
/// <list type="bullet">
/// <item>Il primo <c>CLAIM</c> parte subito; se non ha risposta o è rifiutato, il seguente dopo 5 s e poi raddoppiando fino a 60 s,
/// senza smettere. Non più di una richiesta di tentativo ogni <see cref="FirstRetrySeconds"/>: il relay blocca un indirizzo dopo 5
/// credenziali sbagliate in un minuto, e un <c>CLAIM</c> sbagliato è una di quelle.</item>
/// <item>A partita aperta: <c>RENEW</c> ogni <see cref="RenewEverySeconds"/>; un <c>RENEW</c> senza risposta si ripete con gli
/// stessi tempi del <c>CLAIM</c>, finché l'affitto (12 ore) dà tempo.</item>
/// <item>Se per <see cref="LostAfterSeconds"/> il relay non risponde a nulla, o dice che la partita non c'è, si torna al
/// <c>CLAIM</c> subito; se dice che l'ha ripresa un altro, dopo 5 s. Dopo due <c>CLAIM</c> di fila, una ripresa entro 30 s dall'apertura
/// è del <c>CLAIM</c> di questo server arrivato in ritardo (<see cref="FixedMatchStatus.LateOwnClaim"/>), non di un altro.</item>
/// </list>
/// Lo stato per il registro (<see cref="FixedMatchStatus"/>) cambia una volta per evento, e <see cref="TakeChange"/> lo dà una
/// volta sola.
/// </summary>
public sealed class FixedMatchPlan
{
    public const double FirstRetrySeconds = 5;
    public const double MaxRetrySeconds = 60;
    public const double RenewEverySeconds = 3600;
    public const double LostAfterSeconds = 30;

    private double _nextClaim;
    private double _claimRetry = FirstRetrySeconds;
    private bool _claimPending;
    private bool _relayAnswered;
    private double _lastReply;
    private double _nextRenew;
    private double _renewRetry = FirstRetrySeconds;
    private int _claimsInRound;

    // Fin quando una ripresa può essere di un CLAIM di questo server arrivato in ritardo (dopo due CLAIM di fila).
    private double _ownLateClaimUntil = double.NegativeInfinity;
    private FixedMatchStatus? _reported;
    private FixedMatchStatus? _change;

    public FixedMatchPlan(double now)
    {
        _nextClaim = now;
    }

    /// <summary>Se la partita fissa è del server (dall'ultimo <see cref="Claimed"/>).</summary>
    public bool IsOpen { get; private set; }

    /// <summary>L'ultimo stato scritto nel registro, o <c>null</c> prima del primo.</summary>
    public FixedMatchStatus? Status => _reported;

    /// <summary>Che cosa mandare ora: niente, <c>CLAIM</c> (con la domanda della versione) o <c>RENEW</c>.</summary>
    public FixedMatchAction Next(double now)
    {
        if (IsOpen && now - _lastReply >= LostAfterSeconds)
        {
            Lose(FixedMatchStatus.Unreachable, now, now);
        }

        if (!IsOpen)
        {
            if (now < _nextClaim)
            {
                return FixedMatchAction.None;
            }

            if (_claimPending)
            {
                // Il CLAIM di prima non ha avuto risposta: se il relay ha risposto alla domanda della versione c'è, e tace al CLAIM
                // perché la chiave o il numero non sono i suoi (a un CLAIM non valido il relay non risponde, SV-6).
                Report(_relayAnswered ? FixedMatchStatus.RefusedKey : FixedMatchStatus.Unreachable);
            }

            _claimPending = true;
            _relayAnswered = false;
            _claimsInRound++;
            _nextClaim = now + _claimRetry;
            _claimRetry = Math.Min(_claimRetry * 2, MaxRetrySeconds);
            return FixedMatchAction.Claim;
        }

        if (now < _nextRenew)
        {
            return FixedMatchAction.None;
        }

        _nextRenew = now + _renewRetry;
        _renewRetry = Math.Min(_renewRetry * 2, MaxRetrySeconds);
        return FixedMatchAction.Renew;
    }

    /// <summary>Il relay ha risposto al <c>CLAIM</c>: la partita è aperta, il prossimo <c>RENEW</c> fra un'ora.</summary>
    public void Claimed(double now)
    {
        IsOpen = true;
        _claimPending = false;

        // Con più di un CLAIM in questo giro, il relay può aver dato la partita al primo e poi al secondo, e le risposte arrivare
        // invertite: il gettone tenuto è superato, e il POLL riceve TakenOver. Una ripresa entro 30 s non è allora di un altro.
        if (_claimsInRound > 1)
        {
            _ownLateClaimUntil = Math.Max(_ownLateClaimUntil, now + LostAfterSeconds);
        }

        _claimsInRound = 0;
        _claimRetry = FirstRetrySeconds;
        _lastReply = now;
        _nextRenew = now + RenewEverySeconds;
        _renewRetry = FirstRetrySeconds;
        Report(FixedMatchStatus.Open);
    }

    /// <summary>Il relay ha risposto al <c>RENEW</c>: il prossimo fra un'ora.</summary>
    public void Renewed(double now)
    {
        if (!IsOpen)
        {
            return;
        }

        _lastReply = now;
        _nextRenew = now + RenewEverySeconds;
        _renewRetry = FirstRetrySeconds;
        Report(FixedMatchStatus.Open);
    }

    /// <summary>Una risposta del relay alla partita aperta (<c>POLL</c>, <c>RELEASE</c>): il relay c'è.</summary>
    public void Answered(double now)
    {
        _relayAnswered = true;
        if (IsOpen)
        {
            _lastReply = now;
        }
    }

    /// <summary>Il relay ha risposto alla domanda della versione con la sua, uguale: c'è, anche se tace al <c>CLAIM</c>.</summary>
    public void RelayAnswered() => _relayAnswered = true;

    /// <summary>Un rifiuto del relay, a partita aperta o no.</summary>
    public void Refused(RelayRefusalCode code, double now)
    {
        _relayAnswered = true;
        switch (code)
        {
            case RelayRefusalCode.ClockSkew:
                _claimPending = false;
                Report(FixedMatchStatus.RefusedClock);
                break;
            case RelayRefusalCode.VersionMismatch:
                _claimPending = false;
                Report(FixedMatchStatus.RefusedVersion);
                break;
            case RelayRefusalCode.UnknownMatch when IsOpen:
                Lose(FixedMatchStatus.Gone, now, now);
                break;
            case RelayRefusalCode.TakenOver when IsOpen && now < _ownLateClaimUntil:
                _ownLateClaimUntil = double.NegativeInfinity;
                Lose(FixedMatchStatus.LateOwnClaim, now, now);
                break;
            case RelayRefusalCode.TakenOver when IsOpen:
                Lose(FixedMatchStatus.TakenOver, now, now + FirstRetrySeconds);
                break;
        }
    }

    /// <summary>Lo stato nuovo da scrivere nel registro, una volta sola; <c>null</c> se non è cambiato.</summary>
    public FixedMatchStatus? TakeChange()
    {
        var change = _change;
        _change = null;
        return change;
    }

    /// <summary>La riga del registro per uno stato: mai la chiave, il segreto, il gettone né il codice d'invito.</summary>
    public static string Describe(FixedMatchStatus status) => status switch
    {
        FixedMatchStatus.Open => "partita fissa aperta sul relay",
        FixedMatchStatus.Unreachable => "partita fissa persa: il relay non risponde; nuovo tentativo fra 5 s, poi raddoppiando fino a ogni 60 s",
        FixedMatchStatus.Gone => "partita fissa persa: il relay non la ha più (riavviato, inattività o affitto scaduto); la si riprende",
        FixedMatchStatus.RefusedKey => "partita fissa rifiutata: il relay risponde ma tace al CLAIM (la chiave del server o relayMatch non sono quelli del relay)",
        FixedMatchStatus.RefusedClock => "partita fissa rifiutata: l'orologio di questa macchina e quello del relay sono lontani più dello scarto ammesso (timedatectl)",
        FixedMatchStatus.RefusedVersion => "partita fissa rifiutata: il relay parla un'altra versione del protocollo (relay da aggiornare)",
        FixedMatchStatus.TakenOver => "partita fissa ripresa da un altro: la chiave del server potrebbe essere uscita (cambiala: relay/README.md)",
        FixedMatchStatus.LateOwnClaim => "partita fissa persa: un CLAIM di questo server arrivato in ritardo l'ha ripresa (relay lento); la si riprende",
        _ => status.ToString(),
    };

    private void Lose(FixedMatchStatus status, double now, double nextClaim)
    {
        IsOpen = false;
        _claimPending = false;
        _relayAnswered = false;
        _claimRetry = FirstRetrySeconds;
        _nextClaim = Math.Max(nextClaim, now);
        Report(status);
    }

    private void Report(FixedMatchStatus status)
    {
        if (_reported == status)
        {
            return;
        }

        _reported = status;
        _change = status;
    }
}
