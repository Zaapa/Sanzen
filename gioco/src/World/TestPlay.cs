using System;
using System.Globalization;
using System.Linq;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Common;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Graphics;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Events;
using Sanzen.Core.Levels;
using Sanzen.Core.Rules.Characters;
using Sanzen.Core.Rules.Combat;
using Sanzen.Core.Rules.Inventory;
using Sanzen.Core.Rules.Time;
using Sanzen.Core.Save;
using Sanzen.Core.Sim;
using Sanzen.Gameplay;
using Sanzen.Gameplay.Enemies;
using Sanzen.Net;
using Sanzen.UI;
using CoreVector3 = System.Numerics.Vector3;

namespace Sanzen.World;

/// <summary>
/// La scena di prova del movimento (T-004), segnaposto dei luoghi veri. Quando la scena principale le dà il
/// personaggio di questo PC (<see cref="Bind"/>), dice a Sanzen.Core dove si trova a ogni passo di fisica
/// e mostra l'avviso «Livello N» (T-014). Solo qui, e solo in una build di debug (l'editor) o col
/// parametro <see cref="DebugCommandsArgument"/> dopo <c>--</c>, il tasto F9 è un comando di prova:
/// simula un nemico ucciso sul punto del personaggio, e salva la partita. Nessuna regola: l'uccisione la conta Sanzen.Core (la run,
/// SNZ-347; esperienza non ce n'è più, SNZ-348).
/// <para>
/// T-018: col personaggio arriva il suo combattente di Sanzen.Core (classe, livello ed equipaggiamento come
/// fonti delle statistiche, <see cref="PlayerCombatants"/>), che attacca e beve le pozioni
/// (<see cref="PlayerCombat"/>), con l'HUD della vita e delle pozioni; il nemico di prova
/// (<see cref="TestDummy"/>) entra in partita con lui. Ogni passo di fisica la scena fa avanzare la
/// simulazione (ricariche ed effetti a tempo). In rete decide l'ospite, e il nemico di prova è uno solo per tutti (SNZ-92). Il tasto
/// <see cref="DummyHitsKey"/>, coi comandi di prova accesi, fa colpire il personaggio dal nemico di prova, per
/// vedere il segnale del colpo subito. <see cref="PerformanceKey"/>, anche lui fra i comandi di prova, mostra la
/// riga di misura (<see cref="PerformanceLine"/>, T-067), e <see cref="HourKey"/> fa passare un'ora di gioco (SNZ-23): l'ora,
/// fuori dai comandi di prova, non si legge mai a schermo. I segni di ciò che è fuori schermo
/// (<see cref="OffscreenMarks"/>, SNZ-94) seguono il personaggio; <see cref="ThreatKey"/> accende quello di chi sta per colpire.
/// </para>
/// </summary>
public partial class TestPlay : Node3D
{
    /// <summary>Il parametro (dopo <c>--</c>) che accende i comandi di prova anche in una build esportata.</summary>
    public const string DebugCommandsArgument = "--debug-commands";

    // Si cercano a ogni passo di fisica: da una stringa il percorso nascerebbe nuovo a ogni chiamata (SNZ-296).
    private static readonly NodePath MatchPath = "Match";
    private static readonly NodePath EnemiesPath = EnemyPack.NodeName;

    /// <summary>Il tasto del comando di prova «nemico ucciso qui».</summary>
    public const Key SimulateKillKey = Key.F9;

    /// <summary>Il tasto del comando di prova «il nemico di prova colpisce il personaggio» (T-018).</summary>
    public const Key DummyHitsKey = Key.F10;

    /// <summary>Il tasto del comando di prova «riga di misura» (T-067).</summary>
    public const Key PerformanceKey = Key.F11;

    /// <summary>Il tasto del comando di prova «il nemico di prova sta per colpire» (SNZ-94): solo il segno, su questo PC.</summary>
    public const Key ThreatKey = Key.F8;

    /// <summary>Il tasto del comando di prova «un'ora dopo» (SNZ-23), per guardare la notte.</summary>
    public const Key HourKey = Key.F5;

    /// <summary>Il tasto del comando di prova «un'altra espressione» (SNZ-147): le scorre tutte, nell'ordine dei dati.</summary>
    public const Key ExpressionKey = Key.F2;

    /// <summary>Il tasto del comando di prova «prima persona dentro gli edifici» (SNZ-161), accesa e spenta.</summary>
    public const Key FirstPersonKey = Key.F4;

    /// <summary>Il tasto del comando di prova «parla» (SNZ-147), guardando ogni volta da un'altra parte.</summary>
    public const Key TalkKey = Key.F3;

    /// <summary>Il tasto del comando di prova «il Re dei Lumi» (SNZ-5): compare e fa le sue mosse, e premuto di nuovo se ne va.</summary>
    public const Key BossKey = Key.B;

    /// <summary>Il tasto del comando di prova «nemici» (SNZ-21): uno per ogni stadio di ogni specie, davanti, girati dall'altra parte.</summary>
    public const Key EnemiesKey = Key.G;

    // Dove compaiono i nemici del comando di prova: a quanti metri davanti, e a quanti l'uno dall'altro.
    private const float EnemiesAhead = 9f;
    private const float EnemiesApart = 3f;

    // Quanto parla chi parla per prova.
    private const double TalkSeconds = 3;

    // Quanto dura il segno del comando di prova; quello di un nemico vero dura quanto prepara l'attacco (SNZ-21).
    private const double ThreatSeconds = 2;

    private PlayerController? _player;
    private Func<ClassId, ClassDef?>? _classOf;
    private ContentDb? _classesOf;
    private ItemRules? _itemRules;

    // Fino a quale cambio dell'equipaggiamento i pezzi addosso sono mostrati (SNZ-209); -1, nessuno.
    private int _piecesShown = -1;
    private CarriedItems? _piecesOf;
    private GamePlaces? _places;
    private Result<Campaign>? _lastKillSave;
    private long _tick;
    private int _expression;
    private FaceLook _look;

    /// <summary>Il personaggio di questo PC, se la scena principale l'ha dato.</summary>
    public LocalPlay? Play { get; private set; }

    /// <summary>
    /// Se impostato prima che la scena entri nell'albero, decide i comandi di prova al posto della build e del
    /// parametro: serve alla prova di livello 2 per vedere la scena come nel gioco esportato.
    /// </summary>
    public bool? DebugCommandsOverride { get; set; }

    /// <summary>I luoghi del gioco, per i due campioni (<see cref="StyleSamples"/>).</summary>
    public LevelLibrary? Levels { get; set; }

    /// <summary>Come cambia la luce con l'ora (SNZ-23); senza, resta quella del luogo.</summary>
    public Daylight? Daylight { get; set; }

    /// <summary>Le interazioni dei luoghi da provare (SNZ-30): senza, un luogo non ne ha.</summary>
    public Gameplay.Interactions.InteractionCatalog? Interactions { get; set; }

    /// <summary>Chi fa entrare in partita i manichini dei luoghi (SNZ-134); senza, sono arredi che non si colpiscono.</summary>
    public TrainingDummies? Dummies { get; set; }

    /// <summary>Come si apre un luogo sotto «Caricamento…»: lo dà la scena principale; senza, si apre e basta.</summary>
    public Action<Action>? UnderLoading { get; set; }

    /// <summary>Come <see cref="UnderLoading"/>, con un titolo già nella lingua di chi gioca: «Piano 2» (SNZ-170).</summary>
    public Action<Action, string>? UnderLoadingTitled { get; set; }

    /// <summary>Se questa copia del gioco ha i comandi di prova: una build di debug, o il parametro.</summary>
    public static bool HasDebugCommands => OS.IsDebugBuild() || OS.GetCmdlineUserArgs().Contains(DebugCommandsArgument);

    /// <summary>Se i comandi di prova sono accesi.</summary>
    public bool DebugCommandsEnabled { get; private set; }

    public PlayerController Player => _player ??= GetNode<PlayerController>("Player");

    public ThirdPersonCamera Camera => GetNode<ThirdPersonCamera>("ThirdPersonCamera");

    public LevelNotice LevelNotice => GetNode<LevelNotice>("LevelNotice");

    /// <summary>Gli avvisi piccoli in un angolo (SNZ-269).</summary>
    public ToastStack Toasts => GetNode<ToastStack>("ToastStack");

    public CombatHud Hud => GetNode<CombatHud>("CombatHud");

    public OffscreenMarks Marks => GetNode<OffscreenMarks>("OffscreenMarks");

    /// <summary>I numeri del danno sopra nemici e alleati (SNZ-225).</summary>
    public DamageNumbers DamageNumbers => GetNode<DamageNumbers>("DamageNumbers");

    public PlayerCombat PlayerCombat => Player.Combat;

    public HitFlash PlayerHitFlash => Player.GetNode<HitFlash>("HitFlash");

    /// <summary>Il nemico di prova, finché non sparisce: in rete è lo stesso per tutti (SNZ-92).</summary>
    public TestDummy? Dummy => Match?.Entities.Values.OfType<TestDummy>().FirstOrDefault();

    /// <summary>I sensi e il bottino dei nemici (SNZ-21).</summary>
    public EnemyPack Enemies => GetNode<EnemyPack>(EnemiesPath);

    /// <summary>Le icone sopra i nemici che stanno per notarci (SNZ-222); prima che la scena abbia il personaggio non ci sono.</summary>
    public AwarenessMarks? Awareness => GetNodeOrNull<AwarenessMarks>(AwarenessMarks.NodeName);

    /// <summary>I segni del balzo del protettore (SNZ-300): il filo, lo scudo sul compagno protetto e quello che si sceglierebbe.</summary>
    public ShelterMarks? Shelters => GetNodeOrNull<ShelterMarks>(ShelterMarks.NodeName);

    /// <summary>Chi esegue i comandi della console di prova (SNZ-213).</summary>
    public DebugCommands Commands => GetNode<DebugCommands>(DebugCommands.NodeName);

    /// <summary>La console dei comandi di prova (SNZ-213); coi comandi di prova spenti non c'è.</summary>
    public DebugConsole? CommandConsole => GetNodeOrNull<DebugConsole>("DebugConsole");

    /// <summary>Il Re dei Lumi da guardare, se c'è (SNZ-5).</summary>
    public BossPreview? Boss => GetNodeOrNull<BossPreview>(BossPreview.NodeName);

    // I comandi di prova F9 e F10 cambiano la partita: in rete li ha solo l'ospite.
    private bool IsClient => Match is { IsClient: true };

    /// <summary>I luoghi del gioco (SNZ-24); senza, c'è solo la scena di prova.</summary>
    public GamePlaces? Places => GetNodeOrNull<GamePlaces>(GamePlaces.NodeName);

    private MatchSync? Match => GetNodeOrNull<MatchSync>(MatchPath);

    /// <summary>Se adesso c'è l'invito a rianimare un compagno KO (SNZ-203): gli altri inviti tacciono. Lo mette chi apre la scena; senza, mai.</summary>
    public Func<bool>? OffersRescue { get; set; }

    /// <summary>La riga di misura; coi comandi di prova spenti non c'è.</summary>
    public PerformanceLine? Performance => GetNodeOrNull<PerformanceLine>("PerformanceLine");

    public override void _Ready()
    {
        _places = Places;
        ClassKitAt = PlacedClassKit;
        DebugCommandsEnabled = DebugCommandsOverride ?? HasDebugCommands;
        AddChild(new EnemyPack { Name = EnemyPack.NodeName });

        // Chi esegue i comandi della console c'è sempre: da ospite risponde di no anche a chi li chiede senza averli (SNZ-213).
        var commands = new DebugCommands { Name = DebugCommands.NodeName };
        AddChild(commands);
        if (DebugCommandsEnabled)
        {
            var console = GameScenes.Instantiate<DebugConsole>(DebugConsole.Scene);
            (console.Submit, console.Complete) = (commands.Submit, commands.Complete);
            commands.Answered += console.Show;
            AddChild(console);
        }

        // Il nemico di prova è un comando di prova anche lui: nel gioco normale non c'è, perché darebbe
        // esperienza senza limite che finisce nel salvataggio vero.
        if (!DebugCommandsEnabled)
        {
            if (Performance is { } testOnly)
            {
                RemoveChild(testOnly);
                testOnly.QueueFree();
            }
        }
        else
        {
            MeasureSlowFrames();
        }

        if (DebugCommandsEnabled && Match is { } match && match.Kinds.Contains(TestDummy.Kind))
        {
            // Lo fa nascere chi decide, per tutti; su un client non succede niente.
            match.SpawnEntity(TestDummy.Kind, GetNode<Node3D>("DummyStart").Position, 0f, false, Guid.NewGuid().ToString("D"));
        }
    }

    /// <summary>Da ora la scena fa giocare il personaggio di <paramref name="play"/>.</summary>
    public void Bind(LocalPlay play)
    {
        Play = play;
        if (play.Carried is { } carried)
        {
            BindCombat(play, carried);
        }

        play.Events.EnemyKilled += OnEnemyKilled;
        ReportPlace();
        var calendar = play.Simulation.State.Calendar;
        GetNode<DayLight>("DayLight").Follow(calendar, Daylight);
        if (Performance is { } line)
        {
            line.Calendar = calendar;
        }

        // Sul personaggio di questo PC, e sulle pedine degli altri: i colpi si vedono quando la lama arriva.
        var combat = play.Simulation.State.Combat;
        var blows = new BlowShow
        {
            Name = BlowShow.NodeName,
            Parameters = play.Simulation.Content.Parameters.Combat,
            BodyOf = id => id == play.CharacterId ? Player.Animator : Match?.Combat?.PawnOf(id)?.Animator,
            PlaceOf = id => combat.TryGet(id, out var one) ? one.Position : null,
            Own = play.CharacterId,
            Camera = Camera,
        };
        AddChild(blows);
        blows.Bind(play.Events);
        BindEnemies(play);
        Marks.Bind(play.Events, play.Simulation.State.Combat, play.CharacterId, Match is { } match ? new MatchCompanions(match) : null);
        DamageNumbers.Bind(play.Events, id => combat.TryGet(id, out var one) ? one.Team : null, id => NumberPlace(play, id));
        GD.Print($"[Sanzen] scena di prova: personaggio {play.CharacterId:D} in {play.LocationId}{(DebugCommandsEnabled ? $", comandi di prova {SimulateKillKey}: nemico ucciso qui, {DummyHitsKey}: il nemico di prova colpisce, {ThreatKey}: sta per colpire, {PerformanceKey}: riga di misura, {HourKey}: un'ora dopo, {ExpressionKey}: un'altra espressione, {TalkKey}: parla, {FirstPersonKey}: prima persona negli edifici, {BossKey}: il Re dei Lumi, {EnemiesKey}: nemici" : string.Empty)}");
    }

    public override void _PhysicsProcess(double delta)
    {
        Enemies.IsDeciding = !IsClient;
        ReportPlace();
        FollowDungeonEntry();
        if (Match?.Wardrobe is { } wardrobe)
        {
            // SNZ-352: fuori dal dungeon nessuno ha addosso le armi e i pezzi della classe; chi passa da un luogo all'altro li prende o li lascia.
            wardrobe.ClassKitAt = ClassKitAt;
            wardrobe.FollowPlaces();
        }

        Play?.Simulation.Tick(new SimTick(++_tick, delta));
    }

    public override void _ExitTree()
    {
        if (Match?.Wardrobe is { } wardrobe && wardrobe.ClassKitAt == ClassKitAt)
        {
            wardrobe.ClassKitAt = null;
        }

        if (Play is { } play)
        {
            play.Events.EnemyKilled -= OnEnemyKilled;
            if (PlayerCombat.Combatant is { } combatant)
            {
                play.Simulation.State.Combat.Remove(combatant.Id);
            }
        }
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (DebugCommandsEnabled && @event is InputEventKey { Pressed: true, Echo: false } key && key.PhysicalKeycode == SimulateKillKey)
        {
            SimulateKillNearby();
            GetViewport().SetInputAsHandled();
        }
        else if (DebugCommandsEnabled && @event is InputEventKey { Pressed: true, Echo: false } hit && hit.PhysicalKeycode == DummyHitsKey)
        {
            DummyHitsPlayer();
            GetViewport().SetInputAsHandled();
        }
        else if (DebugCommandsEnabled && @event is InputEventKey { Pressed: true, Echo: false, PhysicalKeycode: ThreatKey } && Dummy is { } dummy)
        {
            Marks.Show(MarkKind.Threat, dummy, ThreatSeconds);
            PlayerCombat.Targeted();
            GetViewport().SetInputAsHandled();
        }
        else if (DebugCommandsEnabled && @event is InputEventKey { Pressed: true, Echo: false, PhysicalKeycode: FirstPersonKey })
        {
            Camera.FirstPersonIndoors = !Camera.FirstPersonIndoors;
            GD.Print($"[Sanzen] comando di prova: prima persona dentro gli edifici {(Camera.FirstPersonIndoors ? "accesa" : "spenta")}");
            GetViewport().SetInputAsHandled();
        }
        else if (DebugCommandsEnabled && @event is InputEventKey { Pressed: true, Echo: false, PhysicalKeycode: HourKey })
        {
            AnHourLater();
            GetViewport().SetInputAsHandled();
        }
        else if (DebugCommandsEnabled && @event is InputEventKey { Pressed: true, Echo: false, PhysicalKeycode: ExpressionKey })
        {
            NextExpression();
            GetViewport().SetInputAsHandled();
        }
        else if (DebugCommandsEnabled && @event is InputEventKey { Pressed: true, Echo: false, PhysicalKeycode: TalkKey })
        {
            TalkForAWhile();
            GetViewport().SetInputAsHandled();
        }
        else if (DebugCommandsEnabled && @event is InputEventKey { Pressed: true, Echo: false, PhysicalKeycode: EnemiesKey })
        {
            SpawnEnemies();
            GetViewport().SetInputAsHandled();
        }
        else if (DebugCommandsEnabled && @event is InputEventKey { Pressed: true, Echo: false, PhysicalKeycode: BossKey })
        {
            ToggleBoss();
            GetViewport().SetInputAsHandled();
        }
        else if (@event is InputEventKey { Pressed: true, Echo: false, PhysicalKeycode: PerformanceKey } && Performance is { } line)
        {
            line.Visible = !line.Visible;
            GetViewport().SetInputAsHandled();
        }
    }

    /// <summary>
    /// Il comando di prova: il nemico di prova colpisce il personaggio, e in rete quelli di tutti, col suo danno e con le
    /// regole del danno di Sanzen.Core (il nemico vero attaccherà da sé, T-021). Vero se il colpo c'è stato.
    /// </summary>
    public bool DummyHitsPlayer()
    {
        if (IsClient || Play is not { } play || Dummy?.Combatant is not { } dummy || dummy.Health.IsDead || PlayerCombat.Combatant is not { } player)
        {
            GD.Print("[Sanzen] comando di prova: nessun nemico di prova o nessun personaggio che combatte");
            return false;
        }

        foreach (var target in play.Simulation.State.Combat.All.Where(target => Damage.CanHurt(dummy, target)).ToList())
        {
            Damage.Deal(dummy, target, Damage.Amount(dummy, target, 1), play.Simulation.Events.Publish);
        }

        GD.Print($"[Sanzen] comando di prova: il nemico di prova colpisce; vita {player.Health.Current}/{player.Health.Max}");
        return true;
    }

    /// <summary>
    /// Il comando di prova: passa un'ora di gioco, con le regole del calendario di Sanzen.Core (SNZ-23). In rete solo da chi
    /// decide il tempo. Vero se l'ora è passata.
    /// </summary>
    public bool AnHourLater()
    {
        if (Play is not { } play || play.Simulation.State.Calendar is not { IsDeciding: true } calendar)
        {
            GD.Print("[Sanzen] comando di prova: il tempo lo decide l'ospite, o non c'è una partita");
            return false;
        }

        calendar.Advance(GameCalendar.MinutesPerHour, play.Simulation.Events.Publish);
        GD.Print($"[Sanzen] comando di prova: un'ora dopo, {calendar.Now}");
        return true;
    }

    /// <summary>Il comando di prova: il personaggio fa l'espressione dopo, e in rete la vedono tutti (SNZ-147).</summary>
    public void NextExpression()
    {
        if (Play is not { } play || Match?.Faces is not { } faces)
        {
            return;
        }

        var all = play.Simulation.Content.Expressions.All;
        _expression = (_expression + 1) % all.Count;
        faces.Request(all[_expression].Id);
        GD.Print($"[Sanzen] comando di prova: espressione {_expression + 1} di {all.Count}, {all[_expression].Id}");
    }

    /// <summary>Il comando di prova: il personaggio parla per un po' con la faccia che ha, guardando a sinistra, a destra e avanti (SNZ-147).</summary>
    public void TalkForAWhile()
    {
        if (Play is not { } play || Match?.Faces is not { } faces)
        {
            return;
        }

        _look = _look switch { FaceLook.Ahead => FaceLook.Left, FaceLook.Left => FaceLook.Right, _ => FaceLook.Ahead };
        faces.Request(play.Simulation.Content.Expressions.All[_expression].Id, TalkSeconds, _look, TalkSeconds);
    }

    /// <summary>
    /// Il comando di prova (SNZ-21): un nemico per ogni stadio di ogni specie di <c>specie.json</c>, davanti al personaggio e girati
    /// dall'altra parte, per avvicinarsi piano o farsi sentire; il primo fa la pattuglia. Li fa nascere chi decide, per tutti. Quanti.
    /// </summary>
    public int SpawnEnemies()
    {
        var born = IsClient ? 0 : Enemies.SpawnEveryStage(Player.GlobalPosition, Camera.LookYaw, EnemiesAhead, EnemiesApart);
        GD.Print($"[Sanzen] comando di prova: {born} nemici");
        return born;
    }

    /// <summary>Il comando di prova: il Re dei Lumi compare dove guarda la camera, solo su questo PC, o se ne va (SNZ-5).</summary>
    public void ToggleBoss()
    {
        if (Boss is { } boss)
        {
            RemoveChild(boss);
            boss.QueueFree();
        }
        else if (BossPreview.Appear(this, Player, Camera.LookYaw) is null)
        {
            GD.Print("[Sanzen] comando di prova: qui davanti il Re dei Lumi non ci sta");
        }
    }

    /// <summary>
    /// Il comando di prova: un nemico ucciso sul punto del personaggio (conta nella run, SNZ-347; non dà esperienza, SNZ-348), poi il
    /// salvataggio. Vero se la partita si è salvata.
    /// </summary>
    public bool SimulateKillNearby()
    {
        if (IsClient || Play is not { } play)
        {
            GD.Print("[Sanzen] comando di prova: nessun personaggio in partita");
            return false;
        }

        ReportPlace();
        _lastKillSave = null;
        play.Simulation.Events.Publish(new EnemyKilled(_places?.NameAt(Player.GlobalPosition) ?? play.LocationId, ToCore(Player.GlobalPosition)));

        var saved = _lastKillSave ?? play.Save();
        GD.Print($"[Sanzen] comando di prova: nemico ucciso; {(saved.IsSuccess ? "partita salvata" : $"partita NON salvata ({saved.Errors[0]})")}");
        return saved.IsSuccess;
    }

    /// <summary>
    /// Un nemico ucciso (dal combattimento o dal comando di prova): Sanzen.Core l'ha già contato nella run, perché riceve l'evento prima di
    /// questa scena; qui la partita si salva subito, così il conto non resta solo in memoria.
    /// </summary>
    private void OnEnemyKilled(EnemyKilled kill)
    {
        if (Play is { } play)
        {
            _lastKillSave = play.Save();
            if (!_lastKillSave.IsSuccess)
            {
                GD.PrintErr($"[Sanzen] nemico ucciso ma partita non salvata: {_lastKillSave.Errors[0]}");
            }
        }
    }

    // Il registro dei fotogrammi lenti (SNZ-105), solo con una cartella data dalla riga di comando: mai in quella utente.
    private void MeasureSlowFrames()
    {
        if (SaveLocation.FromCommandLine() is { } directory)
        {
            AddChild(SlowFrameLog.Create(directory, Camera));
        }
    }

    /// <summary>
    /// Il personaggio di questo PC è appena entrato nel dungeon, da fuori (SNZ-350): chi non ha un'arma adatta riceve quella di base della classe. Non
    /// vale per chi comincia la partita già dentro.
    /// </summary>
    public event Action? DungeonEntered;

    private bool? _inDungeon;

    private void FollowDungeonEntry()
    {
        if (Play is not { HasCharacter: true })
        {
            return;
        }

        var inDungeon = PlaceKindHere() is { } kind && kind.IsDungeonRoom();
        if (_inDungeon == false && inDungeon)
        {
            DungeonEntered?.Invoke();
        }

        _inDungeon = inDungeon;
    }

    /// <summary>
    /// La classe del personaggio di questo PC è cambiata (SNZ-350, la classe della run scelta all'altare): attacco base, abilità, stamina e scudo sono
    /// del combattente, che rinasce con la classe di adesso, a vita piena; ciò che lo mostra si lega di nuovo a lui.
    /// </summary>
    public void RebindCombat()
    {
        if (Play is not { Carried: { } carried } play)
        {
            return;
        }

        if (PlayerCombat.Combatant is { } before)
        {
            play.Simulation.State.Combat.Remove(before.Id);
        }

        BindCombat(play, carried);
    }

    private void BindCombat(LocalPlay play, CarriedItems carried)
    {
        var content = play.Simulation.Content;
        _itemRules = new ItemRules(content.Items, content.Parameters.Inventory, Guid.NewGuid);
        var progress = play.Simulation.State.Progression.ProgressOf(play.CharacterId);
        var combatant = PlayerCombatants.Create(play.CharacterId, carried.CharacterClass, _itemRules.BonusOf(carried.Equipment), content.Parameters, progress.Book, ClassOf(content));
        combatant.Protect(play.ProtectionSeconds);
        play.Simulation.State.Combat.Add(combatant);
        Player.GetNode<Hurtbox>("Hurtbox").Combatant = combatant;
        Player.GetNode<AbilityCaster>("AbilityCaster").Bind(play.Simulation, combatant);
        PlayerHitFlash.Bind(play.Events, combatant.Id);
        var potions = new Potions(content.Items, _itemRules, play.Simulation.Abilities, content.Parameters.Combat);
        var quick = new QuickBarKeeper(new QuickSlots(potions), carried.Inventory, QuickBarSettings.Load(play.CharacterId), bar => QuickBarSettings.Save(play.CharacterId, bar));
        PlayerCombat.Bind(combatant, carried.CharacterClass, potions, carried.Inventory, play.Combat, quick, () => carried.Settling);
        PlayerCombat.CarryWeapon(content.Parameters.Combat, play.Events);
        PlayerCombat.CrawlShare = content.Parameters.Knockout.CrawlShare;
        PlayerCombat.DrinkPace = (float)content.Parameters.Combat.DrinkPace;
        Toasts.Parameters ??= content.Parameters.Toasts;
        PlayerCombat.AbilityRefused = ShowAbilityRefusal;
        PlayerCombat.ClassKitHere = ClassKitHere;
        Hud.Bind(combatant, PlayerCombat);
    }

    /// <summary>
    /// Il tipo del luogo in cui sta il personaggio di questo PC: un luogo della mappa o il luogo che <see cref="LevelTrial"/> ha aperto lì (un piano del
    /// dungeon); <c>null</c> nella scena di prova, che non è un luogo del gioco. Come lo legge la camera (<see cref="GamePlaces.Follow"/>).
    /// </summary>
    public LevelKind? PlaceKindHere()
    {
        if (_places?.Current is { } place)
        {
            return place.Level.Kind;
        }

        return LevelTrial.Covers(Player.GlobalPosition.X) ? GetNodeOrNull<LevelTrial>(TrialPath)?.Level?.Plan.Level.Kind : null;
    }

    // SNZ-384: le abilità e i posti rapidi delle pozioni solo dove la classe vale (Sanzen.Core, PlaceUse.UsesClassKit).
    private bool ClassKitHere() => PlaceUse.UsesClassKit(PlaceKindHere());

    /// <summary>
    /// Se in un punto del mondo un personaggio ha addosso la sua classe, con le armi (SNZ-352): dove valgono le abilità della classe
    /// (<see cref="PlaceUse.UsesClassKit"/>), cioè nel dungeon e nei luoghi di prova. Lo legge <see cref="Wardrobe.FollowPlaces"/> a ogni passo, per
    /// il personaggio di questo PC e per le pedine degli altri. Le prove lo cambiano per giocare con la classe fuori dal dungeon.
    /// </summary>
    public Func<Vector3, bool>? ClassKitAt { get; set; }

    /// <summary>Il tipo del luogo in un punto del mondo, come <see cref="PlaceKindHere"/>; <c>null</c> nella scena di prova.</summary>
    public LevelKind? PlaceKindAt(Vector3 point) =>
        _places?.Map.At(point.X)?.Level.Kind ?? (LevelTrial.Covers(point.X) ? GetNodeOrNull<LevelTrial>(TrialPath)?.Level?.Plan.Level.Kind : null);

    private bool PlacedClassKit(Vector3 point) => PlaceUse.UsesClassKit(PlaceKindAt(point));

    private static readonly NodePath TrialPath = "LevelTrial";

    /// <summary>Quanti segni di un'abilità rifiutata per la stamina sono comparsi (SNZ-297): per le prove.</summary>
    public int StaminaRefusals { get; private set; }

    /// <summary>
    /// Un'abilità dei posti non è partita, qui o perché l'ospite non l'ha accettata (SNZ-297): senza stamina sufficiente un avviso piccolo lo dice
    /// (la persona, 18/12, D4). Gli altri perché (la ricarica) non hanno segno: lo avranno le icone delle abilità.
    /// </summary>
    public void ShowAbilityRefusal(string code)
    {
        if (code == CombatErrorCodes.NotEnoughStamina && Toasts.Parameters is not null)
        {
            StaminaRefusals++;
            Toasts.Show([new ToastLine(null, Tr(AbilityRefusalKeyPrefix + code))]);
        }
    }

    private const string AbilityRefusalKeyPrefix = "error.";

    // Da dove parte il numero del danno di qualcuno (SNZ-225): sopra gli occhi di un nemico, che ha la sua altezza; sopra la testa (e il nome) di un
    // personaggio, di questo PC o di un compagno, e di ciò che si può solo colpire; null per chi qui non si vede.
    private Vector3? NumberPlace(LocalPlay play, Guid id)
    {
        var numbers = DamageNumbers;
        var above = Vector3.Up * numbers.BodyHeight;
        if (id == play.CharacterId)
        {
            return Player.GlobalPosition + above;
        }

        var enemies = Enemies.Enemies;
        for (var index = 0; index < enemies.Count; index++)
        {
            if (enemies[index].Combatant?.Id == id)
            {
                return enemies[index].Eyes + (Vector3.Up * numbers.AboveEyes);
            }
        }

        if (Match?.Combat?.PawnOf(id) is { } pawn)
        {
            return pawn.GlobalPosition + above;
        }

        return play.Simulation.State.Combat.TryGet(id, out var one) ? new Vector3(one.Position.X, one.Position.Y, one.Position.Z) + above : null;
    }

    // I nemici (SNZ-21): chi c'è da vedere e da sentire, in che luogo, e come nascono i nemici e il corpo col loro bottino (SNZ-214).
    private void BindEnemies(LocalPlay play)
    {
        var pack = Enemies;
        pack.Bind(play.Simulation, play.Events);
        pack.WalkSpeed = Player.Parameters?.MoveSpeed ?? 0;
        pack.PlaceAt = at => _places?.NameAt(at) ?? play.LocationId;
        pack.FillPlayers = FillFighters;

        // SNZ-22: i giocatori collegati adesso, che dicono vita e numero dei nemici che nascono; da soli, o su un client che non decide, 1.
        pack.Players = () => Match is { IsHost: true, Session: { } session } ? session.ConnectedPlayers : 1;
        pack.Spawn = (detail, at, yaw) => Match is { } match && match.SpawnEntity(Enemy.Kind, match.FloorUnder(at), yaw, false, detail) is var id and > 0
            && match.Entities.TryGetValue(id, out var born) ? born as Enemy : null;
        pack.Fall = (dead, loot) => Match?.Deaths?.EnemyFell(dead.Combatant.Id, dead.Species.Id, dead.Stage.Id, dead.GlobalPosition, dead.GlobalRotation.Y, loot);
        pack.AttackBegun = WarnOfAttack;
        if (Awareness is null)
        {
            // Le icone sopra chi sta per notarci (SNZ-222), su ogni PC.
            var marks = GameScenes.Instantiate<AwarenessMarks>(AwarenessMarks.Scene);
            marks.Name = AwarenessMarks.NodeName;
            (marks.Camera, marks.Viewer, marks.Pack, marks.Parameters) = (Camera, Player, pack, play.Simulation.Content.Parameters.Enemies.Awareness);
            AddChild(marks);
        }

        if (GetNodeOrNull<LeapScout>(LeapScout.NodeName) is null)
        {
            // Chi c'è attorno al balzo del protettore (SNZ-300), e i suoi segni: il filo, lo scudo sul compagno, quello che si sceglierebbe.
            AddChild(new LeapScout { Name = LeapScout.NodeName, Player = Player, Pack = pack });
            AddChild(new ShelterMarks { Name = ShelterMarks.NodeName, Camera = Camera, Player = Player });
        }

        // Colpendo da vicino il personaggio di questo PC si volta verso il nemico davanti (SNZ-356); gli altri lo vedono voltarsi col suo movimento.
        Player.Combat.Turner = new StrikeTurner(pack, play.Simulation.Content.Parameters.Combat);

        if (GetNodeOrNull<AbilityLooks>(AbilityLooks.NodeName) is null)
        {
            // Gli effetti delle abilità e dei loro stati (SNZ-374), su ogni PC.
            var looks = GameScenes.Instantiate<AbilityLooks>(AbilityLooks.Scene);
            (looks.Name, looks.Player, looks.Pack) = (AbilityLooks.NodeName, Player, pack);
            looks.Bind(play.Simulation.Content);
            AddChild(looks);
        }
    }

    // Un nemico prepara un attacco: chi sta entro la sua portata ha l'avviso finché arriva il colpo, se il nemico è fuori schermo (SNZ-94), e prende l'arma in mano.
    private void WarnOfAttack(Enemy enemy)
    {
        if (PlayerCombat.Combatant is { Health.IsDead: false } && enemy.GlobalPosition.DistanceTo(Player.GlobalPosition) <= enemy.Reach)
        {
            Marks.Show(MarkKind.Threat, enemy, enemy.WindupSeconds);
            PlayerCombat.Targeted();
        }
    }

    // Il personaggio di questo PC e le pedine degli altri, coi loro combattenti.
    private void FillFighters(System.Collections.Generic.List<FighterBody> fighters)
    {
        var own = PlayerCombat.Combatant;
        if (own is not null)
        {
            fighters.Add(new FighterBody(own, Player, Player.IsLow, Player.Impulse, Player.IsAirborne));
        }

        if (Match is not { } match || Play is not { } play)
        {
            return;
        }

        var present = match.Present;
        for (var index = 0; index < present.Count; index++)
        {
            if (match.Avatars.TryGetValue(present[index].Peer, out var pawn) && pawn is PlayerAvatar avatar
                && play.Simulation.State.Combat.TryGet(present[index].CharacterId, out var fighter) && fighter != own)
            {
                fighters.Add(new FighterBody(fighter, avatar, avatar.IsLow, avatar.Impulse, avatar.IsAirborne));
            }
        }
    }

    /// <summary>Dove si vede, su questo PC, chi combatte: il suo personaggio o la pedina di un altro; <c>null</c> se non c'è.</summary>
    public Vector3? PlaceOfFighter(Guid combatantId)
    {
        if (PlayerCombat.Combatant?.Id == combatantId)
        {
            return Player.GlobalPosition;
        }

        var present = Match?.Present.FirstOrDefault(present => present.CharacterId == combatantId);
        return present is not null && Match!.Avatars.TryGetValue(present.Peer, out var pawn) ? pawn.GlobalPosition : null;
    }

    private void ReportPlace()
    {
        if (Play is not { HasCharacter: true } play || !IsInsideTree())
        {
            return;
        }

        var position = ToCore(Player.GlobalPosition);
        var place = _places?.NameAt(Player.GlobalPosition) ?? play.LocationId;
        play.Simulation.State.Progression.MoveTo(play.CharacterId, new CharacterPlace(place, position));
        if (!IsClient && play.Carried is { } own)
        {
            // SNZ-347: chi decide segue la run del suo personaggio: nel piano comincia, fuori finisce, coi punti della classe con cui gioca.
            play.Simulation.Runs.Follow(play.CharacterId, own.CharacterClass.Id);
        }

        if (PlayerCombat.Combatant is { } combatant && play.Carried is { } carried && _itemRules is not null)
        {
            // Il livello e l'equipaggiamento di adesso nelle fonti delle statistiche (salita di livello, arma cambiata).
            combatant.MoveTo(place, position);
            combatant.Face(Player.GlobalRotation.Y); // lo scudo para ciò che ha davanti (SNZ-190)
            Player.Animator.IsArmed = carried.Equipment.Weapon is not null;
            if (carried.Equipment.Changes != _piecesShown || !ReferenceEquals(carried, _piecesOf))
            {
                // I pezzi di ciò che indossa (SNZ-209), solo quando l'equipaggiamento cambia: cercare i nodi a ogni passo allocherebbe.
                Match?.Wardrobe?.Pieces.Show(Player.GetNode<ModularRig>("Body"), carried.Equipment);
                (_piecesShown, _piecesOf) = (carried.Equipment.Changes, carried);
            }

            Player.Animator.IsDead = carried.OwnerIsDead = combatant.Health.IsDead;
            Player.Animator.IsDown = combatant.Health.IsDown;

            // In gruppo, vita e massima come le dice l'ospite, insieme: qui la massima cambia prima, e sembrerebbe una cura.
            var (health, most) = Match?.Combat?.ToldLife(combatant.Id) ?? (combatant.Health.Current, combatant.Health.Max);
            Player.Animator.ShowHealth(health, most);
            // SNZ-345: anche i potenziamenti sbloccati nell'albero della classe con cui gioca.
            var progress = play.Simulation.State.Progression.ProgressOf(play.CharacterId);
            PlayerCombatants.Refresh(combatant, _itemRules.BonusOf(carried.Equipment), carried.CharacterClass, progress.Book, ClassOf(play.Simulation.Content),
                play.Simulation.Content.Parameters.Combat.AbilitySlots);
        }
    }

    // SNZ-345: dove si trova la classe madre, per i potenziamenti del suo albero nella sottoclasse; uno per i dati, così il passo non alloca.
    private Func<ClassId, ClassDef?> ClassOf(ContentDb content)
    {
        if (_classOf is null || !ReferenceEquals(_classesOf, content))
        {
            _classesOf = content;
            _classOf = id => content.Classes.TryGet(id, out var found) ? found : null;
        }

        return _classOf;
    }

    private static CoreVector3 ToCore(Vector3 vector) => new(vector.X, vector.Y, vector.Z);
}
