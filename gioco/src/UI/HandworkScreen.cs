using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Definitions.Handwork;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Localization;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Levels;
using Sanzen.Core.Models;
using Sanzen.Core.Rules.Characters;
using Sanzen.Core.Rules.Crafting;
using Sanzen.Core.Rules.Inventory;
using Sanzen.Gameplay;
using Sanzen.World;

namespace Sanzen.UI;

/// <summary>
/// Il lavoro a mano alla Fucina (SNZ-276, MINIGIOCO_FABBRO §2-§7), tutto in prima persona. «Lavora a mano» nella schermata della lavorazione
/// chiede di cominciare (<see cref="Ask"/>); se chi decide dice sì, la schermata si chiude e il personaggio, senza camminare, scivola da una
/// postazione all'altra della Fucina (<see cref="HandworkStations"/>: la forgia col mantice, l'incudine, la vasca, la mola o il banco), con la
/// camera agli occhi che va dove la posa vuole (<see cref="ThirdPersonCamera.SetWorkLook"/>) senza scatti. A ogni postazione si gioca una fase
/// (<see cref="HandworkPlay"/>, le regole in Sanzen.Core) con due comandi, Lavora (<c>craft_act</c>) e i quattro segni (<c>craft_up/right/down/left</c>),
/// mostrati col simbolo del dispositivo usato per ultimo; in alto la fase («Martellatura · 2 di 4»), a lato un indicatore piccolo
/// (<see cref="HandworkGauge"/>). Busto e braccia fanno le pose della Fucina con martello, pinza e pezzo (<see cref="HandworkBody"/>), e ogni gesto
/// va anche a chi guarda (<see cref="IHandwork.ShowGesture"/>). La prima fase finita è la colata (<see cref="IHandwork.Pour"/>), le altre si
/// mandano insieme alla fine (<see cref="IHandwork.FinishHandwork"/>); l'esito dice il grado, la statistica che ne viene, il punteggio, i
/// materiali risparmiati e l'esperienza. «Smetti» (Esc, Start) chiede conferma, in ogni momento, e dice che cosa succede: prima della colata i
/// materiali restano, dopo il pezzo esce Comune. Mentre si lavora la schermata tiene il focus: il personaggio non si muove, non colpisce, e il
/// rombo delle scorciatoie non si vede. Le postazioni, le distanze e gli sguardi stanno in <c>handwork_screen.tscn</c>.
/// <para>SNZ-338: andando alla postazione e all'inizio di ogni fase, e fra il mantice e la colata, l'avviso in alto dice che cosa viene e
/// come si fa (<see cref="HandworkMoment.Notice"/>: per <c>noticeSeconds</c> i comandi non contano, e Sanzen.Core lo decide); prima della
/// colata il corpo alza il crogiolo e la vista ci va sopra (la posa della colata).</para>
/// <para>SNZ-284, il Laboratorio (MINIGIOCO_ALCHIMISTA §2-§8): «Prepara a mano», e la camera dal mortaio al calderone all'alambicco. Al mortaio
/// il cerchio dei battiti (l'anello, a cadenza fissa) col pestello a tempo; al calderone il termometro con la fascia dello stadio e il quadrante
/// della mescolata, che si fa in cerchio (<c>craft_stir</c>: il mouse, la levetta destra, W D S A in giro; lì il mouse e la levetta non girano lo
/// sguardo), col liquido del colore dello stadio che vedono anche gli altri (<see cref="IHandwork.ShowStage"/>); all'alambicco le gocce e la
/// linea della boccetta. L'esito dice anche le boccette.</para>
/// <para>SNZ-377 (la persona, 18/12): fra una postazione e l'altra il corpo cammina davvero (<see cref="StationWalk"/>: si gira verso la
/// strada, la percorre al passo rivolto dove va, e arrivato si gira verso il pezzo), con le braccia libere e lo sguardo avanti; la posa
/// della fase torna all'arrivo. Prima di cominciare, la schermata che spiega ogni fase del minigioco (<see cref="HandworkTutorial"/>: che
/// cosa fare, coi tasti della tastiera e del controller, e che cosa conta per la qualità), che si chiude con Lavora; «Non mostrare più»
/// (Interagisci) vale per la struttura, nelle impostazioni locali (<c>hiddenTutorials</c>). In alto al centro la barra degli step: le fasi,
/// quelle fatte, quella in corso, e la qualità fin qui (<see cref="HandworkPlay.Quality"/>).</para>
/// </summary>
public partial class HandworkScreen : Control
{
    /// <summary>La scena.</summary>
    public const string Scene = "res://scenes/ui/handwork_screen.tscn";

    private const string ErrorKeyPrefix = "error.";
    private const string StructureType = "structure";
    private static readonly StringName ActAction = "craft_act";
    private static readonly StringName StopAction = "menu_toggle";
    private static readonly StringName AcceptAction = "ui_accept";
    private static readonly StringName CancelAction = "ui_cancel";
    private static readonly StringName[] SignActions = ["craft_up", "craft_right", "craft_down", "craft_left"];
    private static readonly StringName StirAction = "craft_stir";
    private static readonly StringName HideAction = "interact";
    private static readonly StringName KeyCapType = "InviteKey";
    private static readonly StringName GaugeType = "HandworkGauge";
    private static readonly StringName PanelStyle = "panel";

    // Le righe di una fase nella spiegazione: il nome, che cosa fare, che cosa conta per la qualità.
    private static readonly StringName[] TutorialLooks = ["SubheaderLabel", "ValueLabel", "SmallLabel"];

    private readonly string[] _signGlyphs = new string[4];
    private readonly string[] _hitTexts = new string[3];
    private readonly List<HandworkPhaseReport> _rest = [];
    private IHandwork? _work;
    private HandworkRules? _rules;
    private ContentDb? _content;
    private CarriedItems? _carried;
    private PlayerController? _player;
    private ThirdPersonCamera? _camera;
    private Func<LevelPlace?>? _level;
    private HandworkPlay? _play;
    private HandworkBody? _body;
    private StructureId _structure;
    private RecipeId _recipe;
    private HandworkStep _step;
    private IReadOnlyList<RecipeItem>? _taken;
    private Vector3? _structureAt;
    private PlacedPiece?[] _stations = [];
    private HandworkTools? _tools;
    private StationWalk? _walk;
    private double _walked;
    private bool _arrived;
    private LookAround _around = new();
    private float _lookYaw;
    private float _lookPitch;
    private double _resultSeconds;
    private bool _isPouringShown;
    private float _sinceGesture = float.MaxValue;
    private HandworkPose? _bodyPose;
    private HandworkPose? _clipPose;
    private HandworkMoment _shownComing = HandworkMoment.None;
    private HandworkPiece _bodyPiece;
    private bool _bodyPouring;
    private string _actGlyph = string.Empty;
    private string _stopGlyph = string.Empty;
    private ControlDevice? _glyphDevice;
    private int _shownPhase = -1;
    private HandworkMoment _shownMoment = HandworkMoment.None;
    private int _shownDone = -1;
    private int _shownSign = -1;
    private bool _textsStale = true;
    private string _stirGlyph = string.Empty;
    private InputEvent[] _stirKeys = [];
    private (JoyAxis Axis, float Sign)[] _stirAxes = [];
    private int _padDevice;
    private Vector2 _stirMotion;
    private float? _stirHeading;
    private float? _stickHeading;
    private int _shownStage = -1;
    private bool _shownBottled;
    private int _shownSteps = -1;
    private int _shownStepAt = -1;
    private int _shownScores = -1;
    private StyleBoxFlat? _stepDone;
    private StyleBoxFlat? _stepNow;
    private StyleBoxFlat? _stepNext;

    private enum HandworkStep
    {
        Idle,
        Asking,
        Tutorial,
        Moving,
        Playing,
        Pouring,
        Finishing,
        Stopping,
        Result,
    }

    /// <summary>
    /// Quali pezzi d'arredo fanno ogni postazione, nell'ordine di <see cref="HandworkStation"/>: nomi separati da virgole, in ordine di
    /// preferenza; di un nome, la copia più vicina alla struttura.
    /// </summary>
    [Export]
    public string[] StationPieces { get; set; } = [];

    /// <summary>
    /// Dove sta chi lavora a ogni pezzo d'una postazione, nella misura del pezzo (in metri, prima del suo giro): il lato da cui il pezzo si
    /// lavora (SNZ-334).
    /// </summary>
    [Export]
    public Godot.Collections.Dictionary<string, Vector3> PieceStands { get; set; } = [];

    /// <summary>Dove guarda chi lavora a ogni pezzo d'una postazione, nella misura del pezzo: il punto che si lavora.</summary>
    [Export]
    public Godot.Collections.Dictionary<string, Vector3> PieceTargets { get; set; } = [];

    /// <summary>I pezzi della forgia, il cui fuoco segue il mantice (separati da virgole, in ordine di preferenza).</summary>
    [Export]
    public string ForgePieces { get; set; } = string.Empty;

    /// <summary>
    /// La strada fra due postazioni, attorno a ciò che ferma (SNZ-334): il lato delle celle, il raggio e l'altezza del corpo, e quanto attorno
    /// ai due punti si cerca, in metri (<see cref="WalkPathSize"/>). Celle di lato 0: la retta.
    /// </summary>
    [Export]
    public Vector4 PathSize { get; set; }

    /// <summary>Quanto lontano dalla struttura, in metri, si cerca il pezzo di una postazione: oltre, si lavora dove si è.</summary>
    [Export]
    public float StationReach { get; set; }

    /// <summary>Dove guarda la camera, in giù (gradi negativi), in ogni posa, nell'ordine di <see cref="HandworkPose"/> (ELENCO.md, SNZ-277).</summary>
    [Export]
    public float[] PosePitchDegrees { get; set; } = [];

    /// <summary>Quanto guarda a destra (gradi positivi) del corpo in ogni posa, nell'ordine di <see cref="HandworkPose"/>.</summary>
    [Export]
    public float[] PoseYawDegrees { get; set; } = [];

    /// <summary>
    /// Quanti gradi al secondo il corpo si gira, andando da una postazione all'altra (SNZ-377): verso la strada alla partenza e verso il pezzo
    /// all'arrivo. Cammina alla velocità di chi cammina (<c>player.moveSpeed</c>), che l'ospite controlla.
    /// </summary>
    [Export]
    public float TurnDegreesPerSecond { get; set; }

    /// <summary>Dove guarda la camera, in giù (gradi negativi), mentre si cammina fra le postazioni e si legge la spiegazione (SNZ-377).</summary>
    [Export]
    public float WalkPitchDegrees { get; set; }

    /// <summary>
    /// Guardarsi intorno mentre si lavora (SNZ-334, <see cref="LookAround"/>): quanti gradi a destra e a sinistra, in su e ancora in giù dallo
    /// sguardo della posa, e i gradi per pixel del mouse e al secondo della levetta.
    /// </summary>
    [Export]
    public float[] LookAroundDegrees { get; set; } = [];

    /// <summary>In quanti secondi, più o meno, lo sguardo arriva dove la posa lo vuole.</summary>
    [Export]
    public float LookSeconds { get; set; }

    /// <summary>I pezzi tondi, senza un davanti (SNZ-284: il mortaio, il calderone): ci si mette dal lato dell'edificio, non dal loro.</summary>
    [Export]
    public string FrontlessPieces { get; set; } = string.Empty;

    /// <summary>
    /// La mescolata (SNZ-284): quanti pixel di movimento del mouse fanno una direzione (X), di quanti gradi al più gira fra due direzioni perché
    /// sia un cerchio e non uno scatto (Y), e quanto va inclinata la levetta (Z).
    /// </summary>
    [Export]
    public Vector3 StirMouse { get; set; }

    /// <summary>Il lavoro a mano in corso, per le prove; <c>null</c> fuori dal lavoro.</summary>
    public HandworkPlay? Play => _play;

    /// <summary>Vero dal sì di chi decide fino alla chiusura dell'esito.</summary>
    public bool IsWorking => _step is not (HandworkStep.Idle or HandworkStep.Asking);

    /// <summary>Vero mentre si gioca una fase (non nel passaggio, non nell'attesa di una risposta).</summary>
    public bool IsPlaying => _step == HandworkStep.Playing;

    /// <summary>Vero mentre il corpo va alla postazione dopo.</summary>
    public bool IsMoving => _step == HandworkStep.Moving;

    /// <summary>Vero mentre il corpo cammina fra due postazioni (non mentre si gira sul posto o aspetta, SNZ-377).</summary>
    public bool IsWalking => _step == HandworkStep.Moving && _walk is { } walk && _walked > 0 && _walked < walk.ArrivedSeconds && walk.Length > 0f;

    /// <summary>Vero mentre si vede la spiegazione del minigioco, prima di cominciare (SNZ-377).</summary>
    public bool IsTutorialShown => _step == HandworkStep.Tutorial;

    /// <summary>Vero mentre si vede l'esito.</summary>
    public bool IsResultShown => _step == HandworkStep.Result;

    /// <summary>Vero mentre si chiede la conferma di «Smetti».</summary>
    public bool IsConfirming => ConfirmPanel.Visible;

    /// <summary>Gli attrezzi della Fucina che si muovono, mentre si lavora; <c>null</c> fuori dal lavoro.</summary>
    public HandworkTools? Tools => _tools;

    /// <summary>
    /// Dove si mette chi lavora alla postazione <paramref name="station"/> della struttura che sta in <paramref name="structure"/>, nel luogo
    /// <paramref name="level"/>, e il pezzo a cui lavora; <c>null</c> se il luogo non ha il pezzo (e si lavora dove si è).
    /// </summary>
    public (Vector3 At, float Yaw, PlacedPiece Piece)? StationAt(LevelPlace level, Vector3 structure, HandworkStation station)
    {
        ArgumentNullException.ThrowIfNull(level);
        var index = (int)station;
        return index < StationPieces.Length && HandworkStations.Piece(level, structure, StationPieces[index], StationReach) is { } piece
            ? Stand(level, piece)
            : null;
    }

    /// <summary>La strada a piedi fra due punti del luogo <paramref name="level"/>, come la fa chi lavora fra due postazioni.</summary>
    public Vector3[] PathBetween(LevelPlace level, Vector3 from, Vector3 to) => HandworkStations.Path(level, from, to, WalkSize);

    /// <summary>Gli attrezzi della postazione che si muovono per chi lavora alla struttura <paramref name="structure"/> vicino a <paramref name="near"/>,
    /// in un nodo col nome <paramref name="name"/>; <c>null</c> se il luogo non ha la struttura. Per chi guarda un altro che lavora (SNZ-334).</summary>
    public HandworkTools? TakeTools(StructureId structure, Vector3 near, string name)
    {
        if (_level?.Invoke() is not { } level || HandworkStations.StructureAt(level, structure, near) is not { } at)
        {
            return null;
        }

        var tools = HandworkTools.Attach(level, name);
        TakeStationsInto(tools, level, at, null);
        return tools;
    }

    /// <summary>Lo sguardo intorno di chi lavora, sopra quello della posa.</summary>
    public LookAround Around => _around;

    /// <summary>La struttura del lavoro.</summary>
    public StructureId Structure => _structure;

    public Label TitleLabel => GetNode<Label>("Top/Box/Head/Title");

    /// <summary>La qualità del lavoro fin qui, nella barra degli step (SNZ-377).</summary>
    public Label QualityLabel => GetNode<Label>("Top/Box/Head/Quality");

    /// <summary>I segmenti della barra degli step, uno per fase (SNZ-377).</summary>
    public HBoxContainer StepsBar => GetNode<HBoxContainer>("Top/Box/Steps");

    /// <summary>Lo stato di ogni segmento della barra: 2 fatto, 1 in corso, 0 da fare.</summary>
    public IReadOnlyList<int> StepStates => [.. StepsBar.GetChildren().OfType<Panel>().Select(step => step.GetThemeStylebox(PanelStyle) == _stepDone ? 2 : step.GetThemeStylebox(PanelStyle) == _stepNow ? 1 : 0)];

    /// <summary>La spiegazione del minigioco (SNZ-377).</summary>
    public PanelContainer TutorialPanel => GetNode<PanelContainer>("Tutorial");

    public Label TutorialTitle => GetNode<Label>("Tutorial/Box/Title");

    /// <summary>Le fasi spiegate: per ognuna il nome, i tasti (i riquadri come negli inviti), che cosa fare e che cosa conta per la qualità.</summary>
    public IReadOnlyList<(string Phase, IReadOnlyList<Label> Keys, string Do, string Quality)> TutorialRows => [.. TutorialPhases.GetChildren().OfType<VBoxContainer>()
        .Select(row => (row.GetChild<Label>(0).Text, (IReadOnlyList<Label>)[.. row.GetChild(1).GetNode("Keys").GetChildren().OfType<Label>().Where(key => key.Visible)],
            row.GetChild(1).GetChild<Label>(1).Text, row.GetChild<Label>(2).Text))];

    /// <summary>Il riquadro del tasto che comincia, e quello che spunta «Non mostrare più».</summary>
    public Label TutorialStartKey => GetNode<Label>("Tutorial/Box/Foot/StartKey");

    public Label TutorialHideKey => GetNode<Label>("Tutorial/Box/Foot/HideKey");

    /// <summary>«Non mostrare più», per la struttura.</summary>
    public CheckBox TutorialHide => GetNode<CheckBox>("Tutorial/Box/Foot/Hide");

    /// <summary>«Lavora Comincia», col simbolo del tasto.</summary>
    public Label TutorialStart => GetNode<Label>("Tutorial/Box/Foot/Start");

    private GridContainer TutorialPhases => GetNode<GridContainer>("Tutorial/Box/Phases");

    public HandworkGauge Gauge => GetNode<HandworkGauge>("Side/Box/Gauge");

    /// <summary>Il segno da premere, col simbolo del dispositivo, sopra la barra della sequenza.</summary>
    public Label SignLabel => GetNode<Label>("Side/Box/Gauge/Sign");

    /// <summary>Che cosa fare adesso, col simbolo del tasto.</summary>
    public Label HintLabel => GetNode<Label>("Side/Box/Hint");

    /// <summary>Com'è andato l'ultimo gesto: «Perfetto!», «Buono», «Fuori».</summary>
    public Label HitLabel => GetNode<Label>("Side/Box/Hit");

    /// <summary>«Esc Smetti», col simbolo del tasto.</summary>
    public Label StopLabel => GetNode<Label>("Stop/Text");

    /// <summary>L'avviso di che cosa viene (SNZ-338): andando alla postazione, all'inizio di ogni fase e prima della colata.</summary>
    public PanelContainer NoticePanel => GetNode<PanelContainer>("Notice");

    /// <summary>Il testo dell'avviso, col simbolo del tasto.</summary>
    public Label NoticeLabel => GetNode<Label>("Notice/Text");

    public PanelContainer ConfirmPanel => GetNode<PanelContainer>("Confirm");

    public Label ConfirmLabel => GetNode<Label>("Confirm/Box/Text");

    public Button StopButton => GetNode<Button>("Confirm/Box/Buttons/Yes");

    public Button KeepButton => GetNode<Button>("Confirm/Box/Buttons/No");

    public PanelContainer ResultPanel => GetNode<PanelContainer>("Result");

    /// <summary>L'esito: il prodotto e il grado.</summary>
    public Label ResultTitle => GetNode<Label>("Result/Box/Title");

    /// <summary>Le righe dell'esito: la statistica, il punteggio, i materiali risparmiati, l'esperienza, il deposito.</summary>
    public IReadOnlyList<Label> ResultLines => [.. ResultBox.GetChildren().OfType<Label>().Where(label => label.Name != "Title" && label.Name != "Close" && label.Visible)];

    public Label ResultClose => GetNode<Label>("Result/Box/Close");

    private VBoxContainer ResultBox => GetNode<VBoxContainer>("Result/Box");

    private Control Side => GetNode<Control>("Side");

    private Control Top => GetNode<Control>("Top");

    private Control StopHint => GetNode<Control>("Stop");

    /// <summary>Il no di chi decide all'inizio del lavoro: lo mostra la schermata della lavorazione.</summary>
    public event Action<string>? Refused;

    /// <summary>Chi decide ha detto sì: il lavoro comincia, e la schermata della lavorazione si chiude.</summary>
    public event Action? Entered;

    /// <summary>Il lavoro è finito e l'esito chiuso: si torna a giocare.</summary>
    public event Action? Ended;

    /// <summary>Chi decide il lavoro, le sue regole, i registri, ciò che il personaggio ha addosso, il suo corpo e la sua camera, e il luogo in cui è.</summary>
    public void Setup(IHandwork work, HandworkRules rules, ContentDb content, CarriedItems carried, PlayerController player, ThirdPersonCamera camera, Func<LevelPlace?> level)
    {
        if (_work is not null)
        {
            _work.HandworkAnswered -= OnAnswered;
            _work.WorkChanged -= OnWorkChanged;
        }

        _work = work ?? throw new ArgumentNullException(nameof(work));
        _rules = rules ?? throw new ArgumentNullException(nameof(rules));
        _content = content ?? throw new ArgumentNullException(nameof(content));
        _carried = carried ?? throw new ArgumentNullException(nameof(carried));
        _player = player ?? throw new ArgumentNullException(nameof(player));
        _camera = camera ?? throw new ArgumentNullException(nameof(camera));
        _level = level ?? throw new ArgumentNullException(nameof(level));
        _work.HandworkAnswered += OnAnswered;
        _work.WorkChanged += OnWorkChanged;
        Gauge.Setup(rules.Parameters.Handwork);
    }

    public override void _EnterTree() => Localization.LanguageChanged += OnLanguageChanged;

    public override void _ExitTree()
    {
        Localization.LanguageChanged -= OnLanguageChanged;
        if (_work is not null)
        {
            _work.HandworkAnswered -= OnAnswered;
            _work.WorkChanged -= OnWorkChanged;
        }

        if (IsWorking)
        {
            Leave();
        }
    }

    public override void _Ready()
    {
        Visible = false;
        FocusMode = FocusModeEnum.All;
        StopButton.Pressed += ConfirmStop;
        KeepButton.Pressed += KeepWorking;
        // I comandi della mescolata, nell'ordine del giro: i quattro tasti (W D S A) e i quattro versi della levetta (su, destra, giù, sinistra).
        var stir = InputMap.HasAction(StirAction) ? InputMap.ActionGetEvents(StirAction) : [];
        _stirKeys = [.. stir.Where(one => one is InputEventKey)];
        _stirAxes = [.. stir.OfType<InputEventJoypadMotion>().Select(one => (one.Axis, Mathf.Sign(one.AxisValue)))];
        float Degrees(int index) => index < LookAroundDegrees.Length ? LookAroundDegrees[index] : 0f;
        _around = new LookAround { YawDegrees = Degrees(0), UpDegrees = Degrees(1), DownDegrees = Degrees(2), MouseDegreesPerPixel = Degrees(3), StickDegreesPerSecond = Degrees(4) };
        SetProcess(false);
    }

    /// <summary>Chiede a chi decide di lavorare a mano la ricetta <paramref name="recipe"/> alla struttura <paramref name="structure"/>.</summary>
    public void Ask(StructureId structure, RecipeId recipe)
    {
        if (_work is null || _step != HandworkStep.Idle)
        {
            return;
        }

        (_structure, _recipe, _step) = (structure, recipe, HandworkStep.Asking);
        _work.StartHandwork(recipe);
    }

    /// <summary>
    /// Per le prove dell'interfaccia e le catture (SNZ-276): la schermata ferma nella fase <paramref name="phase"/> della ricetta
    /// <paramref name="recipe"/>, <paramref name="seconds"/> secondi dopo la fine del suo avviso, con <paramref name="presses"/> pressioni di
    /// Lavora all'inizio; le fasi prima sono lasciate scadere. Con <paramref name="seconds"/> negativo, quei secondi (in valore) dall'inizio
    /// dell'avviso (SNZ-338: l'avviso stesso, o quello della colata dopo il mantice). Niente va a chi decide, e il corpo e la camera restano
    /// come sono.
    /// </summary>
    public void ShowSample(RecipeId recipe, int phase, double seconds, int presses) => ShowSample(recipe, phase, seconds, presses, false);

    /// <summary>
    /// Per le catture del Laboratorio (SNZ-284): come sopra, e con <paramref name="wellPlayed"/> i secondi passano come li gioca chi gioca
    /// bene, a passi di un ventesimo: Lavora a ogni battito, il fuoco e la mescolata nella fascia, i tagli sulle gocce, la boccetta tenuta.
    /// </summary>
    public void ShowSample(RecipeId recipe, int phase, double seconds, int presses, bool wellPlayed)
    {
        _recipe = recipe;
        _structure = _content!.Recipes.Get(recipe).StructureId;
        _play = new HandworkPlay(_rules!, _content.Recipes.Get(recipe), 1);
        while (_play.PhaseIndex < phase && _play.State != HandworkPlayState.Done)
        {
            _play.Begin();
            for (var step = 0; step < 600 && _play.State == HandworkPlayState.Playing; step++)
            {
                _play.Advance(0.1);
            }

            _play.Next();
        }

        _play.Begin();
        _play.Advance(seconds < 0 ? 0 : _rules!.Parameters.Handwork.NoticeSeconds);
        for (var press = 0; press < presses; press++)
        {
            _play.Press();
            _play.Release();
        }

        if (wellPlayed)
        {
            PlayWell(Math.Abs(seconds));
        }
        else
        {
            _play.Advance(Math.Abs(seconds));
        }

        (_shownPhase, _shownMoment, _shownDone, _shownSign, _shownComing, _textsStale) = (-1, HandworkMoment.None, -1, -1, HandworkMoment.None, true);
        _step = HandworkStep.Playing;
        ResultPanel.Visible = false;
        ConfirmPanel.Visible = false;
        (Side.Visible, Top.Visible, StopHint.Visible, Visible) = (true, true, true, true);
        GrabFocus();
        Refresh();
    }

    // Per le catture: chi gioca bene, a passi di un ventesimo di secondo.
    private void PlayWell(double seconds)
    {
        var play = _play!;
        var numbers = _rules!.Parameters.Handwork;
        const double step = 0.05;
        for (var at = 0.0; at < seconds; at += step)
        {
            switch (play.Moment)
            {
                case HandworkMoment.Beat when play.BeatLeft * numbers.Grind.BeatSeconds <= step:
                    play.Press();
                    play.Release();
                    break;
                case HandworkMoment.Brew:
                    play.Stir((play.StirBand[0] + play.StirBand[1]) / 2 * step);
                    break;
                case HandworkMoment.Drip when (!play.IsBottled && play.Drops == DistillDrops.Heart) || (play.IsBottled && play.Drops == DistillDrops.Tail):
                    play.Press();
                    play.Release();
                    break;
                case HandworkMoment.Fill when !play.IsHolding:
                    play.Press();
                    break;
            }

            play.Advance(step);
        }
    }

    /// <summary>
    /// Per le prove dell'interfaccia e le catture: l'esito di un lavoro finito di grado <paramref name="grade"/>, con
    /// <paramref name="extraProducts"/> prodotti in più (le boccette, SNZ-284).
    /// </summary>
    public void ShowSampleResult(ItemGrade grade, int score, int experience, int extraProducts = 0)
    {
        var recipe = _content!.Recipes.Get(_recipe);
        _taken = [.. recipe.Ingredients.Select(item => item with { Quantity = Math.Max(0, item.Quantity - 1) })];
        ShowResult(new HandworkReply(HandworkReplyStep.Finish, null, false, 0, grade, score, experience, _taken, extraProducts));
    }

    /// <summary>Per le prove dell'interfaccia: la conferma di «Smetti» aperta.</summary>
    public void ShowSampleStop()
    {
        _step = HandworkStep.Playing;
        AskStop();
    }

    /// <summary>Chiude quello che le prove hanno mostrato, senza toccare il corpo né la camera.</summary>
    public void HideSample()
    {
        (_step, _play, _taken) = (HandworkStep.Idle, null, null);
        ResultPanel.Visible = false;
        ConfirmPanel.Visible = false;
        Visible = false;
    }

    /// <summary>«Smetti»: chiede la conferma, come Esc o Start.</summary>
    public void AskStop()
    {
        if (_step is HandworkStep.Tutorial or HandworkStep.Moving or HandworkStep.Playing or HandworkStep.Pouring or HandworkStep.Finishing && !ConfirmPanel.Visible)
        {
            ConfirmLabel.Text = TrOfWork(_taken is null ? "handwork.stop.before" : "handwork.stop.after");
            StopButton.Text = Tr("handwork.stop.yes");
            KeepButton.Text = Tr("handwork.stop.no");
            ConfirmPanel.Visible = true;
            KeepButton.GrabFocus();
        }
    }

    public override void _Input(InputEvent @event)
    {
        if (!Visible || _play is null || @event.IsEcho())
        {
            return;
        }

        // Il mouse che si muove gira lo sguardo; al calderone mescola (SNZ-284). Con la conferma aperta è del puntatore.
        if (@event is InputEventMouseMotion motion)
        {
            if (!ConfirmPanel.Visible && _step == HandworkStep.Playing && _play.Moment == HandworkMoment.Brew)
            {
                StirWithMouse(motion.ScreenRelative);
                GetViewport().SetInputAsHandled();
            }
            else if (!ConfirmPanel.Visible && _step != HandworkStep.Result && _around.Input(@event))
            {
                GetViewport().SetInputAsHandled();
            }

            return;
        }

        if (@event is InputEventJoypadButton or InputEventJoypadMotion)
        {
            _player?.Devices.GamepadUsed();
            _padDevice = @event.Device;
        }
        else if (@event is InputEventKey or InputEventMouseButton)
        {
            _player?.Devices.KeyboardMouseUsed();
        }

        if (ConfirmPanel.Visible)
        {
            // La conferma si sceglie coi pulsanti; Esc, Start e Indietro dicono «Continua».
            if (@event.IsActionPressed(StopAction) || @event.IsActionPressed(CancelAction))
            {
                GetViewport().SetInputAsHandled();
                KeepWorking();
            }

            return;
        }

        GetViewport().SetInputAsHandled();
        if (_step == HandworkStep.Result)
        {
            if (_resultSeconds >= _rules!.Parameters.Handwork.ResultSeconds
                && (@event.IsActionPressed(ActAction) || @event.IsActionPressed(AcceptAction) || @event.IsActionPressed(StopAction) || @event.IsActionPressed(CancelAction)))
            {
                Leave();
            }

            return;
        }

        if (@event.IsActionPressed(StopAction))
        {
            AskStop();
        }
        else if (_step == HandworkStep.Tutorial)
        {
            // La spiegazione: Lavora (o Conferma) comincia, Interagisci spunta «Non mostrare più».
            if (@event.IsActionPressed(ActAction) || @event.IsActionPressed(AcceptAction))
            {
                CloseTutorial();
            }
            else if (@event.IsActionPressed(HideAction))
            {
                TutorialHide.ButtonPressed = !TutorialHide.ButtonPressed;
            }
        }
        else if (@event.IsActionPressed(ActAction))
        {
            _play.Press();
        }
        else if (@event.IsActionReleased(ActAction))
        {
            _play.Release();
        }
        else if (@event is InputEventKey && @event.IsActionPressed(StirAction) && _step == HandworkStep.Playing && _play.Moment == HandworkMoment.Brew)
        {
            for (var key = 0; key < _stirKeys.Length; key++)
            {
                if (_stirKeys[key].IsMatch(@event))
                {
                    _play.StirKey(key % 4);
                    break;
                }
            }
        }
        else
        {
            for (var sign = 0; sign < SignActions.Length; sign++)
            {
                if (@event.IsActionPressed(SignActions[sign]))
                {
                    _play.PressSign((SequenceSign)sign);
                    break;
                }
            }
        }
    }

    public override void _Process(double delta)
    {
        if (_play is null || _player is null || _camera is null)
        {
            return;
        }

        var seconds = (float)delta;
        if (_step == HandworkStep.Moving)
        {
            Walk(seconds);
        }
        else if (_step == HandworkStep.Playing && !ConfirmPanel.Visible)
        {
            StirWithStick();
            _play.Advance(delta);
            ShowLaboratory();
            // La posa cambia anche dentro una fase (SNZ-338: finito il mantice, il crogiolo si alza e la vista ci va sopra).
            if (_play.Pose != _clipPose && _play.State == HandworkPlayState.Playing)
            {
                PlayPose(_play.Pose);
            }

            ShowGestures();
            if (_play.State == HandworkPlayState.Over)
            {
                PhaseOver();
            }
        }
        else if (_step == HandworkStep.Result)
        {
            _resultSeconds += delta;
        }

        Look(seconds);
        if (_tools is not null && IsInstanceValid(_tools))
        {
            // SNZ-377: la mola gira solo dopo un gesto del giocatore, come la vede chi guarda.
            _sinceGesture += (float)seconds;
            _tools.Work(_play.Pose, _step == HandworkStep.Playing && _sinceGesture < _tools.WatchSeconds, (float)_play.Heat, seconds);
        }

        Refresh();
    }

    // ---------------------------------------------------------------- il giro

    private void OnAnswered(HandworkReply reply)
    {
        switch (reply.Step)
        {
            case HandworkReplyStep.Start when _step == HandworkStep.Asking:
                if (reply.Refusal is { } refused)
                {
                    _step = HandworkStep.Idle;
                    Refused?.Invoke(refused);
                }
                else
                {
                    Enter(reply.Seed);
                }

                break;
            case HandworkReplyStep.Pour when _step == HandworkStep.Pouring:
                if (reply.Refusal is { } notPoured)
                {
                    Fail(notPoured, reply.IsOpen);
                    break;
                }

                _taken = reply.Taken;
                _play!.Next();
                StartMoving();
                break;
            case HandworkReplyStep.Finish when _step == HandworkStep.Finishing:
                if (reply.Refusal is { } notFinished)
                {
                    Fail(notFinished, reply.IsOpen);
                    break;
                }

                ShowResult(reply);
                break;
            case HandworkReplyStep.Abort when _step == HandworkStep.Stopping:
                ShowStopped(reply);
                break;
        }
    }

    // Chi decide ha chiuso il lavoro mentre si giocava (è uscito, la partita si è chiusa): si smette senza esito.
    private void OnWorkChanged(StructureId structure)
    {
        if (structure == _structure && _step is HandworkStep.Tutorial or HandworkStep.Moving or HandworkStep.Playing && _work?.WorkAt(structure) is not { IsOwn: true })
        {
            ShowMessage(Tr("handwork.ended"));
        }
    }

    private void Enter(long seed)
    {
        var recipe = _content!.Recipes.Get(_recipe);
        _play = new HandworkPlay(_rules!, recipe, seed);
        _rest.Clear();
        _taken = null;
        var player = _player!;
        _structureAt = _level?.Invoke() is { } level ? HandworkStations.StructureAt(level, _structure, player.GlobalPosition) : null;
        TakeStations();
        _body = HandworkBody.Attach(player.GetNode<Node3D>("Body"));
        _body.Prepare(recipe.Product.ItemId);
        (_lookYaw, _lookPitch) = (_camera!.LookYaw, _camera.LookPitch);
        _camera.IsAtWork = true;
        (_shownPhase, _shownMoment, _shownDone, _shownSign, _shownComing, _textsStale) = (-1, HandworkMoment.None, -1, -1, HandworkMoment.None, true);
        (_shownStage, _stirHeading, _stickHeading, _stirMotion) = (-1, null, null, Vector2.Zero);
        if (recipe.Handwork?.Bottles == true)
        {
            ShowLiquid(0);
        }

        ResultPanel.Visible = false;
        ConfirmPanel.Visible = false;
        Side.Visible = true;
        Top.Visible = true;
        StopHint.Visible = true;
        Visible = true;
        BuildSteps(recipe.Handwork!.Phases.Count);
        // Il corpo resta dov'è finché non si parte (SNZ-377: mentre si legge la spiegazione non cammina).
        player.WorkPose = (player.GlobalPosition, player.Rotation.Y);
        Entered?.Invoke();
        GrabFocus();
        SetProcess(true);
        if (HandworkTutorialSettings.Hides(_structure.Value))
        {
            StartMoving();
        }
        else
        {
            ShowTutorial(recipe);
        }
    }

    // ---------------------------------------------------------------- la spiegazione (SNZ-377)

    private void ShowTutorial(RecipeDef recipe)
    {
        _step = HandworkStep.Tutorial;
        (Side.Visible, NoticePanel.Visible) = (false, false);
        foreach (var old in TutorialPhases.GetChildren())
        {
            TutorialPhases.RemoveChild(old);
            old.QueueFree();
        }

        foreach (var phase in HandworkTutorial.PhasesOf(recipe, _content!.Recipes.All))
        {
            // Il nome della fase; i tasti come negli inviti del gioco (il riquadro col simbolo del tasto della periferica in uso) e che cosa
            // fare; che cosa conta per la qualità.
            var row = new VBoxContainer { Name = HandworkTutorial.KindOf(phase), SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore };
            row.AddThemeConstantOverride("separation", 4);
            row.AddChild(new Label { ThemeTypeVariation = TutorialLooks[0], AutoTranslateMode = AutoTranslateModeEnum.Disabled });
            var line = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
            line.AddThemeConstantOverride("separation", 10);
            var keys = new HBoxContainer { Name = "Keys", MouseFilter = MouseFilterEnum.Ignore };
            keys.AddThemeConstantOverride("separation", 6);
            line.AddChild(keys);
            line.AddChild(new Label
            {
                ThemeTypeVariation = TutorialLooks[1],
                AutowrapMode = TextServer.AutowrapMode.WordSmart,
                AutoTranslateMode = AutoTranslateModeEnum.Disabled,
                SizeFlagsHorizontal = SizeFlags.ExpandFill,
                VerticalAlignment = VerticalAlignment.Center,
            });
            row.AddChild(line);
            row.AddChild(new Label { ThemeTypeVariation = TutorialLooks[2], AutowrapMode = TextServer.AutowrapMode.WordSmart, AutoTranslateMode = AutoTranslateModeEnum.Disabled });
            TutorialPhases.AddChild(row);
        }

        TutorialHide.ButtonPressed = false;
        FillTutorial();
        TutorialPanel.Visible = true;
    }

    // I testi della spiegazione, coi tasti della periferica in uso come negli inviti del gioco: rifatti se cambia la lingua o la periferica.
    private void FillTutorial()
    {
        UpdateGlyphs();
        var recipe = _content!.Recipes.Get(_recipe);
        TutorialTitle.Text = Fill("handwork.tutorial.title", ("structure", Tr(ContentTextKeys.NameKey(StructureType, _structure.Value))));
        var phases = HandworkTutorial.PhasesOf(recipe, _content.Recipes.All);
        var device = _glyphDevice ?? ControlDevice.KeyboardMouse;
        var rows = TutorialPhases.GetChildren().OfType<VBoxContainer>().ToList();
        for (var index = 0; index < rows.Count && index < phases.Count; index++)
        {
            var kind = HandworkTutorial.KindOf(phases[index]);
            rows[index].GetChild<Label>(0).Text = Tr(PhaseKey(phases[index]));
            var line = rows[index].GetChild<HBoxContainer>(1);
            string[] keys = phases[index] switch
            {
                BrewPhaseDef => [Tr(device == ControlDevice.Gamepad ? "handwork.tutorial.stir.gamepad" : "handwork.tutorial.stir.keyboard")],
                SequencePhaseDef => _signGlyphs,
                _ => [_actGlyph],
            };
            ShowKeys(line.GetNode<HBoxContainer>("Keys"), keys);
            line.GetChild<Label>(1).Text = Tr($"handwork.tutorial.do.{kind}");
            rows[index].GetChild<Label>(2).Text = Fill("handwork.tutorial.quality", ("text", Tr($"handwork.tutorial.quality.{kind}")));
        }

        TutorialStartKey.Text = _actGlyph;
        TutorialStart.Text = Tr("handwork.tutorial.start");
        TutorialHideKey.Text = Glyph(HideAction, device);
        TutorialHide.Text = Tr("handwork.tutorial.hide");
    }

    // I riquadri dei tasti, quanti ne servono, ognuno col suo simbolo.
    private static void ShowKeys(HBoxContainer box, IReadOnlyList<string> keys)
    {
        while (box.GetChildCount() < keys.Count)
        {
            box.AddChild(new Label { ThemeTypeVariation = KeyCapType, AutoTranslateMode = AutoTranslateModeEnum.Disabled, VerticalAlignment = VerticalAlignment.Center });
        }

        for (var index = 0; index < box.GetChildCount(); index++)
        {
            var key = box.GetChild<Label>(index);
            key.Visible = index < keys.Count;
            key.Text = index < keys.Count ? keys[index] : string.Empty;
        }
    }

    private void CloseTutorial()
    {
        if (TutorialHide.ButtonPressed)
        {
            HandworkTutorialSettings.Set(_structure.Value, true);
        }

        TutorialPanel.Visible = false;
        Side.Visible = true;
        _textsStale = true;
        StartMoving();
    }

    // Verso la postazione della fase che viene, a piedi (SNZ-377): dura almeno stepSeconds, e di più se la strada è lunga.
    private void StartMoving()
    {
        var play = _play!;
        var player = _player!;
        var station = (int)play.Station;
        var (from, fromYaw) = player.WorkPose ?? (player.GlobalPosition, player.Rotation.Y);
        var (to, toYaw) = _level?.Invoke() is { } level && station < _stations.Length && _stations[station] is { } piece && Stand(level, piece) is { } found
            ? (found.At, found.Yaw)
            : (from, fromYaw);
        var path = _level?.Invoke() is { } place ? HandworkStations.Path(place, from, to, WalkSize) : [from, to];
        var points = new System.Numerics.Vector3[path.Length];
        for (var point = 0; point < path.Length; point++)
        {
            points[point] = new System.Numerics.Vector3(path[point].X, path[point].Y, path[point].Z);
        }

        var speed = player.Parameters?.MoveSpeed ?? 1f;
        _walk = new StationWalk(points, fromYaw, toYaw, Mathf.Max(0.1f, speed), Mathf.DegToRad(Mathf.Max(1f, TurnDegreesPerSecond)), _rules!.Parameters.Handwork.StepSeconds);
        _walked = 0;
        _step = HandworkStep.Moving;
        _isPouringShown = false;
        // La vista torna sul pezzo, dolce: lo scarto passa nello sguardo, che poi va dove la posa lo vuole.
        (_lookYaw, _lookPitch) = (_lookYaw - _around.Yaw, _lookPitch + _around.Pitch);
        _around.Reset();
        // Chi cammina ha le braccia libere, con gli attrezzi della fase in mano; la posa torna all'arrivo.
        _arrived = _walk.Length <= 0f || _walk.ArrivedSeconds <= 0;
        if (_arrived)
        {
            PlayPose(play.Pose);
        }
        else
        {
            _clipPose = null;
            player.Animator.StopForge();
            ShowBody(play.Pose, play.Piece, false);
        }

        player.WorkPose = (from, fromYaw);
    }

    // I pezzi delle postazioni, una volta all'inizio: le loro parti che si muovono prendono il posto delle copie del luogo, e il fuoco della
    // forgia segue il mantice.
    private void TakeStations()
    {
        _tools?.Release();
        _tools = null;
        _stations = new PlacedPiece?[StationPieces.Length];
        if (_level?.Invoke() is not { } level || _structureAt is not { } structure)
        {
            return;
        }

        _tools = HandworkTools.Attach(level);
        TakeStationsInto(_tools, level, structure, _stations);
    }

    private void TakeStationsInto(HandworkTools tools, LevelPlace level, Vector3 structure, PlacedPiece?[]? stations)
    {
        for (var station = 0; station < StationPieces.Length; station++)
        {
            var found = HandworkStations.Piece(level, structure, StationPieces[station], StationReach);
            if (stations is not null)
            {
                stations[station] = found;
            }

            if (found is { } piece)
            {
                tools.Take(level, piece);
            }
        }

        if (HandworkStations.Piece(level, structure, ForgePieces, StationReach) is { } forge && level.SceneOf(forge) is { } fire)
        {
            tools.TakeFire(fire);
        }
    }

    private WalkPathSize WalkSize => new(PathSize.X, PathSize.Y, PathSize.Z, PathSize.W);

    private (Vector3 At, float Yaw, PlacedPiece Piece)? Stand(LevelPlace level, PlacedPiece piece)
    {
        var name = piece.Piece.Id.Value;
        if (!PieceStands.TryGetValue(name, out var stand) || !PieceTargets.TryGetValue(name, out var target))
        {
            return null;
        }

        var frontless = FrontlessPieces.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Contains(name);
        var (at, yaw) = HandworkStations.Station(level, piece, stand, target, frontless);
        return (at, yaw, piece);
    }

    // Il passo verso la postazione: dove sta il corpo e com'è girato li dice StationWalk; arrivato, la posa della fase, poi si gioca.
    private void Walk(float seconds)
    {
        var walk = _walk!;
        _walked += seconds;
        var (at, yaw) = walk.At(_walked);
        _player!.WorkPose = (new Vector3(at.X, at.Y, at.Z), yaw);
        if (!_arrived && _walked >= walk.ArrivedSeconds)
        {
            _arrived = true;
            PlayPose(_play!.Pose);
        }

        if (_walked >= walk.Seconds)
        {
            _play!.Begin();
            _step = HandworkStep.Playing;
        }
    }

    // Lo sguardo va dolce dove la posa lo vuole, dal corpo.
    private void Look(float seconds)
    {
        var pose = (int)_play!.Pose;
        var body = _player!.WorkPose?.Yaw ?? _player.Rotation.Y;
        // Mentre si cammina, e mentre si legge la spiegazione, si guarda avanti (SNZ-377).
        var ahead = _step == HandworkStep.Tutorial || (_step == HandworkStep.Moving && !_arrived);
        var yaw = body - (ahead ? 0f : Mathf.DegToRad(pose < PoseYawDegrees.Length ? PoseYawDegrees[pose] : 0f));
        var pitch = Mathf.DegToRad(ahead ? WalkPitchDegrees : pose < PosePitchDegrees.Length ? PosePitchDegrees[pose] : 0f);
        var share = LookSeconds > 0f ? 1f - Mathf.Exp(-seconds / LookSeconds) : 1f;
        _lookYaw = Mathf.LerpAngle(_lookYaw, yaw, share);
        _lookPitch = Mathf.Lerp(_lookPitch, pitch, share);
        // Al calderone la levetta destra mescola: lo sguardo resta.
        if (!ConfirmPanel.Visible && _step != HandworkStep.Result && _play!.Moment != HandworkMoment.Brew)
        {
            _around.Stick(seconds);
        }

        // Lo scarto di chi si guarda intorno va subito, senza la dolcezza della posa: a destra è meno yaw.
        _camera!.SetWorkLook(_lookYaw - _around.Yaw, _lookPitch + _around.Pitch);
    }

    // ---------------------------------------------------------------- il Laboratorio (SNZ-284)

    // Il mouse in cerchio: la direzione in cui va, ogni StirMouse.X pixel, e i giri fra una direzione e l'altra.
    private void StirWithMouse(Vector2 moved)
    {
        _stirMotion += moved;
        if (_stirMotion.Length() < Mathf.Max(1f, StirMouse.X))
        {
            return;
        }

        var heading = _stirMotion.Angle();
        _stirMotion = Vector2.Zero;
        if (_stirHeading is { } last)
        {
            _play!.Stir(StirTurns.Between(last, heading, Mathf.DegToRad(StirMouse.Y)));
        }

        _stirHeading = heading;
    }

    // La levetta destra: dove punta, se è inclinata abbastanza, e i giri da dove puntava prima.
    private void StirWithStick()
    {
        if (_play!.Moment != HandworkMoment.Brew || _stirAxes.Length < 4)
        {
            _stickHeading = null;
            return;
        }

        var stick = Vector2.Zero;
        for (var way = 0; way < 4; way++)
        {
            var (axis, sign) = _stirAxes[way];
            var strength = Mathf.Max(0f, Input.GetJoyAxis(_padDevice, axis) * sign);
            stick += way switch
            {
                0 => new Vector2(0f, -strength),
                1 => new Vector2(strength, 0f),
                2 => new Vector2(0f, strength),
                _ => new Vector2(-strength, 0f),
            };
        }

        if (stick.Length() < StirMouse.Z)
        {
            _stickHeading = null;
            return;
        }

        var heading = stick.Angle();
        if (_stickHeading is { } last)
        {
            _play.Stir(StirTurns.Between(last, heading, Mathf.DegToRad(StirMouse.Y)));
        }

        _stickHeading = heading;
    }

    // Le postazioni del Laboratorio dopo il passo: lo stadio del calderone (a chi guarda e nel colore del liquido), il pestello a tempo coi
    // battiti, le erbe, le bolle, le gocce e la boccetta in mano.
    private void ShowLaboratory()
    {
        var play = _play!;
        var phase = play.Phase;
        if (phase is BrewPhaseDef && play.State == HandworkPlayState.Playing && play.Moment == HandworkMoment.Brew && play.Stage != _shownStage)
        {
            _shownStage = play.Stage;
            _work?.ShowStage(_shownStage);
            ShowLiquid(_shownStage);
        }

        if (_tools is { } tools && IsInstanceValid(tools))
        {
            tools.Herbs(phase is GrindPhaseDef && play.Moment != HandworkMoment.Tip ? play.HerbStage : -1);
            var brewing = phase is BrewPhaseDef && play.Moment == HandworkMoment.Brew;
            tools.Brew(brewing, brewing && play.StirRate > 0.1, brewing ? play.HeatState switch
            {
                BellowsHeat.Cold => 0,
                BellowsHeat.Right => 1,
                _ => 2,
            } : 0);
            tools.Drip(phase is DistillPhaseDef ? play.Drops : DistillDrops.None);
        }

        if (phase is DistillPhaseDef)
        {
            _body?.Bottle(play.State == HandworkPlayState.Over ? 2 : play.Moment == HandworkMoment.Fill && play.IsHolding ? 1 : 0);
        }
    }

    // Il colore del liquido allo stadio dato, nel calderone e nella boccetta: quello della pozione o dei parametri, come lo manda chi decide.
    private void ShowLiquid(int stage)
    {
        var product = _content!.Recipes.Get(_recipe).Product.ItemId;
        var color = _rules!.BrewColorOf(_content.Items.TryGet(product, out var item) ? item : null, stage);
        _tools?.Liquid(color);
        _body?.Liquid(color);
    }

    private void PhaseOver()
    {
        var play = _play!;
        var report = play.Report!;
        _body?.Mould(false, 0f);
        if (play.Pose == HandworkPose.Quench)
        {
            _player!.Animator.PlayForge(CharacterMotion.ForgeQuenchLift);
            _body?.Steam(false);
        }

        if (play.PhaseIndex == 0)
        {
            _step = HandworkStep.Pouring;
            _work!.Pour(report);
            return;
        }

        _rest.Add(report);
        if (play.PhaseIndex == play.PhaseCount - 1)
        {
            _step = HandworkStep.Finishing;
            _work!.FinishHandwork([.. _rest]);
            return;
        }

        play.Next();
        StartMoving();
    }

    // I gesti di questo PC: la posa del corpo, gli effetti, e a chi guarda.
    private void ShowGestures()
    {
        var play = _play!;
        while (play.TryTakeGesture(out var gesture, out var hit))
        {
            _sinceGesture = 0f;
            _work!.ShowGesture(gesture, hit);
            if (gesture == HandworkGesture.Bellows)
            {
                _tools?.Pump();
            }
            else if (gesture == HandworkGesture.Dip)
            {
                _tools?.Dip();
            }

            HandworkLook.Gesture(_player!.Animator, _body, gesture, hit, play.Pose);
        }

        if (play.Moment == HandworkMoment.Pour && play.IsHolding && !_isPouringShown)
        {
            _isPouringShown = true;
            _player!.Animator.PlayForge(CharacterMotion.ForgePour);
        }

        // SNZ-284: la boccetta va sotto il becco mentre si riempie.
        if (play.Moment == HandworkMoment.Fill && play.IsHolding && !_isPouringShown)
        {
            _isPouringShown = true;
            _player!.Animator.PlayForge(CharacterMotion.AlchDistillPlace);
        }

        ShowBody(play.Pose, play.Piece, play.Moment == HandworkMoment.Pour && play.IsHolding);

        // SNZ-377: dove si versa, lo stampo acceso sotto il becco, col metallo che sale verso la tacca (1 al centro della colata perfetta).
        var perfect = _rules!.Parameters.Handwork.Smelt.PourPerfect;
        _body?.Mould(play.Pose == HandworkPose.Pour && _step == HandworkStep.Playing, (float)(play.PourLevel / ((perfect[0] + perfect[1]) / 2)));
    }

    // Gli attrezzi in mano cambiano solo quando cambia la posa, il pezzo o la colata.
    private void ShowBody(HandworkPose pose, HandworkPiece piece, bool pouring)
    {
        if (_body is null || (_bodyPose == pose && _bodyPiece == piece && _bodyPouring == pouring))
        {
            return;
        }

        (_bodyPose, _bodyPiece, _bodyPouring) = (pose, piece, pouring);
        _body.Show(pose, piece, pouring);
    }

    // SNZ-377: alla postazione lo strumento è in mano, fermo sulla prima posa del gesto; si muove solo col comando del giocatore.
    private void PlayPose(HandworkPose pose)
    {
        _clipPose = pose;
        _player!.Animator.HoldForge(HandworkLook.RestClip(pose));
        ShowBody(pose, _play!.Piece, false);
    }

    private void ConfirmStop()
    {
        ConfirmPanel.Visible = false;
        GrabFocus();
        if (_work is null || _step is not (HandworkStep.Tutorial or HandworkStep.Moving or HandworkStep.Playing or HandworkStep.Pouring or HandworkStep.Finishing))
        {
            return;
        }

        _step = HandworkStep.Stopping;
        _work.AbortHandwork();
    }

    private void KeepWorking()
    {
        ConfirmPanel.Visible = false;
        GrabFocus();
    }

    // Un no dopo l'inizio: se il lavoro è ancora aperto si smette (prima della colata niente, dopo un Comune), e si legge il perché.
    private void Fail(string code, bool isOpen)
    {
        if (isOpen)
        {
            _work!.AbortHandwork();
        }

        ShowMessage(Tr(ErrorKeyPrefix + code));
    }

    // ---------------------------------------------------------------- l'esito

    private void ShowResult(HandworkReply reply)
    {
        var recipe = _content!.Recipes.Get(_recipe);
        var item = _content.Items.Get(recipe.Product.ItemId);
        var grade = reply.Grade ?? ItemGrade.Common;
        ResultTitle.Text = Fill("handwork.result.title", ("item", ItemName(item.Id)), ("grade", Tr($"handwork.grade.{ItemGrades.Name(grade)}")));
        var stat = ItemComparison.Against(item, _carried!.Equipment, _content.Items, _content.Parameters.Inventory.Grades, grade).FirstOrDefault();
        var values = ItemText.Effects(item, grade, _content.Parameters.Inventory.Grades)
            .Prepend(stat is null ? null : Fill($"crafting.stat.{stat.Stat.ToString().ToLowerInvariant()}", ("value", Number(stat.Value))))
            .OfType<string>()
            .ToList();
        var saved = Saved(recipe);
        // SNZ-284: un lavoro che imbottiglia dice le boccette, con quella in più del grado.
        var bottles = recipe.Handwork?.Bottles == true ? recipe.Product.Quantity + reply.ExtraProducts : 0;
        ShowResultLines(
            values.Count == 0 ? null : string.Join("\n", values),
            reply.Score is { } score ? Fill("handwork.result.score", ("score", Number(score))) : null,
            saved.Count == 0 ? Tr("handwork.result.saved_none") : Fill("handwork.result.saved", ("items", string.Join(", ", saved))),
            Fill("handwork.result.experience", ("value", Number(reply.Experience)), ("job", Tr(ContentTextKeys.NameKey(ContentTextKeys.JobType, recipe.Job.Value)))),
            Fill(TrKeyOf("handwork.result.store", _structure.Value), ("structure", Tr(ContentTextKeys.NameKey(StructureType, _structure.Value)))),
            bottles == 0 ? null : Fill(bottles == 1 ? "handwork.result.bottle" : "handwork.result.bottles", ("count", Number(bottles))));
    }

    private void ShowStopped(HandworkReply reply)
    {
        var recipe = _content!.Recipes.Get(_recipe);
        ResultTitle.Text = reply.Grade is null ? Tr("handwork.stopped.before") : Fill("handwork.stopped.after", ("item", ItemName(recipe.Product.ItemId)));
        ShowResultLines(null, null, null, null, null, null);
    }

    private void ShowMessage(string text)
    {
        ResultTitle.Text = text;
        ShowResultLines(null, null, null, null, null, null);
    }

    private void ShowResultLines(string? stat, string? score, string? saved, string? experience, string? store, string? bottles)
    {
        string?[] texts = [stat, bottles, score, saved, experience, store];
        string[] names = ["Stat", "Bottles", "Score", "Saved", "Experience", "Store"];
        for (var line = 0; line < names.Length; line++)
        {
            var label = ResultBox.GetNode<Label>(names[line]);
            label.Text = texts[line] ?? string.Empty;
            label.Visible = texts[line] is not null;
        }

        _step = HandworkStep.Result;
        _resultSeconds = 0;
        ConfirmPanel.Visible = false;
        Side.Visible = false;
        StopHint.Visible = false;
        (NoticePanel.Visible, _shownComing) = (false, HandworkMoment.None);
        ResultClose.Text = Fill("handwork.result.close", ("key", _actGlyph));
        ResultPanel.Visible = true;
        GrabFocus();
    }

    // Ciò che la ricetta chiede meno ciò che la colata ha tolto: i materiali risparmiati.
    private List<string> Saved(RecipeDef recipe)
    {
        var saved = new List<string>();
        foreach (var ingredient in recipe.Ingredients)
        {
            var taken = _taken?.Where(item => item.ItemId == ingredient.ItemId).Sum(item => item.Quantity) ?? ingredient.Quantity;
            if (ingredient.Quantity > taken)
            {
                saved.Add(Fill("inventory.pile", ("item", ItemName(ingredient.ItemId)), ("quantity", Number(ingredient.Quantity - taken))));
            }
        }

        return saved;
    }

    // Si torna a giocare: il corpo e la camera tornano del giocatore, le mani vuote.
    private void Leave()
    {
        _step = HandworkStep.Idle;
        _play = null;
        SetProcess(false);
        if (_player is not null && IsInstanceValid(_player))
        {
            _player.WorkPose = null;
            _player.Animator.StopForge();
        }

        if (_camera is not null && IsInstanceValid(_camera))
        {
            _camera.IsAtWork = false;
            _camera.SetLook(_lookYaw, 0f);
        }

        _body?.Clear();
        (_bodyPose, _clipPose) = (null, null);
        if (_tools is not null && IsInstanceValid(_tools))
        {
            _tools.Release();
        }

        _tools = null;
        _walk = null;
        ResultPanel.Visible = false;
        ConfirmPanel.Visible = false;
        TutorialPanel.Visible = false;
        if (IsInsideTree() && GetViewport().GuiGetFocusOwner() is { } owner && (owner == this || IsAncestorOf(owner)))
        {
            GetViewport().GuiReleaseFocus();
        }

        Visible = false;
        Ended?.Invoke();
    }

    // ---------------------------------------------------------------- a schermo: solo quando cambia

    private void Refresh()
    {
        var play = _play!;
        UpdateGlyphs();
        if (_shownPhase != play.PhaseIndex || _textsStale)
        {
            _shownPhase = play.PhaseIndex;
            TitleLabel.Text = play.Phase is { } phase
                ? Fill("handwork.title", ("phase", Tr(PhaseKey(phase))), ("index", Number(play.PhaseIndex + 1)), ("count", Number(play.PhaseCount)))
                : string.Empty;
            StopLabel.Text = Fill("handwork.stop", ("key", _stopGlyph));
        }

        var moment = _step == HandworkStep.Playing ? play.Moment : HandworkMoment.None;
        if (_shownMoment != moment || _textsStale || (moment == HandworkMoment.Drip && _shownBottled != play.IsBottled))
        {
            (_shownMoment, _shownBottled) = (moment, play.IsBottled);
            HintLabel.Text = HintOf(moment);
        }

        // L'avviso: che cosa viene, andando alla postazione e nell'avviso della fase o della colata.
        var coming = _step is HandworkStep.Moving or HandworkStep.Playing ? play.Coming : HandworkMoment.None;
        if (_shownComing != coming || _textsStale)
        {
            _shownComing = coming;
            NoticeLabel.Text = coming == HandworkMoment.None ? string.Empty : Fill(
                $"handwork.notice.{coming.ToString().ToLowerInvariant()}",
                ("key", _actGlyph),
                ("stir", _stirGlyph),
                ("phase", play.Phase is { } next ? Tr(PhaseKey(next)) : string.Empty));
            NoticePanel.Visible = coming != HandworkMoment.None;
        }

        if (_shownDone != play.Done || _textsStale)
        {
            _shownDone = play.Done;
            HitLabel.Text = play.LastHit is { } hit && moment is not (HandworkMoment.Bellows or HandworkMoment.Pour or HandworkMoment.Brew) ? _hitTexts[(int)hit] : string.Empty;
        }

        var sign = play.Sign is { } shown ? (int)shown : -1;
        if (_shownSign != sign || _textsStale)
        {
            _shownSign = sign;
            SignLabel.Text = sign >= 0 ? _signGlyphs[sign] : string.Empty;
        }

        RefreshSteps(play);
        if (_textsStale && _step == HandworkStep.Tutorial)
        {
            FillTutorial();
        }

        _textsStale = false;
        var state = play.Moment == HandworkMoment.Rest && play.LastHit is { } last ? (int)last + 1 : 0;
        switch (play.Phase)
        {
            case SmeltPhaseDef:
                Gauge.Show(HandworkGaugeKind.Heat, (float)play.Heat, (float)play.PourLevel, 0f, (int)play.HeatState);
                break;
            case HammerPhaseDef:
                Gauge.Show(HandworkGaugeKind.Ring, _step == HandworkStep.Playing ? (float)play.RingLeft : 1f, 0f, 0f, state);
                break;
            case QuenchPhaseDef:
                var hold = (float)(play.HeldSeconds / _rules!.Parameters.Handwork.Quench.HoldSeconds);
                Gauge.Show(HandworkGaugeKind.Quench, (float)play.CooledSeconds, hold, play.IsDipped ? 1f : 0f, 0);
                break;
            case SequencePhaseDef:
                Gauge.Show(HandworkGaugeKind.Sign, (float)play.BarLeft, 0f, 0f, state);
                break;
            case GrindPhaseDef:
                Gauge.Show(HandworkGaugeKind.Ring, _step == HandworkStep.Playing && play.Moment == HandworkMoment.Beat ? (float)play.BeatLeft : 1f, 0f, 0f, play.LastHit is { } beat ? (int)beat + 1 : 0);
                break;
            case BrewPhaseDef:
                Gauge.Show(HandworkGaugeKind.Brew, (float)play.Heat, (float)play.StirRate, (float)play.StageHeat, ((int)play.HeatState * 3) + (int)play.StirState);
                break;
            case DistillPhaseDef:
                Gauge.Show(HandworkGaugeKind.Distill, (float)play.FillLevel, (float)play.Drops, play.IsBottled ? 1f : 0f, play.LastHit is { } cut ? (int)cut + 1 : 0);
                break;
        }
    }

    // ---------------------------------------------------------------- la barra degli step (SNZ-377)

    // Un segmento per fase, coi colori del tema dell'indicatore: fatto, in corso, da fare.
    private void BuildSteps(int count)
    {
        _stepDone ??= new StyleBoxFlat { BgColor = GetThemeColor("fill", GaugeType) };
        _stepNow ??= new StyleBoxFlat { BgColor = GetThemeColor("light", GaugeType) };
        _stepNext ??= new StyleBoxFlat { BgColor = GetThemeColor("track", GaugeType) };
        var bar = StepsBar;
        var height = 2 * GetThemeConstant("line", GaugeType);
        while (bar.GetChildCount() > count)
        {
            var last = bar.GetChild(bar.GetChildCount() - 1);
            bar.RemoveChild(last);
            last.QueueFree();
        }

        while (bar.GetChildCount() < count)
        {
            bar.AddChild(new Panel { SizeFlagsHorizontal = SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0f, height), MouseFilter = MouseFilterEnum.Ignore });
        }

        (_shownSteps, _shownStepAt, _shownScores) = (count, -1, -1);
    }

    // Solo quando cambia la fase o un punteggio: niente allocazioni a ogni fotogramma.
    private void RefreshSteps(HandworkPlay play)
    {
        var at = play.State == HandworkPlayState.Done ? play.PhaseCount : play.PhaseIndex;
        var scores = play.Scores.Count;
        if (_shownSteps != play.PhaseCount || _shownStepAt != at || _shownScores != scores || _textsStale)
        {
            if (_shownSteps != play.PhaseCount)
            {
                BuildSteps(play.PhaseCount);
            }

            (_shownStepAt, _shownScores) = (at, scores);
            var step = 0;
            foreach (var child in StepsBar.GetChildren())
            {
                if (child is Panel panel)
                {
                    panel.AddThemeStyleboxOverride(PanelStyle, step < scores ? _stepDone! : step == at ? _stepNow! : _stepNext!);
                }

                step++;
            }

            QualityLabel.Text = play.Quality is { } quality ? Fill("handwork.quality", ("value", Number(quality))) : Tr("handwork.quality.none");
        }
    }

    private string HintOf(HandworkMoment moment) => moment switch
    {
        HandworkMoment.Bellows => Fill("handwork.do.bellows", ("key", _actGlyph)),
        HandworkMoment.Pour => Fill("handwork.do.pour", ("key", _actGlyph)),
        HandworkMoment.Ring or HandworkMoment.Rest when _play!.Phase is HammerPhaseDef => Fill("handwork.do.ring", ("key", _actGlyph)),
        HandworkMoment.Cool => Fill("handwork.do.cool", ("key", _actGlyph)),
        HandworkMoment.Steam => Fill("handwork.do.steam", ("key", _actGlyph)),
        HandworkMoment.Prompt or HandworkMoment.Rest => Tr("handwork.do.prompt"),
        HandworkMoment.Notice => Tr("handwork.do.notice"),
        HandworkMoment.Beat => Fill("handwork.do.beat", ("key", _actGlyph)),
        HandworkMoment.Tip => Tr("handwork.do.tip"),
        HandworkMoment.Brew => Fill("handwork.do.brew", ("key", _actGlyph), ("stir", _stirGlyph)),
        HandworkMoment.Drip => Fill(_play!.IsBottled ? "handwork.do.drip_end" : "handwork.do.drip", ("key", _actGlyph)),
        HandworkMoment.Fill => Fill("handwork.do.fill", ("key", _actGlyph)),
        _ => Tr("handwork.do.wait"),
    };

    // Il testo della chiave per il lavoro in corso: quello della sua prima fase, se c'è (SNZ-284: il mortaio non è la colata), se no quello di sempre.
    private string TrOfWork(string key) =>
        Tr(_content?.Recipes.TryGet(_recipe, out var recipe) == true && recipe.Handwork is { Phases.Count: > 0 } work ? TrKeyOf(key, work.Phases[0].TypeName) : key);

    // La chiave con la sua variante (della struttura, della fase), se i testi la hanno; se no la chiave di sempre.
    private string TrKeyOf(string key, string variant)
    {
        var special = $"{key}.{variant}";
        return Tr(special) != special ? special : key;
    }

    private static string PhaseKey(HandworkPhaseDef phase) => phase is SequencePhaseDef sequence
        ? $"handwork.phase.{sequence.Tool.ToString().ToLowerInvariant()}"
        : $"handwork.phase.{phase.TypeName}";

    // I simboli dei comandi per il dispositivo usato per ultimo, e i testi degli esiti: rifatti solo se cambia il dispositivo o la lingua.
    private void UpdateGlyphs()
    {
        var device = _player?.Devices.Active ?? ControlDevice.KeyboardMouse;
        if (_glyphDevice == device && !_textsStale)
        {
            return;
        }

        _glyphDevice = device;
        _textsStale = true;
        _actGlyph = Glyph(ActAction, device);
        _stopGlyph = Glyph(StopAction, device);
        _stirGlyph = Tr(device == ControlDevice.Gamepad ? "handwork.stir.gamepad" : "handwork.stir.keyboard");
        for (var sign = 0; sign < SignActions.Length; sign++)
        {
            _signGlyphs[sign] = Glyph(SignActions[sign], device);
        }

        _hitTexts[(int)HandworkHit.Miss] = Tr("handwork.hit.miss");
        _hitTexts[(int)HandworkHit.Good] = Tr("handwork.hit.good");
        _hitTexts[(int)HandworkHit.Perfect] = Tr("handwork.hit.perfect");
    }

    private string Glyph(StringName action, ControlDevice device) => ControlScheme.Glyph(InputMapBindings.Of(action), device) switch
    {
        { IsTextKey: true } key => Tr(key.Value),
        { } literal => literal.Value,
        null => string.Empty,
    };

    private void OnLanguageChanged() => _textsStale = true;

    private string ItemName(ItemId item) => Tr(ContentTextKeys.NameKey(ContentTextKeys.ItemType, item.Value));

    private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);

    private string Fill(string key, params (string Name, string Value)[] values) =>
        TextTemplate.Fill(Tr(key), values.ToDictionary(value => value.Name, value => value.Value));
}
