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
/// alternare stati assurdi e passi brevi non compra distanza, e nemmeno il margine dell'orologio già usato torna; e un errore breve non diventa una raffica di rifiuti; il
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
/// (<see cref="Footing.FitsStanding"/>) torna indietro, com'era. Chi lo dice, e il suo corpo è dentro un muro, un'anta o una lastra, torna indietro
/// in ogni posa (<see cref="Footing.FitsBody"/>, SNZ-127): anche accovacciato, in scivolata, in salto o in dash, in cui lo spazio sopra la testa non si guarda.</para>
/// <para><b>In uno slancio</b> (SNZ-119), che il client dice (<see cref="BodyState.Impulse"/>). Fra due stati dello stesso la strada è al più
/// quella della sua <see cref="ImpulseShape"/>, contata dal primo stato che lo dice: chi l'ha cominciato prima è già più lento. Dove
/// comincia e dove finisce non si sa, e lì vale la più lunga fra la regola di chi corre e la forma. Non dura di più, e non ne comincia un altro
/// prima dell'attesa dall'ultimo stato in cui si vedeva. La direzione la sceglie chi parte, e lo sguardo può girarsi: all'indietro
/// non conta. Durante un colpo invece sì.</para>
/// <para><b>In un dash</b> (SNZ-113), che è uno slancio più veloce della corsa. Passa avanti agli altri (<see cref="ImpulseShape.Outranks"/>):
/// può interrompere una scivolata, non aspetta la sua attesa, e si fa anche durante un colpo. Il margine sulla
/// velocità resta quello di chi corre, così un dash non si può allungare di un quarto. Quando ne comincia uno lo dice <see cref="Started"/>.</para>
/// <para><b>Un dash in volo</b> tiene la quota finché dura, e non la guadagna; poi si cade da lì. Ce n'è uno per volo, anche se è cominciato a
/// terra e ha passato il bordo: un altro, o un salto, solo dopo aver toccato terra. Non si va al passo in volo, ma da quando si atterra.</para>
/// <para><b>L'attesa e il passo dopo un dash</b> li conta anche l'orologio dell'ospite, che un rifiuto non azzera: il tempo del client, dopo un
/// rifiuto, riparte da dove dice lui. Ha <see cref="ClockMarginMsec"/> di tolleranza in tutto, perché anche il ritardo cambia, e chi la usa non la
/// riprende: lo slancio dopo aspetta da quando questo sarebbe dovuto cominciare.</para>
/// <para><b>Saltando</b> (SNZ-118). Quanti salti ha fatto lo dice il client (<see cref="BodyState.Jumps"/>), e quando il numero cambia ne è
/// cominciato uno. Ci si stacca da dove c'è un pavimento, o un attimo dopo il bordo; se l'atterraggio di prima si è perso per strada, dopo il
/// tempo che ci voleva per toccare terra e risalire. Da lì si sale per il tempo e fino all'altezza della <see cref="JumpShape"/>, e
/// passata la cima vale la regola di chi cade. In aria si tiene la velocità che si aveva: lo sguardo e un colpo non contano.</para>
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

    /// <summary>Entro quanto, in metri, dal pavimento si è ancora a terra per chi guarda (la misura di <see cref="Footing.IsSupported"/>).</summary>
    public const float FloorSlack = 0.2f;

    // Quanto, in secondi, il tempo di un salto può non tornare: gli istanti li dà il fotogramma, non il passo della fisica.
    private const float JumpMarginSec = 0.1f;

    private const long LandingMsec = 200;

    // Quanto si può essere saliti camminando, al più, senza che un messaggio lo dica.
    private const float UnseenClimb = 0.5f;

    // Quanto oltre il limite della corsa, in gradi, si è di sicuro all'indietro: fra due messaggi lo sguardo può girare.
    private const float BackwardMargin = 20f;

    // Gli istanti sono millisecondi interi, e uno slancio un numero intero di passi.
    private const long StampRounding = 2;

    private const long LongAgo = long.MinValue / 4;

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

    // L'ultimo salto, finché non si è toccato terra: da quando si vede, e fin dove può arrivare.
    private bool _jumping;
    private long _jumpStart;
    private float _jumpTop;

    // Un dash in questo volo, se quando si atterra si dovrà andare al passo, a che quota si è cominciato, e quando era ancora in alto.
    private bool _airDashed;
    private bool _tiresLanding;
    private float _dashY;
    private long _upStamp;

    // Fin quando, nel tempo del client, si va ancora con la velocità che si aveva in aria: gli ultimi centimetri sembrano già a terra.
    // A chi dice di esserci ancora si crede per LandingMsec in più: qualche messaggio può essersi perso.
    private long _flightEnd = long.MinValue;

    // Fin quando non si corre, nel tempo del client: l'ultimo colpo, o il fiato dopo un dash.
    private long _strikeEnd;

    // Quanta velocità può restare, oltre quella di chi è accovacciato, a chi si è appena abbassato.
    private float _slowing;

    // Da quando si vede l'ultimo slancio, e prima di quando non ne può cominciare un altro, nel tempo del client.
    private long _impulseStart;
    private long _restUntil = long.MinValue;
    private ImpulseShape _lastShape;

    // Le stesse cose sull'orologio dell'ospite, per chi si fa respingere apposta: da quando si conta l'ultimo slancio, la sua attesa, e fin
    // quando non si corre. E quando è successo, per l'ospite, l'ultimo stato accettato.
    private long _impulseHost;
    private long _restHost = LongAgo;
    private long _walkHost = LongAgo;
    private long _lastHost = LongAgo;

    // Il conto di tutto il dash (SNZ-113): da quando può essere cominciato, quanto prima di vederlo, e quanta strada si è già fatta.
    private long _impulseFrom;
    private float _unseenSec;
    private float _impulseDone;

    private bool _hasClientStamp;
    private long _anchorStamp;
    private long _anchorHost;
    private long? _rejectedAtHost;

    // Di quanto il client, al rifiuto, aveva già passato il tempo dell'ospite: è margine usato, e l'àncora nuova non lo ridà (SNZ-123).
    private long _ahead;

    /// <summary>L'ultima posizione buona: dove l'ospite e gli altri vedono il personaggio.</summary>
    public BodyState LastGood { get; private set; } = start;

    /// <summary>Lo slancio che si è visto cominciare con l'ultimo stato accettato, o <c>null</c>: da qui si conta la schivata (SNZ-113), una volta per slancio.</summary>
    public ImpulseShape? Started { get; private set; }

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
        Started = null;
        if (IsStale(epoch, state.Stamp))
        {
            return MoveVerdict.Stale;
        }

        var elapsedSec = _hasClientStamp ? (state.Stamp - LastGood.Stamp) / 1000f
            : Math.Max(0, SinceRejection(hostNow) - _ahead) / 1000f;
        var isNewJump = canMove && state.Jumps != LastGood.Jumps;
        var leavesFrom = isNewJump ? TakeOff(state, elapsedSec, footing) : null;
        var isLeaping = _jumping || isNewJump;
        var at = HostTime(state.Stamp, hostNow);
        var walkingSec = isLeaping || _airDashed || LastGood.Stamp < _flightEnd + (LastGood.IsAirborne ? LandingMsec : 0) ? 0f : WalkingSeconds(state, elapsedSec, at);
        var reach = (limits.MaxSpeed * (elapsedSec - walkingSec)) + (limits.WalkSpeed * walkingSec);
        var slowing = limits.MaxSpeed - limits.CrouchSpeed;
        var shape = limits.ShapeOf(state.Impulse);
        var isNewImpulse = shape is { } now && (state.Impulse != LastGood.Impulse || state.Stamp - _impulseStart > (long)(now.Seconds * 1000f));
        var breaksImpulse = state.Impulse != ImpulseKind.None
            && (shape is null || (isNewImpulse && (state.Stamp < _restUntil || at < _restHost - ClockMarginMsec) && !shape.Value.Outranks(_lastShape)) || (state.Impulse == ImpulseKind.Slide && !state.IsLow));
        var sinceSec = (LastGood.Stamp - _impulseStart) / 1000f;
        if (isNewImpulse)
        {
            reach = MathF.Max(reach, ReachOf(shape, 0f, elapsedSec, limits.MaxSpeed));
        }
        else if (shape is not null)
        {
            var most = ReachOf(shape, sinceSec, elapsedSec, limits.MaxSpeed);
            most = MathF.Min(most, LeftOf(shape.Value, state.Stamp, limits.MaxSpeed));
            reach = walkingSec > 0f && !shape.Value.Interrupts ? MathF.Min(reach, most) : most;
        }
        else if (limits.ShapeOf(LastGood.Impulse) is { } ended)
        {
            // Finito lì in mezzo: chi resta basso frena da dove lo slancio l'ha lasciato, chi si rialza può già correre.
            reach = state.IsLow && LastGood.IsLow ? ReachOf(ended, sinceSec, elapsedSec, limits.CrouchSpeed)
                : MathF.Max(reach, MathF.Min(ReachOf(ended, sinceSec, elapsedSec, limits.MaxSpeed), LeftOf(ended, state.Stamp, limits.MaxSpeed)));
            slowing = MathF.Max(0f, (ended.SpeedAt(sinceSec + elapsedSec) * limits.MaxSpeed) - limits.CrouchSpeed);
        }
        else if (state.IsLow && LastGood.IsLow)
        {
            slowing = MathF.Max(0f, _slowing - (limits.GaitAcceleration * elapsedSec));
            var slowingSec = slowing > 0f ? elapsedSec : _slowing / limits.GaitAcceleration;
            reach = MathF.Min(reach, (limits.CrouchSpeed * elapsedSec) + ((_slowing + slowing) / 2f * slowingSec));
        }

        var allowed = reach + (SpeedTolerance * MathF.Min(reach, limits.MaxSpeed * elapsedSec)) + _credit;
        var rise = state.Y - LastGood.Y;
        var across = (state with { Y = LastGood.Y }).DistanceTo(LastGood);
        var distance = rise > 0f && !isLeaping ? LastGood.DistanceTo(state) : across; // chi cade o salta non è chi corre
        var top = isNewJump ? (leavesFrom ?? LastGood.Y) + limits.Jump.Height + ClimbSlack : _jumpTop;
        var sinceJumpSec = isNewJump ? 0f : (LastGood.Stamp - _jumpStart) / 1000f;
        var isRising = isLeaping && sinceJumpSec <= limits.Jump.SecondsUp(limits.Gravity) + JumpMarginSec;
        var climb = (across * limits.MaxClimb) + _climbCredit + (isRising ? limits.Jump.SpeedUnder(limits.Gravity) * elapsedSec * (1f + SpeedTolerance) : 0f);
        var fall = (limits.MaxFallSpeed * (_hasClientStamp ? elapsedSec : SinceRejection(hostNow) / 1000f) * (1f + SpeedTolerance)) + _fallCredit;
        var isUp = footing is { IsSupported: false };
        var airSec = _airborne ? _airSec + elapsedSec : 0f;
        var isAirDash = isUp && shape is { Interrupts: true };
        var heldSec = isAirDash && isNewImpulse ? MathF.Min(elapsedSec, limits.Dash.Seconds) : 0f; // per tanto può già tenere la quota

        // Toccato terra e ripartito giù da un bordo fra due messaggi: è una caduta nuova.
        var isPastTheTop = !_jumping || (state.Stamp - _jumpStart) / 1000f > limits.Jump.SecondsUp(limits.Gravity);
        var hasLanded = isUp && !isNewJump && isPastTheTop && footing is { } ground && state.Y <= (ground.FloorBefore ?? float.NegativeInfinity) + FloorSlack && HasTimeToLand(ground, state.Y, elapsedSec);
        if (!state.IsFinite
            || distance > (canMove ? allowed : StillDistance)
            || rise > climb
            || -rise > fall
            || breaksImpulse
            || (isAirDash && !hasLanded && (isNewJump ? !isNewImpulse : isNewImpulse && _airDashed))
            || (isNewJump && leavesFrom is null)
            || (isUp && isLeaping && state.Y > MathF.Max(top, _grounded.Y + ClimbSlack))
            || footing is { CrossesFloor: true }
            || (canMove && !state.IsLow && footing is { FitsStanding: false })
            || (canMove && footing is { FitsBody: false })
            || (isAirDash && !isNewImpulse && _airDashed ? state.Y > MathF.Max(_dashY + ClimbSlack, (footing?.Floor ?? float.NegativeInfinity) + FloorSlack) : isUp && !isNewJump && HangsInTheAir(state, airSec, heldSec, hostNow) && !hasLanded)
            || (_hasClientStamp && RunsAhead(state.Stamp, hostNow)))
        {
            Epoch++;
            _ahead = Math.Max(0, _hasClientStamp ? LastGood.Stamp - _anchorStamp - hostNow + _anchorHost : _ahead - SinceRejection(hostNow));
            _hasClientStamp = false;
            _climbCredit = 0f;
            _fallCredit = 0f;
            _rejectedAtHost = hostNow;
            LastGood = (_airborne ? _grounded : LastGood) with { Impulse = ImpulseKind.None, IsAirborne = false };
            (_airborne, _jumping, _airDashed) = (false, false, false);
            return MoveVerdict.Rejected;
        }

        _credit = MathF.Min(DistanceSlack, allowed - distance);
        _slowing = slowing;
        _impulseDone = isNewImpulse ? distance : _impulseDone + distance;
        if (shape is { } seen)
        {
            (_impulseFrom, _unseenSec) = isNewImpulse ? (LastGood.Stamp, elapsedSec) : (_impulseFrom, _unseenSec);
            _impulseHost = !isNewImpulse ? _impulseHost : seen.Outranks(_lastShape) ? at : Math.Max(at, _restHost);
            // Cominciato al più presto subito dopo l'ultimo stato: da lì, e non da quando si vede, finito il dash si va al passo.
            var tires = isNewImpulse && seen.WalkSeconds > 0f;
            _tiresLanding |= tires && (isUp || state.IsAirborne);
            tires &= !_tiresLanding;
            _strikeEnd = tires ? Math.Max(_strikeEnd, LastGood.Stamp + (long)((seen.Seconds + seen.WalkSeconds) * 1000f)) : _strikeEnd;
            _walkHost = tires ? Math.Max(_walkHost, _impulseHost + (long)((seen.Seconds + seen.WalkSeconds - elapsedSec) * 1000f)) : _walkHost;
            (_impulseStart, Started) = isNewImpulse ? (state.Stamp, (ImpulseShape?)seen) : (_impulseStart, null);
            _lastShape = seen;
            _restUntil = state.Stamp + (long)(seen.RestSeconds * 1000f) - StampRounding;
            _restHost = _impulseHost + _restUntil - _impulseStart;
        }

        _upStamp = isUp || (shape is not null && state.IsAirborne) ? state.Stamp : _upStamp;
        if (_tiresLanding && ((isNewJump && !isNewImpulse) || (!isUp && (!state.IsAirborne || state.Stamp - _upStamp > LandingMsec))))
        {
            var walks = (long)(limits.Dash.WalkSeconds * 1000f);
            (_tiresLanding, _strikeEnd, _walkHost) = (false, Math.Max(_strikeEnd, LastGood.Stamp + walks), Math.Max(_walkHost, _lastHost + walks));
        }

        _climbCredit = MathF.Min(ClimbSlack, climb - rise);
        _fallCredit = MathF.Min(DistanceSlack, fall + rise);

        if (!_hasClientStamp)
        {
            _anchorStamp = state.Stamp;
            _anchorHost = hostNow + Math.Max(0, _ahead - SinceRejection(hostNow));
        }

        if (isNewJump)
        {
            (_jumping, _jumpStart, _jumpTop) = (true, state.Stamp, top);
        }
        else if (hasLanded || (!isUp && (!isRising || !state.IsAirborne)))
        {
            // Chi si posa su una cassa mentre ancora saliva lo dice lui; chi si è appena staccato è vicino a terra, ma dice di essere in aria.
            _jumping = false;
        }

        _jumping &= shape is not { Interrupts: true }; // da qui si cade, dalla quota del dash
        _dashY = isAirDash && _airDashed && !isNewImpulse ? _dashY : state.Y; // di striscio su uno spigolo si sale di qualche centimetro
        _airDashed = isAirDash || (_airDashed && isUp && !isNewJump && !hasLanded);
        _flightEnd = (_jumping || _airDashed) && isUp ? state.Stamp + (long)(JumpMarginSec * 1000f) : _flightEnd;
        _airborne &= !hasLanded;

        // Da lì, e non dall'ultimo punto visto a terra, si può saltare: il pavimento su cui si è posato senza dirlo (SNZ-118). Da un bordo
        // già lasciato non si scende: la quota sotto i piedi cala a ogni stato, quella da cui si salta no.
        _grounded = hasLanded && footing?.FloorBefore is { } under ? LastGood with { Y = MathF.Max(under, MathF.Min(_grounded.Y, LastGood.Y)) } : _grounded;
        LastGood = canMove ? state : LastGood with { Stamp = state.Stamp, Y = state.Y, IsLow = state.IsLow, Impulse = ImpulseKind.None, IsAirborne = state.IsAirborne, Jumps = state.Jumps, IsDrawn = state.IsDrawn, IsGuarding = state.IsGuarding, IsReadingMap = state.IsReadingMap };
        (_hasClientStamp, _lastHost) = (true, at);
        if (!isUp)
        {
            (_airborne, _grounded) = (false, LastGood);
        }
        else
        {
            // Il primo stato per aria fa da partenza: prima, con qualche messaggio perso, poteva camminare ancora.
            if (!_airborne || isAirDash)
            {
                (_airY, _airHost, _lateSince, _airborne) = (state.Y, hostNow, null, true);
            }

            // La caduta comincia quando il dash finisce.
            var leftSec = isAirDash ? MathF.Max(0f, limits.Dash.Seconds - ((state.Stamp - _impulseStart) / 1000f)) : 0f;
            (_airSec, _airHost) = isAirDash ? (-leftSec, hostNow + (long)(leftSec * 1000f)) : (hasLanded ? 0f : airSec, _airHost);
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
    /// L'ospite rimette il personaggio in <paramref name="state"/> (SNZ-42: rinasce al letto): come una correzione, l'epoca cresce e gli
    /// stati partiti prima, da dov'era, non contano più; il client lo sa da quella correzione.
    /// </summary>
    public void Respawn(BodyState state, long hostNow)
    {
        Epoch++;
        LastGood = _grounded = state with { Impulse = ImpulseKind.None, IsAirborne = false };
        (_credit, _climbCredit, _fallCredit, _slowing, _ahead) = (0f, 0f, 0f, 0f, 0);
        (_hasClientStamp, _rejectedAtHost, _airborne, _jumping, _airDashed) = (false, hostNow, false, false, false);
    }

    /// <summary>
    /// Un colpo del client, accettato dall'ospite (SNZ-111): finché dura non si corre. Comincia dall'ultimo stato arrivato,
    /// che il client manda insieme alla richiesta.
    /// </summary>
    public void Strike()
    {
        var lasts = (long)(limits.StrikeSeconds * 1000f);
        (_strikeEnd, _walkHost) = (LastGood.Stamp + lasts, _lastHost + lasts);
    }

    // Quando è successo ciò che il client dice, sull'orologio dell'ospite: mai dopo che è arrivato.
    private long HostTime(long stamp, long hostNow) => _hasClientStamp ? Math.Min(hostNow, _anchorHost + stamp - _anchorStamp) : hostNow;

    // Da che quota può essersi staccato chi dice di aver saltato, o null se lì non poteva. Ciò che non si è visto, sul piano o su una
    // scala, si cammina: chi è accanto a una cassa non parte dalla sua cima, se non c'è saltato sopra prima.
    private float? TakeOff(BodyState state, float elapsedSec, Footing? footing)
    {
        var walked = (state with { Y = LastGood.Y }).DistanceTo(LastGood) * limits.MaxClimb;
        var jumped = (byte)(state.Jumps - LastGood.Jumps) > 1 && elapsedSec > JumpMarginSec ? limits.Jump.Height : 0f;
        var floor = MathF.Min(MathF.Max(footing?.Floor ?? LastGood.Y, LastGood.Y), LastGood.Y + walked + jumped);

        if (footing is not { } ground)
        {
            return null; // non vede quel luogo: non può dire da dove si salta
        }

        if (!_airborne)
        {
            // Andata e ritorno su una scala: di dove si è saltati non resta traccia.
            var isFlat = MathF.Abs((ground.Floor ?? LastGood.Y) - (ground.FloorBefore ?? LastGood.Y)) < StillDistance;
            return floor + (isFlat ? 0f : MathF.Min(UnseenClimb, limits.MaxSpeed * limits.MaxClimb * elapsedSec / 2f));
        }

        // Subito dopo il bordo, anche di una cassa su cui si è appena saltati: da lì non si sale comunque più che da terra.
        if (!_airDashed && _airSec <= limits.Jump.LateSeconds + JumpMarginSec)
        {
            return HasTimeToLand(ground, state.Y, elapsedSec) ? MathF.Max(_grounded.Y, Landing(ground)) : _grounded.Y;
        }

        return HasTimeToLand(ground, state.Y, elapsedSec) ? Landing(ground) : null;
    }

    // Il pavimento su cui chi era per aria è arrivato: il più alto fra quello di prima e quello di adesso, se fin lì ci arrivava.
    private float Landing(Footing footing) =>
        footing.Floor is { } here && here <= (_jumping ? MathF.Max(_jumpTop, LastGood.Y) : LastGood.Y + FloorSlack) ? MathF.Max(here, footing.FloorBefore ?? here) : footing.FloorBefore ?? float.NegativeInfinity;

    // Se in questo tempo chi era per aria può aver toccato terra, e da lì essere salito dov'è.
    private bool HasTimeToLand(Footing footing, float y, float elapsedSec)
    {
        if (!_airborne)
        {
            return true;
        }

        var floor = Landing(footing);
        var peak = MathF.Max(_jumping ? _jumpTop : _airY, LastGood.Y);
        var (from, to) = (MathF.Max(0f, LastGood.Y - floor - FloorSlack), MathF.Max(0f, y - floor - FloorSlack));
        var down = SpeedAfter(peak - floor) - SpeedAfter(peak - floor - from);
        var up = limits.Jump.SpeedUnder(limits.Gravity) - SpeedAfter(limits.Jump.Height - to);
        return (down + up) / limits.Gravity <= elapsedSec * (1f + SpeedTolerance);
    }

    // A quanto va chi è caduto di tanti metri, o chi salendo ne ha ancora tanti da fare.
    private float SpeedAfter(float metres) => MathF.Sqrt(2f * limits.Gravity * MathF.Max(0f, metres));

    // Chi è per aria e non cade: dopo un salto si conta dalla cima, se no da dove è finito il pavimento.
    private bool HangsInTheAir(BodyState state, float airSec, float heldSec, long hostNow)
    {
        if (_jumping)
        {
            var sinceTop = ((state.Stamp - _jumpStart) / 1000f) - limits.Jump.SecondsUp(limits.Gravity) - JumpMarginSec + FallGraceSec;
            return MathF.Max(_jumpTop, _grounded.Y + ClimbSlack) - state.Y < LeastFall(sinceTop - heldSec + (_airborne ? Lateness(airSec, hostNow) : 0f));
        }

        return _airborne && _airY - state.Y < LeastFall(airSec - heldSec + Lateness(airSec, hostNow));
    }

    // I metri di uno slancio per elapsed secondi da quando dura da since, e se intanto finisce i restanti a after.
    private float ReachOf(ImpulseShape? shape, float since, float elapsed, float after) => shape is { } form
        ? (form.Distance(since, since + elapsed) * limits.MaxSpeed) + (MathF.Max(0f, since + elapsed - MathF.Max(since, form.Seconds)) * after)
        : 0f;

    // Di un dash si contano anche i metri di tutto il movimento: fra due messaggi non si sa quando è cominciato, e il tratto più veloce
    // non si fa due volte. Prima di vederlo si poteva già correre.
    private float LeftOf(ImpulseShape shape, long stamp, float after) => shape.Interrupts
        ? MathF.Max(0f, ReachOf(shape, 0f, (stamp - _impulseFrom) / 1000f, after) + (limits.MaxSpeed * (1f - shape.EndShare) * MathF.Min(_unseenSec, shape.Seconds)) - _impulseDone)
        : float.PositiveInfinity;

    // Per quanto di questo tempo non si poteva correre: tutto andando all'indietro, se no ciò che cade dentro il colpo.
    private float WalkingSeconds(BodyState state, float elapsedSec, long at) =>
        state.Impulse == ImpulseKind.None && LastGood.Impulse == ImpulseKind.None && IsBackwards(state, LastGood.Yaw) && IsBackwards(state, state.Yaw)
            ? elapsedSec
            : Math.Clamp(MathF.Max((_strikeEnd - LastGood.Stamp) / 1000f, ((_walkHost - ClockMarginMsec - at) / 1000f) + elapsedSec), 0f, elapsedSec);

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

    private long SinceRejection(long hostNow) => _rejectedAtHost is { } at ? Math.Max(0, hostNow - at) : 0;

    // Il tempo del client dall'ancora supera quello dell'ospite oltre i margini.
    private bool RunsAhead(long stamp, long hostNow)
    {
        var clientElapsed = stamp - _anchorStamp;
        var hostElapsed = hostNow - _anchorHost;
        var drift = Math.Clamp((long)(hostElapsed * ClockRateTolerance), 0, ClockDriftCapMsec);
        return clientElapsed > hostElapsed + drift + ClockMarginMsec;
    }
}
