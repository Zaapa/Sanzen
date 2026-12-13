using Sanzen.Core.Common;

namespace Sanzen.Core.Net.Protocol;

/// <summary>
/// Il controllo dell'ospite sul movimento di un client (T-010, ARCHITETTURA §6.1, A-04). Il client muove
/// il proprio personaggio e manda posizione e direzione con l'istante del suo orologio; l'ospite tiene
/// l'ultima posizione buona e accetta uno stato nuovo se la distanza è plausibile per la velocità massima
/// (quella della corsa, <c>player.runSpeed</c>; qui sotto quando vale <c>player.moveSpeed</c>) nel tempo passato, più un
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
/// quelli vecchi o fuori ordine. Il primo stato di un'epoca diventa l'àncora: un rifiuto non
/// dà credito e non toglie quello che c'era, e il tempo di quel primo stato è quello misurato dall'ospite dal rifiuto, così
/// alternare stati assurdi e passi brevi non compra distanza, e un errore breve non diventa una raffica di rifiuti; il
/// primo stato della partita ha il credito pieno.</para>
/// <para><b>In verticale</b> (SNZ-110). Si sale solo camminando: al più la pendenza massima per i metri fatti in
/// orizzontale. Si scende al più alla velocità di chi cade. Se l'ospite sa che cosa c'è attorno (<see cref="Footing"/>),
/// non si attraversa un solaio, e chi non ha un pavimento sotto i piedi deve cadere: non sale, e dopo un attimo ha perso
/// almeno la quota che perderebbe con metà della gravità. Chi sbaglia per aria torna all'ultimo punto a terra, non a
/// mezz'aria. Il tempo di una caduta lo dice il client, ma un orologio lento non la rallenta: il ritardo che prende
/// sull'ospite oltre <see cref="ClockMarginMsec"/> conta come tempo per aria, se non lo recupera subito. Un buco di rete lo
/// recupera, perché dopo i messaggi arrivano a raffica.</para>
/// <para><b>Di corsa</b> (SNZ-111). Il client non dice se corre: la velocità massima è quella della corsa, ma all'indietro e
/// durante un colpo (<see cref="Strike"/>) è quella di chi cammina. All'indietro vuol dire rispetto a dove il corpo guardava
/// prima e a dove guarda adesso, tutti e due: il corpo segue lo sguardo con un attimo di ritardo. Chi rallenta per
/// rientrare nella regola lo paga col credito. Nessuna di queste regole dipende dalla velocità del personaggio né da quanto è alto.</para>
/// <para><b>Da accovacciati</b> (SNZ-112). Questo il client lo dice. Fra due stati bassi la velocità massima è
/// <see cref="MoveLimits.CrouchSpeed"/>, più ciò che resta della corsa di chi si è appena abbassato, che cala a
/// <see cref="MoveLimits.GaitAcceleration"/> come sul client. Quando ci si abbassa e quando ci si rialza, fra due stati, non si sa:
/// lì vale la regola di chi è in piedi. Chi dice di stare in piedi dove in piedi non ci si sta
/// (<see cref="Footing.FitsStanding"/>) torna indietro, com'era.</para>
/// <para><b>In uno slancio</b> (SNZ-119), che il client dice (<see cref="BodyState.Impulse"/>). Fra due stati dello stesso la strada è al più
/// quella della sua <see cref="ImpulseShape"/>, contata dal primo stato che lo dice: chi l'ha cominciato prima è già più lento. Dove
/// comincia e dove finisce non si sa, e lì vale la più lunga fra la regola di chi corre e la forma. Non dura di più, e non ne comincia un altro
/// prima dell'attesa dall'ultimo stato in cui si vedeva. La direzione la sceglie chi parte, e lo sguardo può girarsi: all'indietro
/// non conta. Durante un colpo invece sì.</para>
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

    // Quanto oltre il limite della corsa, in gradi, si è di sicuro all'indietro: fra due messaggi lo sguardo può girare.
    private const float BackwardMargin = 20f;

    // Gli istanti sono millisecondi interi, e uno slancio un numero intero di passi.
    private const long StampRounding = 2;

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

    // Fin quando dura l'ultimo colpo, nel tempo del client.
    private long _strikeEnd;

    // Quanta velocità può restare, oltre quella di chi è accovacciato, a chi si è appena abbassato.
    private float _slowing;

    // Da quando si vede l'ultimo slancio, e prima di quando non ne può cominciare un altro, nel tempo del client.
    private long _impulseStart;
    private long _restUntil = long.MinValue;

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
        var walkingSec = WalkingSeconds(state, elapsedSec);
        var reach = (limits.MaxSpeed * (elapsedSec - walkingSec)) + (limits.WalkSpeed * walkingSec);
        var slowing = limits.MaxSpeed - limits.CrouchSpeed;
        var shape = limits.ShapeOf(state.Impulse);
        var isNewImpulse = shape is { } now && (state.Impulse != LastGood.Impulse || state.Stamp - _impulseStart > (long)(now.Seconds * 1000f));
        var breaksImpulse = state.Impulse != ImpulseKind.None
            && (shape is null || (isNewImpulse && state.Stamp < _restUntil) || (state.Impulse == ImpulseKind.Slide && !state.IsLow));
        var sinceSec = (LastGood.Stamp - _impulseStart) / 1000f;
        if (isNewImpulse)
        {
            reach = MathF.Max(reach, ReachOf(shape, 0f, elapsedSec, limits.MaxSpeed));
        }
        else if (shape is not null)
        {
            var most = ReachOf(shape, sinceSec, elapsedSec, limits.MaxSpeed);
            reach = walkingSec > 0f ? MathF.Min(reach, most) : most;
        }
        else if (limits.ShapeOf(LastGood.Impulse) is { } ended)
        {
            // Finito lì in mezzo: chi resta basso frena da dove lo slancio l'ha lasciato, chi si rialza può già correre.
            reach = state.IsLow ? ReachOf(ended, sinceSec, elapsedSec, limits.CrouchSpeed) : MathF.Max(reach, ReachOf(ended, sinceSec, elapsedSec, limits.MaxSpeed));
            slowing = MathF.Max(0f, (ended.SpeedAt(sinceSec + elapsedSec) * limits.MaxSpeed) - limits.CrouchSpeed);
        }
        else if (state.IsLow && LastGood.IsLow)
        {
            slowing = MathF.Max(0f, _slowing - (limits.GaitAcceleration * elapsedSec));
            var slowingSec = slowing > 0f ? elapsedSec : _slowing / limits.GaitAcceleration;
            reach = MathF.Min(reach, (limits.CrouchSpeed * elapsedSec) + ((_slowing + slowing) / 2f * slowingSec));
        }

        var allowed = (reach * (1f + SpeedTolerance)) + _credit;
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
            || breaksImpulse
            || footing is { CrossesFloor: true }
            || (canMove && !state.IsLow && footing is { FitsStanding: false })
            || (isUp && _airborne && _airY - state.Y < LeastFall(airSec + Lateness(airSec, hostNow)))
            || (_hasClientStamp && RunsAhead(state.Stamp, hostNow)))
        {
            Epoch++;
            _hasClientStamp = false;
            _climbCredit = 0f;
            _fallCredit = 0f;
            _rejectedAtHost = hostNow;
            LastGood = (_airborne ? _grounded : LastGood) with { Impulse = ImpulseKind.None };
            _airborne = false;
            return MoveVerdict.Rejected;
        }

        _credit = MathF.Min(DistanceSlack, allowed - distance);
        _slowing = slowing;
        if (shape is { } seen)
        {
            _impulseStart = isNewImpulse ? state.Stamp : _impulseStart;
            _restUntil = state.Stamp + (long)(seen.RestSeconds * 1000f) - StampRounding;
        }

        _climbCredit = MathF.Min(ClimbSlack, climb - rise);
        _fallCredit = MathF.Min(DistanceSlack, fall + rise);

        if (!_hasClientStamp)
        {
            _anchorStamp = state.Stamp;
            _anchorHost = hostNow;
        }

        LastGood = canMove ? state : LastGood with { Stamp = state.Stamp, Y = state.Y, IsLow = state.IsLow, Impulse = ImpulseKind.None };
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

    /// <summary>
    /// Il client ha viaggiato (SNZ-24), e l'ospite ha già controllato che il viaggio sia vero: <paramref name="state"/> è l'ultima
    /// posizione buona, come all'ingresso ma senza nessun credito. L'epoca resta, perché nessuno è stato corretto.
    /// </summary>
    public void Arrive(BodyState state, long hostNow)
    {
        LastGood = _grounded = state with { Impulse = ImpulseKind.None };
        (_credit, _climbCredit, _fallCredit, _slowing) = (0f, 0f, 0f, 0f);
        (_anchorStamp, _anchorHost, _hasClientStamp, _airborne) = (state.Stamp, hostNow, true, false);
    }

    /// <summary>
    /// Un colpo del client, accettato dall'ospite (SNZ-111): finché dura non si corre. Comincia dall'ultimo stato arrivato,
    /// che il client manda insieme alla richiesta.
    /// </summary>
    public void Strike() => _strikeEnd = LastGood.Stamp + (long)(limits.StrikeSeconds * 1000f);

    // I metri di uno slancio per elapsed secondi da quando dura da since, e se intanto finisce i restanti a after.
    private float ReachOf(ImpulseShape? shape, float since, float elapsed, float after) => shape is { } form
        ? (form.Distance(since, since + elapsed) * limits.MaxSpeed) + (MathF.Max(0f, since + elapsed - MathF.Max(since, form.Seconds)) * after)
        : 0f;

    // Per quanto di questo tempo non si poteva correre: tutto andando all'indietro, se no ciò che cade dentro il colpo.
    private float WalkingSeconds(BodyState state, float elapsedSec) =>
        state.Impulse == ImpulseKind.None && LastGood.Impulse == ImpulseKind.None && IsBackwards(state, LastGood.Yaw) && IsBackwards(state, state.Yaw)
            ? elapsedSec
            : Math.Clamp((_strikeEnd - LastGood.Stamp) / 1000f, 0f, elapsedSec);

    // Guardando a yaw il davanti è (−sin, −cos).
    private bool IsBackwards(BodyState state, float yaw)
    {
        var (x, z) = (state.X - LastGood.X, state.Z - LastGood.Z);
        var (sin, cos) = MathF.SinCos(yaw);
        var most = MathF.Min(limits.RunMaxDegrees + BackwardMargin, 180f) * MathF.PI / 180f;
        return -((x * sin) + (z * cos)) < MathF.Cos(most) * MathF.Sqrt((x * x) + (z * z));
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
