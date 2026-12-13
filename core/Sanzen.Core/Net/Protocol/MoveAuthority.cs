namespace Sanzen.Core.Net.Protocol;

/// <summary>
/// Il controllo dell'ospite sul movimento di un client (T-010, ARCHITETTURA §6.1, A-04). Il client muove
/// il proprio personaggio e manda posizione e direzione con l'istante del suo orologio; l'ospite tiene
/// l'ultima posizione buona e accetta uno stato nuovo se la distanza è plausibile per la velocità massima
/// (quella di <c>Movement.Velocity</c>, cioè il parametro <c>player.moveSpeed</c>) nel tempo passato, più un
/// <b>credito di distanza</b>: al più <see cref="DistanceSlack"/>, si consuma con lo spazio percorso oltre la
/// velocità e si ricarica a quella consentita. Il margine non cresce col numero di messaggi: mille
/// messaggi in un secondo comprano la stessa distanza di trenta.
/// <para>Il tempo passato è quello dichiarato dal client, ma non può correre più dell'orologio
/// dell'ospite: dal primo stato dell'epoca (l'ancora), il tempo del client non supera quello misurato
/// dall'ospite fra gli arrivi più <see cref="ClockMarginMsec"/> (il ritardo e il raggruppamento dei
/// pacchetti, che fanno arrivare tardi o insieme, ma mai prima) e <see cref="ClockRateTolerance"/> (la
/// deriva fra gli orologi di due PC, al più <see cref="ClockDriftCapMsec"/> in tutta l'epoca). Un istante falsificato in avanti, o un orologio che corre più
/// veloce, non compra distanza: lo stato non passa.</para>
/// <para>Uno stato non plausibile non passa: l'epoca si alza e il client torna all'ultima posizione buona;
/// gli stati dell'epoca vecchia, partiti prima che la correzione arrivasse, si scartano in silenzio, come
/// quelli vecchi o fuori ordine. Il primo stato di un'epoca diventa l'àncora: dopo un rifiuto il credito
/// riparte da zero e il tempo di quel primo stato è quello misurato dall'ospite dal rifiuto, così alternare
/// stati assurdi e passi brevi non compra distanza; il primo stato della partita ha il credito pieno.</para>
/// <para><b>In verticale</b> (SNZ-110). Si sale solo camminando: al più la pendenza massima per i metri fatti in
/// orizzontale. Si scende al più alla velocità di chi cade. Se l'ospite sa che cosa c'è attorno (<see cref="Footing"/>),
/// non si attraversa un solaio, e chi non ha un pavimento sotto i piedi deve cadere: non sale, e dopo un attimo ha perso
/// almeno la quota che perderebbe con metà della gravità. Chi sbaglia per aria torna all'ultimo punto a terra, non a
/// mezz'aria. Il tempo di una caduta lo dice il client, ma un orologio lento non la rallenta: il ritardo che prende
/// sull'ospite oltre <see cref="ClockMarginMsec"/> conta come tempo per aria, se non lo recupera subito. Un buco di rete lo
/// recupera, perché dopo i messaggi arrivano a raffica. Nessuna di queste regole dipende dalla velocità del personaggio né da quanto è alto.</para>
/// </summary>
public sealed class MoveAuthority(BodyState start, MoveLimits limits)
{
    /// <summary>Il margine sulla velocità: il ritmo d'invio e l'orologio del client non sono esatti.</summary>
    public const float SpeedTolerance = 0.25f;

    /// <summary>Il tetto del credito di distanza, in metri (è anche tutto ciò che vale il primo passo di un'epoca).</summary>
    public const float DistanceSlack = 0.5f;

    /// <summary>Quanto il tempo del client può superare quello misurato dall'ospite (ritardi variabili di rete).</summary>
    public const long ClockMarginMsec = 250;

    /// <summary>Quanto più veloce dell'ospite può andare l'orologio del client (deriva fra due PC: 1 ms ogni secondo).</summary>
    public const double ClockRateTolerance = 0.001;

    /// <summary>Il tetto della deriva ammessa in un'epoca: oltre, una correzione e un'àncora nuova.</summary>
    public const long ClockDriftCapMsec = 100;

    /// <summary>Entro quanto, in metri, chi non può muoversi è ancora fermo.</summary>
    public const float StillDistance = 0.01f;

    /// <summary>Quanto si può salire, in metri, oltre la pendenza: gli arrotondamenti di uno spigolo.</summary>
    public const float ClimbSlack = 0.15f;

    /// <summary>Per quanto, in secondi, chi è per aria può non essere ancora sceso.</summary>
    public const float FallGraceSec = 0.1f;

    /// <summary>Quanto di una caduta vera si pretende da chi è per aria.</summary>
    public const float FallShare = 0.5f;

    private float _credit = DistanceSlack;
    private float _climbCredit = ClimbSlack;
    private float _fallCredit = DistanceSlack;

    // L'ultimo punto a terra; e, per aria, da che quota si cade e da quanto.
    private BodyState _grounded = start;
    private bool _airborne;
    private float _airY;
    private float _airSec;
    private long _airHost;
    private long? _lateSince;

    private bool _hasClientStamp;
    private long _anchorStamp;
    private long _anchorHost;
    private long? _rejectedAtHost;

    /// <summary>L'ultima posizione buona: dove l'ospite e gli altri vedono il personaggio.</summary>
    public BodyState LastGood { get; private set; } = start;

    /// <summary>Il numero di correzioni mandate; il client lo rimanda con ogni stato.</summary>
    public int Epoch { get; private set; }

    /// <summary>Se uno stato è di un'epoca vecchia o fuori ordine: <see cref="Submit"/> lo scarterebbe senza guardare altro.</summary>
    public bool IsStale(int epoch, long stamp) => epoch != Epoch || (_hasClientStamp && stamp <= LastGood.Stamp);

    /// <summary>
    /// Uno stato del client dell'epoca <paramref name="epoch"/>, arrivato sull'ospite all'istante
    /// <paramref name="hostNow"/> (millisecondi dell'orologio dell'ospite). Chi è morto (<paramref name="canMove"/> falso)
    /// resta dov'è e girato com'è: uno stato da un altro punto non passa, e la direzione non conta; se è morto per aria,
    /// cade. <paramref name="footing"/> è ciò che l'ospite vede lì; <c>null</c> se quel luogo non ce l'ha.
    /// </summary>
    public MoveVerdict Submit(int epoch, BodyState state, long hostNow, bool canMove = true, Footing? footing = null)
    {
        if (IsStale(epoch, state.Stamp))
        {
            return MoveVerdict.Stale;
        }

        var elapsedSec = _hasClientStamp ? (state.Stamp - LastGood.Stamp) / 1000f
            : _rejectedAtHost is { } rejectedAt ? Math.Max(0, hostNow - rejectedAt) / 1000f : 0f;
        var allowed = (limits.MaxSpeed * elapsedSec * (1f + SpeedTolerance)) + _credit;
        var rise = state.Y - LastGood.Y;
        var across = (state with { Y = LastGood.Y }).DistanceTo(LastGood);
        var distance = rise > 0f ? LastGood.DistanceTo(state) : across; // chi cade non è chi corre
        var climb = (across * limits.MaxClimb) + _climbCredit;
        var fall = (limits.MaxFallSpeed * elapsedSec * (1f + SpeedTolerance)) + _fallCredit;
        var isUp = footing is { IsSupported: false };
        var airSec = _airborne ? _airSec + elapsedSec : 0f;
        if (!state.IsFinite
            || distance > (canMove ? allowed : StillDistance)
            || rise > climb
            || -rise > fall
            || footing is { CrossesFloor: true }
            || (isUp && _airborne && _airY - state.Y < LeastFall(airSec + Lateness(airSec, hostNow)))
            || (_hasClientStamp && RunsAhead(state.Stamp, hostNow)))
        {
            Epoch++;
            _hasClientStamp = false;
            _credit = 0f;
            _climbCredit = 0f;
            _fallCredit = 0f;
            _rejectedAtHost = hostNow;
            LastGood = _airborne ? _grounded : LastGood;
            _airborne = false;
            return MoveVerdict.Rejected;
        }

        _credit = MathF.Min(DistanceSlack, allowed - distance);
        _climbCredit = MathF.Min(ClimbSlack, climb - rise);
        _fallCredit = MathF.Min(DistanceSlack, fall + rise);

        if (!_hasClientStamp)
        {
            _anchorStamp = state.Stamp;
            _anchorHost = hostNow;
        }

        LastGood = canMove ? state : LastGood with { Stamp = state.Stamp, Y = state.Y };
        _hasClientStamp = true;
        if (!isUp)
        {
            (_airborne, _grounded) = (false, LastGood);
        }
        else
        {
            // Il primo stato per aria fa da partenza: prima, con qualche messaggio perso, poteva camminare ancora.
            if (!_airborne)
            {
                (_airY, _airHost, _lateSince, _airborne) = (state.Y, hostNow, null, true);
            }

            _airSec = airSec;
        }

        return MoveVerdict.Accepted;
    }

    // Quanto del ritardo del client, da quando è per aria, conta come tempo di caduta: ciò che passa il margine, ma solo se
    // dura. Chi esce da un buco di rete lo recupera in un momento; chi rallenta l'orologio no.
    private float Lateness(float airSec, long hostNow)
    {
        var late = hostNow - _airHost - (long)(airSec * 1000f) - ClockMarginMsec;
        if (late <= 0)
        {
            _lateSince = null;
            return 0f;
        }

        _lateSince ??= hostNow;
        return hostNow - _lateSince.Value > ClockMarginMsec ? late / 1000f : 0f;
    }

    // La quota che chi è per aria da tanto deve avere perso almeno.
    private float LeastFall(float airSec)
    {
        var seconds = MathF.Max(0f, airSec - FallGraceSec);
        return (FallShare * MathF.Min(limits.Gravity * seconds / 2f, limits.MaxFallSpeed) * seconds) - StillDistance;
    }

    // Il tempo del client dall'ancora supera quello dell'ospite oltre i margini.
    private bool RunsAhead(long stamp, long hostNow)
    {
        var clientElapsed = stamp - _anchorStamp;
        var hostElapsed = Math.Max(0, hostNow - _anchorHost);
        var drift = Math.Min((long)(hostElapsed * ClockRateTolerance), ClockDriftCapMsec);
        return clientElapsed > hostElapsed + drift + ClockMarginMsec;
    }
}
