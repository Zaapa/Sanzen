using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Definitions.Handwork;
using Sanzen.Core.Data.Parameters;

namespace Sanzen.Core.Rules.Crafting;

/// <summary>
/// Il lavoro a mano come lo gioca chi sta alla Fucina (SNZ-276, MINIGIOCO_FABBRO §2-§3): le fasi della ricetta una dopo l'altra, ognuna col
/// tempo che passa (<see cref="Advance"/>) e coi due comandi, Lavora (<see cref="Press"/> e <see cref="Release"/>) e i quattro segni
/// (<see cref="PressSign"/>). I gesti si giudicano qui, col tempo di questo PC, con <see cref="HandworkRules"/>; a fase finita il resoconto
/// (<see cref="Report"/>) è ciò che si manda a chi decide, che ne rifà i punteggi e controlla che la fase sia durata almeno il suo minimo
/// (<see cref="HandworkRules.LeastSeconds"/>): qui un gesto non si giudica mai prima della sua finestra, quindi chi gioca davvero ci sta.
/// <para>Una fase comincia quando lo dice chi mostra il lavoro (<see cref="Begin"/>: la camera è arrivata alla postazione, chi decide ha
/// risposto) con l'avviso di che cosa viene (<see cref="HandworkMoment.Notice"/>, SNZ-338: per <c>noticeSeconds</c> i comandi non contano,
/// e così anche fra il mantice e la colata), e dopo <see cref="HandworkPlayState.Over"/> si passa alla prossima con <see cref="Next"/>. I gesti che vedono gli altri si
/// prendono in ordine con <see cref="TryTakeGesture"/>. Niente allocazioni a ogni passo: solo all'inizio e alla fine di una fase.</para>
/// <para>SNZ-284, il Laboratorio (MINIGIOCO_ALCHIMISTA §3): il mortaio (<see cref="HandworkMoment.Beat"/>, poi il versamento da solo,
/// <see cref="HandworkMoment.Tip"/>), il calderone (<see cref="HandworkMoment.Brew"/>: dalla SNZ-377 solo la mescolata, <see cref="Stir"/> e
/// <see cref="StirKey"/>) e l'alambicco (<see cref="HandworkMoment.Drip"/>, l'avviso, <see cref="HandworkMoment.Fill"/>).</para>
/// </summary>
public sealed class HandworkPlay
{
    // Quanti gesti aspettano al più di essere presi: oltre, si perde il più vecchio (servono solo a chi guarda).
    private const int GestureRoom = 16;

    // I tempi a virgola mobile si confrontano a meno di questo.
    private const double Tolerance = 1e-9;

    private readonly HandworkRules _rules;
    private readonly HandworkParameters _numbers;
    private readonly IReadOnlyList<HandworkPhaseDef> _phases;
    private readonly long _seed;
    private readonly HandworkGesture[] _gestures = new HandworkGesture[GestureRoom];
    private readonly HandworkHit[] _gestureHits = new HandworkHit[GestureRoom];
    private int _gestureFirst;
    private int _gestureCount;
    private readonly List<int> _scores = [];
    private List<HandworkHit> _hits = [];
    private IReadOnlyList<SequenceSign> _signs = [];
    private SmeltBellows? _bellows;
    private BrewCauldron? _cauldron;
    private double _stirRate;
    private double _stirPending;
    private int _stirKey = -1;
    private double _stirTurns;
    private double _headSeconds;
    private bool _startCut;
    private bool _endCut;
    private bool _isHolding;
    private double _held;
    private double _seconds;
    private int _goodHits;
    private HandworkMoment _coming;

    /// <summary>Il lavoro a mano della ricetta <paramref name="recipe"/>, che deve avere il suo <c>handwork</c>, coi segni del seme <paramref name="seed"/>.</summary>
    public HandworkPlay(HandworkRules rules, RecipeDef recipe, long seed)
    {
        _rules = rules ?? throw new ArgumentNullException(nameof(rules));
        Recipe = recipe ?? throw new ArgumentNullException(nameof(recipe));
        _phases = (recipe.Handwork ?? throw new ArgumentException($"La ricetta {recipe.Id.Value} non si lavora a mano.", nameof(recipe))).Phases;
        _numbers = rules.Parameters.Handwork;
        _seed = seed;
    }

    /// <summary>La ricetta.</summary>
    public RecipeDef Recipe { get; }

    /// <summary>I punteggi delle fasi finite, nell'ordine della ricetta (SNZ-377): quelli che calcola anche chi decide.</summary>
    public IReadOnlyList<int> Scores => _scores;

    /// <summary>La qualità del lavoro fin qui, da 0 a 100 (<see cref="HandworkRules.QualityOf"/>); <c>null</c> prima della fine della prima fase.</summary>
    public int? Quality => _rules.QualityOf(Recipe.Handwork!, _scores);

    /// <summary>Quante fasi ha il lavoro.</summary>
    public int PhaseCount => _phases.Count;

    /// <summary>La fase in corso, dalla prima (0); a lavoro finito, il numero delle fasi.</summary>
    public int PhaseIndex { get; private set; }

    /// <summary>La fase in corso; <c>null</c> a lavoro finito.</summary>
    public HandworkPhaseDef? Phase => PhaseIndex < _phases.Count ? _phases[PhaseIndex] : null;

    /// <summary>A che punto è la fase in corso.</summary>
    public HandworkPlayState State { get; private set; }

    /// <summary>Il momento della fase in corso; <see cref="HandworkMoment.None"/> se non si gioca.</summary>
    public HandworkMoment Moment { get; private set; }

    /// <summary>
    /// Il momento che viene (SNZ-338): durante l'avviso, quello dopo; con la fase pronta e non ancora cominciata, il primo della fase;
    /// altrimenti <see cref="HandworkMoment.None"/>.
    /// </summary>
    public HandworkMoment Coming => Moment == HandworkMoment.Notice ? _coming
        : State == HandworkPlayState.Ready && Phase is { } phase ? FirstMoment(phase)
        : HandworkMoment.None;

    /// <summary>Da quanti secondi dura il momento.</summary>
    public double MomentSeconds => _seconds;

    /// <summary>Il termometro della fusione o del calderone, da 0 a 1.</summary>
    public double Heat => Phase switch
    {
        SmeltPhaseDef => _bellows?.Heat ?? 0,
        BrewPhaseDef => _cauldron?.Heat ?? 0,
        _ => 0,
    };

    /// <summary>Dove sta il termometro rispetto alla fascia giusta (nel calderone, quella dello stadio).</summary>
    public BellowsHeat HeatState => Phase switch
    {
        SmeltPhaseDef => _bellows?.State ?? BellowsHeat.Cold,
        BrewPhaseDef => _cauldron?.State ?? BellowsHeat.Cold,
        _ => BellowsHeat.Cold,
    };

    /// <summary>Lo stadio del calderone, dal primo (0); 0 fuori dal calderone.</summary>
    public int Stage => Phase is BrewPhaseDef && _cauldron is { } cauldron ? cauldron.Stage : 0;

    /// <summary>Quanti stadi ha il calderone in corso; 0 fuori dal calderone.</summary>
    public int StageCount => Phase is BrewPhaseDef brew ? brew.Heat.Count : 0;

    /// <summary>La fascia di calore dello stadio del calderone; quella del primo prima che cominci.</summary>
    public BrewHeat StageHeat => Phase is BrewPhaseDef brew ? (_cauldron?.StageHeat ?? brew.Heat[0]) : BrewHeat.Low;

    /// <summary>Quanti giri al secondo fa la mescolata, in un verso o nell'altro.</summary>
    public double StirRate => Math.Abs(_stirRate);

    /// <summary>Com'è la mescolata rispetto alla sua fascia; fuori dal calderone, troppo piano.</summary>
    public BrewStir StirState => _cauldron is { } cauldron && Phase is BrewPhaseDef ? cauldron.StirOf(StirRate) : BrewStir.Slow;

    /// <summary>La mescolata giusta dello stadio del calderone, [da, a] giri al secondo (SNZ-377: segue il fuoco); fuori dal calderone, vuota.</summary>
    public IReadOnlyList<double> StirBand => _cauldron is { } cauldron && Phase is BrewPhaseDef ? cauldron.StirBand : [];

    /// <summary>Quanto manca al battito dopo del pestello, in parti della cadenza: 1 appena dopo un battito, 0 quando tocca; 1 fuori dal mortaio.</summary>
    public double BeatLeft
    {
        get
        {
            if (Moment != HandworkMoment.Beat)
            {
                return 1;
            }

            var beat = _numbers.Grind.BeatSeconds;
            var next = Math.Max(1, Math.Ceiling((_seconds / beat) - Tolerance));
            return Math.Clamp(((next * beat) - _seconds) / beat, 0, 1);
        }
    }

    /// <summary>Lo stadio delle erbe nel mortaio, da 0 (foglie) a <c>stages − 1</c> (polvere): cresce coi battiti non fuori.</summary>
    public int HerbStage { get; private set; }

    /// <summary>Come sono le gocce dell'alambicco adesso.</summary>
    public DistillDrops Drops
    {
        get
        {
            if (Moment != HandworkMoment.Drip)
            {
                return Phase is DistillPhaseDef && State == HandworkPlayState.Playing ? DistillDrops.Tail : DistillDrops.None;
            }

            return _seconds < _headSeconds ? DistillDrops.Head
                : _seconds < _headSeconds + _numbers.Distill.HeartSeconds ? DistillDrops.Heart
                : DistillDrops.Tail;
        }
    }

    /// <summary>Vero mentre la boccetta sta sotto il becco: dal taglio d'inizio a quello di fine, e mentre si riempie.</summary>
    public bool IsBottled => (Moment == HandworkMoment.Drip && _startCut && !_endCut) || (Moment == HandworkMoment.Fill && _isHolding);

    /// <summary>Quanto è piena la boccetta (1 è la linea del 100%).</summary>
    public double FillLevel => Moment == HandworkMoment.Fill || (Phase is DistillPhaseDef && State == HandworkPlayState.Over) ? _rules.FillLevel(_held) : 0;

    /// <summary>Quanto è pieno lo stampo della colata (1 è la tacca del 100%).</summary>
    public double PourLevel => Moment == HandworkMoment.Pour ? _rules.PourLevel(_held) : 0;

    /// <summary>Quanti colpi o segni ha la fase in corso (1 nella fusione e nella tempra).</summary>
    public int Count => Phase switch
    {
        HammerPhaseDef hammer => hammer.Strikes,
        SequencePhaseDef sequence => sequence.Prompts,
        GrindPhaseDef grind => grind.Beats,
        DistillPhaseDef => 3,
        _ => 1,
    };

    /// <summary>Quanti gesti della fase sono già giudicati.</summary>
    public int Done => _hits.Count;

    /// <summary>
    /// Quanto manca all'anello per toccare il segno, in parti del suo tempo: 1 quando compare, 0 quando tocca, sotto 0 dopo (finché il colpo
    /// è ancora buono); 1 fuori dall'anello.
    /// </summary>
    public double RingLeft => Moment == HandworkMoment.Ring ? 1 - (_seconds / _numbers.Hammer.RingSeconds) : 1;

    /// <summary>Da quanto si raffredda il pezzo della tempra, in secondi.</summary>
    public double CooledSeconds { get; private set; }

    /// <summary>Vero quando il pezzo della tempra è nell'acqua.</summary>
    public bool IsDipped { get; private set; }

    /// <summary>Quanti secondi si è tenuto giù Lavora: nella colata e nel vapore della tempra.</summary>
    public double HeldSeconds => _held;

    /// <summary>Vero mentre si tiene giù Lavora per la colata o per il vapore.</summary>
    public bool IsHolding => _isHolding;

    /// <summary>Il segno da premere adesso; <c>null</c> fuori dalla sequenza o nella pausa.</summary>
    public SequenceSign? Sign => Moment == HandworkMoment.Prompt && Done < _signs.Count ? _signs[Done] : null;

    /// <summary>Quanto resta della barra del segno, da 1 a 0.</summary>
    public double BarLeft => Moment == HandworkMoment.Prompt ? Math.Max(0, 1 - (_seconds / _numbers.Sequence.PromptSeconds)) : 0;

    /// <summary>Com'è andato l'ultimo gesto giudicato; <c>null</c> se nella fase non ce n'è ancora uno.</summary>
    public HandworkHit? LastHit { get; private set; }

    /// <summary>Lo stadio del pezzo.</summary>
    public HandworkPiece Piece { get; private set; }

    /// <summary>La posa del momento, o quella con cui comincia la fase in corso.</summary>
    public HandworkPose Pose => Phase switch
    {
        SmeltPhaseDef => Moment == HandworkMoment.Pour || Coming == HandworkMoment.Pour || State == HandworkPlayState.Over ? HandworkPose.Pour : HandworkPose.Bellows,
        HammerPhaseDef => HandworkPose.Hammer,
        QuenchPhaseDef => HandworkPose.Quench,
        SequencePhaseDef { Tool: SequenceTool.Rivets } => HandworkPose.Rivet,
        SequencePhaseDef { Tool: SequenceTool.String } => HandworkPose.String,
        SequencePhaseDef => HandworkPose.Grind,
        GrindPhaseDef => HandworkPose.Pestle,
        BrewPhaseDef => HandworkPose.Stir,
        DistillPhaseDef => State == HandworkPlayState.Over ? HandworkPose.Cork : HandworkPose.Distill,
        _ => HandworkPose.Bellows,
    };

    /// <summary>La postazione della fase in corso.</summary>
    public HandworkStation Station => Phase is { } phase ? StationOf(phase) : HandworkStation.Anvil;

    /// <summary>Il resoconto della fase finita, da mandare a chi decide; <c>null</c> finché la fase non è finita.</summary>
    public HandworkPhaseReport? Report { get; private set; }

    /// <summary>
    /// La postazione di una fase: la fusione alla forgia, la martellatura e i ribattini all'incudine, la tempra alla vasca, la mola, il banco; il
    /// mortaio, il calderone e l'alambicco del Laboratorio (SNZ-284).
    /// </summary>
    public static HandworkStation StationOf(HandworkPhaseDef phase) => phase switch
    {
        SmeltPhaseDef => HandworkStation.Forge,
        HammerPhaseDef => HandworkStation.Anvil,
        QuenchPhaseDef => HandworkStation.Tub,
        SequencePhaseDef { Tool: SequenceTool.Rivets } => HandworkStation.Anvil,
        SequencePhaseDef { Tool: SequenceTool.String } => HandworkStation.Bench,
        SequencePhaseDef => HandworkStation.Grindstone,
        GrindPhaseDef => HandworkStation.Mortar,
        BrewPhaseDef => HandworkStation.Cauldron,
        DistillPhaseDef => HandworkStation.Alembic,
        null => throw new ArgumentNullException(nameof(phase)),
        _ => throw new ArgumentException($"Una fase senza postazione: {phase.TypeName}.", nameof(phase)),
    };

    /// <summary>Comincia la fase in corso, se è pronta.</summary>
    public void Begin()
    {
        if (State != HandworkPlayState.Ready || Phase is not { } phase)
        {
            return;
        }

        State = HandworkPlayState.Playing;
        _hits = new List<HandworkHit>(Count);
        (_seconds, _held, _isHolding, LastHit, Report) = (0, 0, false, null, null);
        switch (phase)
        {
            case SmeltPhaseDef:
                _bellows = _rules.NewBellows();
                break;
            case QuenchPhaseDef:
                (CooledSeconds, IsDipped) = (0, false);
                break;
            case SequencePhaseDef sequence:
                _signs = HandworkRules.SignsOf(sequence, _seed);
                break;
            case GrindPhaseDef:
                HerbStage = 0;
                break;
            case BrewPhaseDef brew:
                _cauldron = _rules.NewCauldron(brew);
                (_stirRate, _stirPending, _stirKey, _stirTurns) = (0, 0, -1, 0);
                break;
            case DistillPhaseDef:
                (_headSeconds, _startCut, _endCut) = (_rules.HeadSecondsOf(_seed), false, false);
                break;
        }

        (Moment, _coming) = (HandworkMoment.Notice, FirstMoment(phase));
    }

    // Il primo momento di una fase, dopo l'avviso.
    private static HandworkMoment FirstMoment(HandworkPhaseDef phase) => phase switch
    {
        SmeltPhaseDef => HandworkMoment.Bellows,
        HammerPhaseDef => HandworkMoment.Ring,
        QuenchPhaseDef => HandworkMoment.Cool,
        SequencePhaseDef => HandworkMoment.Prompt,
        GrindPhaseDef => HandworkMoment.Beat,
        BrewPhaseDef => HandworkMoment.Brew,
        DistillPhaseDef => HandworkMoment.Drip,
        _ => throw new InvalidOperationException($"Una fase che non si gioca: {phase.TypeName}."),
    };

    /// <summary>Passano <paramref name="seconds"/> secondi: i momenti finiscono quando è il loro tempo, anche più d'uno in un passo.</summary>
    public void Advance(double seconds)
    {
        var left = seconds;
        while (left > 0 && State == HandworkPlayState.Playing)
        {
            left = Step(left);
        }
    }

    /// <summary>
    /// Lavora, premuto: il mantice, l'inizio della colata, il colpo di martello, l'immersione; il pestello, il soffietto del calderone, i tagli
    /// all'alambicco e l'inizio del riempimento (SNZ-284).
    /// </summary>
    public void Press()
    {
        if (State != HandworkPlayState.Playing)
        {
            return;
        }

        switch (Moment)
        {
            case HandworkMoment.Bellows:
                _bellows!.Press();
                Show(HandworkGesture.Bellows, _bellows.State switch
                {
                    BellowsHeat.Right => HandworkHit.Perfect,
                    BellowsHeat.Cold => HandworkHit.Good,
                    _ => HandworkHit.Miss,
                });
                break;
            case HandworkMoment.Pour when !_isHolding && _held <= 0:
                _isHolding = true;
                break;
            case HandworkMoment.Ring:
                var strike = _rules.JudgeStrike(_seconds - _numbers.Hammer.RingSeconds);
                Show(HandworkGesture.Strike, strike);
                Judged(strike);
                break;
            case HandworkMoment.Cool:
                var dip = _rules.JudgeDip(CooledSeconds);
                Show(HandworkGesture.Dip, dip);
                (LastHit, IsDipped, _isHolding, _held, _seconds) = (dip, true, true, 0, 0);
                _hits.Add(dip);
                Moment = HandworkMoment.Steam;
                Piece = HandworkPiece.Tempered;
                break;
            case HandworkMoment.Beat:
                PressBeat();
                break;
            case HandworkMoment.Drip:
                PressCut();
                break;
            case HandworkMoment.Fill when !_isHolding && _held <= 0:
                _isHolding = true;
                break;
        }
    }

    /// <summary>
    /// La mescolata, <paramref name="turns"/> giri (in senso orario positivi, <see cref="StirTurns"/>): dal mouse e dalla levetta destra. Conta
    /// solo nel calderone; la velocità la segue in <c>stirSmoothSeconds</c>.
    /// </summary>
    public void Stir(double turns)
    {
        if (State == HandworkPlayState.Playing && Moment == HandworkMoment.Brew && double.IsFinite(turns))
        {
            _stirPending += turns;
        }
    }

    /// <summary>Uno dei quattro tasti della mescolata, W D S A (0 su, 1 destra, 2 giù, 3 sinistra): presi in giro, un quarto di giro ciascuno.</summary>
    public void StirKey(int key)
    {
        if (State != HandworkPlayState.Playing || Moment != HandworkMoment.Brew || key is < 0 or > 3)
        {
            return;
        }

        _stirPending += StirTurns.OfKeys(_stirKey, key);
        _stirKey = key;
    }

    /// <summary>Lavora, lasciato: la fine della colata, il pezzo alzato dall'acqua.</summary>
    public void Release()
    {
        if (State != HandworkPlayState.Playing || !_isHolding)
        {
            return;
        }

        _isHolding = false;
        if (Moment == HandworkMoment.Pour)
        {
            Poured();
        }
        else if (Moment == HandworkMoment.Fill)
        {
            Filled();
        }
        else if (Moment == HandworkMoment.Steam)
        {
            End(_held);
        }
    }

    /// <summary>Uno dei quattro segni, premuto: nella sequenza si giudica, altrove non fa niente.</summary>
    public void PressSign(SequenceSign sign)
    {
        if (State != HandworkPlayState.Playing || Moment != HandworkMoment.Prompt || Sign is not { } shown)
        {
            return;
        }

        var hit = _rules.JudgePrompt(shown, sign, _seconds);
        Show(HandworkGesture.Sign, hit);
        Judged(hit);
    }

    /// <summary>Dopo una fase finita, la prossima è pronta (o il lavoro è finito).</summary>
    public void Next()
    {
        if (State != HandworkPlayState.Over)
        {
            return;
        }

        PhaseIndex++;
        (Moment, _seconds, _held, _isHolding, LastHit) = (HandworkMoment.None, 0, 0, false, null);
        (_stirRate, _stirPending, _stirKey, _stirTurns) = (0, 0, -1, 0);
        _hits = [];
        State = PhaseIndex < _phases.Count ? HandworkPlayState.Ready : HandworkPlayState.Done;
    }

    /// <summary>Il gesto più vecchio non ancora preso, per chi guarda; falso se non ce n'è.</summary>
    public bool TryTakeGesture(out HandworkGesture gesture, out HandworkHit hit)
    {
        if (_gestureCount == 0)
        {
            (gesture, hit) = (default, default);
            return false;
        }

        (gesture, hit) = (_gestures[_gestureFirst], _gestureHits[_gestureFirst]);
        _gestureFirst = (_gestureFirst + 1) % GestureRoom;
        _gestureCount--;
        return true;
    }

    // Un pezzo del passo, fino alla fine del momento al più: dice quanto ne resta.
    private double Step(double seconds) => Moment switch
    {
        HandworkMoment.Bellows => StepBellows(seconds),
        HandworkMoment.Pour => StepPour(seconds),
        HandworkMoment.Ring => StepTimed(seconds, _numbers.Hammer.RingSeconds + _numbers.Hammer.Good),
        HandworkMoment.Rest => StepRest(seconds),
        HandworkMoment.Cool => StepCool(seconds),
        HandworkMoment.Steam => StepSteam(seconds),
        HandworkMoment.Prompt => StepTimed(seconds, _numbers.Sequence.PromptSeconds),
        HandworkMoment.Notice => StepNotice(seconds),
        HandworkMoment.Beat => StepBeat(seconds),
        HandworkMoment.Tip => StepTip(seconds),
        HandworkMoment.Brew => StepBrew(seconds),
        HandworkMoment.Drip => StepDrip(seconds),
        HandworkMoment.Fill => StepFill(seconds),
        _ => 0,
    };

    private double StepBellows(double seconds)
    {
        var bellows = _bellows!;
        var used = Math.Max(0, Math.Min(seconds, _numbers.Smelt.BellowsSeconds - bellows.ElapsedSeconds));
        bellows.Advance(used);
        if (bellows.IsOver)
        {
            (Moment, _coming, _seconds, _held, _isHolding) = (HandworkMoment.Notice, HandworkMoment.Pour, 0, 0, false);
        }

        return seconds - used;
    }

    // L'avviso: i comandi non contano (Press, Release e PressSign non hanno un caso per lui), poi il momento che viene, da zero.
    private double StepNotice(double seconds)
    {
        var notice = _numbers.NoticeSeconds;
        var used = Math.Max(0, Math.Min(seconds, notice - _seconds));
        _seconds += used;
        if (_seconds + Tolerance >= notice)
        {
            (Moment, _coming, _seconds, _held, _isHolding) = (_coming, HandworkMoment.None, 0, 0, false);
        }

        return seconds - used;
    }

    // La colata: tenuta, lo stampo si riempie fino a pourSeconds (e trabocca); mai cominciata entro pourSeconds, è fuori.
    private double StepPour(double seconds)
    {
        var most = _numbers.Smelt.PourSeconds;
        if (_isHolding)
        {
            var pour = Math.Max(0, Math.Min(seconds, most - _held));
            _held += pour;
            if (_held + Tolerance >= most)
            {
                _isHolding = false;
                Poured();
            }

            return seconds - pour;
        }

        var wait = Math.Max(0, Math.Min(seconds, most - _seconds));
        _seconds += wait;
        if (_seconds + Tolerance >= most)
        {
            Poured();
        }

        return seconds - wait;
    }

    // L'anello e la barra del segno: passato il loro tempo senza un gesto, sono fuori.
    private double StepTimed(double seconds, double end)
    {
        var used = Math.Max(0, Math.Min(seconds, end - _seconds));
        _seconds += used;
        if (_seconds + Tolerance >= end && seconds > used)
        {
            Judged(HandworkHit.Miss);
        }

        return seconds - used;
    }

    private double StepRest(double seconds)
    {
        var isHammer = Phase is HammerPhaseDef;
        var pause = isHammer ? _numbers.Hammer.PauseSeconds : _numbers.Sequence.PauseSeconds;
        var used = Math.Max(0, Math.Min(seconds, pause - _seconds));
        _seconds += used;
        if (_seconds + Tolerance >= pause)
        {
            (_seconds, Moment) = (0, isHammer ? HandworkMoment.Ring : HandworkMoment.Prompt);
        }

        return seconds - used;
    }

    private double StepCool(double seconds)
    {
        var most = _numbers.Quench.CoolSeconds;
        var used = Math.Max(0, Math.Min(seconds, most - CooledSeconds));
        CooledSeconds += used;
        if (CooledSeconds + Tolerance >= most && seconds > used)
        {
            // Mai immerso: resta tenero.
            (LastHit, Piece) = (HandworkHit.Miss, HandworkPiece.Tempered);
            _hits.Add(HandworkHit.Miss);
            End(0);
        }

        return seconds - used;
    }

    private double StepSteam(double seconds)
    {
        var hold = _numbers.Quench.HoldSeconds;
        var used = Math.Max(0, Math.Min(seconds, hold - _held));
        _held += used;
        if (_held + Tolerance >= hold)
        {
            _isHolding = false;
            End(hold);
        }

        return seconds - used;
    }

    // Il mortaio: il battito k batte a k · beatSeconds; passata la sua finestra buona senza una pressione è perso (fuori, senza schizzo).
    private double StepBeat(double seconds)
    {
        var grind = _numbers.Grind;
        var end = (_hits.Count + 1) * grind.BeatSeconds + grind.Good;
        var used = Math.Max(0, Math.Min(seconds, end - _seconds));
        _seconds += used;
        if (_seconds + Tolerance >= end && seconds > used)
        {
            Beaten(HandworkHit.Miss);
        }

        return seconds - used;
    }

    // Una pressione nel mortaio: giudica il battito più vicino, se è ancora da giudicare; se no (troppo presto, a raffica, dopo l'ultimo) è
    // uno schizzo e basta.
    private void PressBeat()
    {
        var grind = (GrindPhaseDef)Phase!;
        var beat = _numbers.Grind.BeatSeconds;
        var nearest = (int)Math.Round(_seconds / beat, MidpointRounding.AwayFromZero);
        var next = _hits.Count + 1;
        if (nearest != next || nearest > grind.Beats)
        {
            Show(HandworkGesture.Beat, HandworkHit.Miss);
            return;
        }

        var hit = _rules.JudgeBeat(_seconds - (nearest * beat));
        Show(HandworkGesture.Beat, hit);
        Beaten(hit);
    }

    // Un battito giudicato: le erbe passano di stadio coi battiti non fuori; all'ultimo, il versamento.
    private void Beaten(HandworkHit hit)
    {
        var grind = (GrindPhaseDef)Phase!;
        LastHit = hit;
        _hits.Add(hit);
        if (hit != HandworkHit.Miss)
        {
            _goodHits++;
            var stages = _numbers.Grind.Stages;
            HerbStage = Math.Min(stages - 1, _goodHits * stages / grind.Beats);
        }

        if (_hits.Count >= grind.Beats)
        {
            (Moment, _seconds) = (HandworkMoment.Tip, 0);
            Show(HandworkGesture.Pour, HandworkHit.Perfect);
        }
    }

    // Il versamento nel calderone: da solo, pourSeconds.
    private double StepTip(double seconds)
    {
        var most = _numbers.Grind.PourSeconds;
        var used = Math.Max(0, Math.Min(seconds, most - _seconds));
        _seconds += used;
        if (_seconds + Tolerance >= most)
        {
            End(0);
        }

        return seconds - used;
    }

    // Il calderone: il termometro scende, gli stadi passano, la mescolata segue i giri. Tutti gli stadi passati, la fase finisce.
    private double StepBrew(double seconds)
    {
        var cauldron = _cauldron!;
        var smooth = _numbers.Brew.StirSmoothSeconds;
        var used = Math.Max(0, Math.Min(seconds, (cauldron.StageCount * _numbers.Brew.StageSeconds) - cauldron.ElapsedSeconds));
        _stirRate += _stirPending / smooth;
        TurnGestures(_stirPending, cauldron);
        _stirPending = 0;
        cauldron.Advance(used, StirRate);
        _stirRate *= Math.Exp(-used / smooth);
        if (cauldron.IsOver)
        {
            End(cauldron.SecondsHeatInBand, cauldron.SecondsStirInBand);
            return 0;
        }

        return seconds - used;
    }

    // SNZ-377: un giro di mescolata, in un verso o nell'altro, è un gesto (il mestolo che gira, anche per chi guarda), com'è andato secondo la
    // mescolata di quel momento: un giro senza il giocatore che gira non c'è.
    private void TurnGestures(double turns, BrewCauldron cauldron)
    {
        _stirTurns += Math.Abs(turns);
        while (_stirTurns >= 1)
        {
            _stirTurns -= 1;
            Show(HandworkGesture.Bellows, cauldron.StirOf(StirRate) switch
            {
                BrewStir.Right => HandworkHit.Perfect,
                BrewStir.Slow => HandworkHit.Good,
                _ => HandworkHit.Miss,
            });
        }
    }

    // L'alambicco: il taglio d'inizio non fatto alla fine del cuore è fuori; quello di fine non fatto entro cutTimeout dalla fine del cuore è
    // fuori, e si passa al riempimento.
    private double StepDrip(double seconds)
    {
        var distill = _numbers.Distill;
        var heartEnd = _headSeconds + distill.HeartSeconds;
        var end = _startCut ? heartEnd + distill.CutTimeout : heartEnd;
        var used = Math.Max(0, Math.Min(seconds, end - _seconds));
        _seconds += used;
        if (_seconds + Tolerance >= end && seconds > used)
        {
            if (!_startCut)
            {
                (_startCut, LastHit) = (true, HandworkHit.Miss);
                _hits.Add(HandworkHit.Miss);
            }
            else
            {
                Cut(HandworkHit.Miss);
            }
        }

        return seconds - used;
    }

    // Lavora all'alambicco: la boccetta sotto il becco (il taglio d'inizio), poi via (quello di fine).
    private void PressCut()
    {
        var distill = _numbers.Distill;
        if (!_startCut)
        {
            var start = _rules.JudgeStartCut(_seconds - _headSeconds);
            Show(HandworkGesture.Cut, start);
            (_startCut, LastHit) = (true, start);
            _hits.Add(start);
            return;
        }

        var hit = _rules.JudgeEndCut(_seconds - (_headSeconds + distill.HeartSeconds));
        Show(HandworkGesture.Cut, hit);
        Cut(hit);
    }

    // Il taglio di fine giudicato: l'avviso, poi il riempimento.
    private void Cut(HandworkHit hit)
    {
        (_endCut, LastHit) = (true, hit);
        _hits.Add(hit);
        (Moment, _coming, _seconds, _held, _isHolding) = (HandworkMoment.Notice, HandworkMoment.Fill, 0, 0, false);
    }

    // Il riempimento: tenuto, la boccetta si riempie e, oltre la linea buona, trabocca (fuori); mai cominciato entro cutTimeout, è fuori.
    private double StepFill(double seconds)
    {
        var distill = _numbers.Distill;
        if (_isHolding)
        {
            var most = distill.FillGood[1] / distill.FillPerSecond;
            var fill = Math.Max(0, Math.Min(seconds, most - _held));
            _held += fill;
            if (_held + Tolerance >= most && seconds > fill)
            {
                _held += seconds - fill;
                _isHolding = false;
                Filled();
                return 0;
            }

            return seconds - fill;
        }

        var wait = Math.Max(0, Math.Min(seconds, distill.CutTimeout - _seconds));
        _seconds += wait;
        if (_seconds + Tolerance >= distill.CutTimeout)
        {
            Filled();
        }

        return seconds - wait;
    }

    // La boccetta lasciata: si giudica il livello, il tappo, e l'alambicco finisce.
    private void Filled()
    {
        var hit = _held > 0 ? _rules.JudgeFill(_rules.FillLevel(_held)) : HandworkHit.Miss;
        Show(HandworkGesture.Fill, hit);
        LastHit = hit;
        _hits.Add(hit);
        End(0);
    }

    // La colata lasciata: si giudica il livello e la fusione finisce.
    private void Poured()
    {
        var hit = _held > 0 ? _rules.JudgePour(_rules.PourLevel(_held)) : HandworkHit.Miss;
        Show(HandworkGesture.Pour, hit);
        LastHit = hit;
        _hits.Add(hit);
        Piece = HandworkPiece.Raw;
        End(_bellows!.SecondsInBand);
    }

    // Un colpo o un segno giudicato: la pausa, o la fine della fase. Il pezzo martellato cambia forma coi colpi buoni.
    private void Judged(HandworkHit hit)
    {
        LastHit = hit;
        _hits.Add(hit);
        if (hit != HandworkHit.Miss && Phase is HammerPhaseDef hammer)
        {
            _goodHits++;
            var shape = Math.Min(hammer.Stages - 1, _goodHits * hammer.Stages / hammer.Strikes);
            Piece = shape <= 0 ? HandworkPiece.Raw : shape >= hammer.Stages - 1 ? HandworkPiece.Straw : HandworkPiece.Hot;
        }

        if (_hits.Count >= Count)
        {
            End(0);
            return;
        }

        (Moment, _seconds) = (HandworkMoment.Rest, 0);
    }

    private void End(double seconds, double stirSeconds = 0)
    {
        Report = new HandworkPhaseReport([.. _hits], seconds, stirSeconds);
        _scores.Add(Phase is { } phase ? _rules.ScoreOf(phase, Report) ?? 0 : 0);
        (State, Moment, _goodHits) = (HandworkPlayState.Over, HandworkMoment.None, 0);
        if (Phase is SequencePhaseDef)
        {
            Piece = HandworkPiece.Tempered;
        }
    }

    private void Show(HandworkGesture gesture, HandworkHit hit)
    {
        if (_gestureCount == GestureRoom)
        {
            _gestureFirst = (_gestureFirst + 1) % GestureRoom;
            _gestureCount--;
        }

        var at = (_gestureFirst + _gestureCount) % GestureRoom;
        (_gestures[at], _gestureHits[at]) = (gesture, hit);
        _gestureCount++;
    }
}
