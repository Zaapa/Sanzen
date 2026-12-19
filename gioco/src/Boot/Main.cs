using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Core;
using Sanzen.Core.Common;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Graphics;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Levels;
using Sanzen.Core.Net.Protocol;
using Sanzen.Core.Rules.Building;
using Sanzen.Core.Rules.Characters;
using Sanzen.Core.Rules.Crafting;
using Sanzen.Core.Rules.Inventory;
using Sanzen.Core.Rules.World;
using Sanzen.Core.Save;
using Sanzen.Core.Sim;
using Sanzen.Gameplay;
using Sanzen.Gameplay.Enemies;
using Sanzen.Gameplay.Gathering;
using Sanzen.Gameplay.Interactions;
using Sanzen.Net;
using Sanzen.UI;
using Sanzen.World;
using CoreError = Sanzen.Core.Common.Error;
using GameVersion = Sanzen.Core.Common.GameVersion;

namespace Sanzen.Boot;

/// <summary>
/// Radice della scena principale (ARCHITETTURA §7.3). Non ha regole: all'avvio compone la simulazione
/// con <see cref="GameComposition"/> dai dati di <c>res://dati/</c>, e legge i luoghi di
/// <c>res://livelli/</c> (SNZ-108); se i dati hanno errori mostra la
/// schermata con la loro lista e non entra in partita, altrimenti mostra il menu principale (T-007) in
/// <c>UiRoot</c>. «Nuova partita» apre la creazione del personaggio (T-013): con «Crea» la partita
/// nuova si salva col personaggio (<see cref="NewGame"/> di Sanzen.Core) e si apre la scena di prova del
/// movimento in <c>World</c>, come con una partita di «Continua»: è il segnaposto finché i luoghi veri non
/// prendono il suo posto. «Ospita» e «Unisciti» (T-009) passano dalla <see cref="Session"/>: Main le dà
/// l'identità del gioco (versioni e <c>contentHash</c>) e il <c>memberId</c> delle impostazioni locali, e
/// porta alla scena di prova chi entra in una partita (l'ospite con «Entra in partita», il client quando
/// l'ospite lo accoglie). Aprendo la scena le dà la sessione e i tipi di
/// entità replicate (<see cref="EntityKinds"/>): il suo <see cref="MatchSync"/> sincronizza la partita (T-010).
/// Alla sessione dà anche il relay di <c>parametri.json</c> e la chiave del gruppo delle impostazioni (R-3).
/// La versione del gioco, per il salvataggio e per l'ingresso, è una sola: <see cref="GameVersion.Current"/>.
/// Entrando in una partita (T-014) la crescita dei suoi personaggi (SNZ-348: classi ed esperienza del job) passa dal salvataggio
/// allo stato della simulazione, la scena di prova riceve il personaggio di questo PC, e
/// <see cref="SaveCampaign"/> li riscrive nel salvataggio. Il personaggio di questo PC porta nella scena di
/// prova anche il suo inventario (T-015, <see cref="InventoryScreen"/>): ogni cambio salva la partita, con
/// inventario ed equipaggiamento; la schermata legge l'esperienza del job dallo stato della simulazione (T-016)
/// e vita massima, danno e difesa dalle statistiche del combattente (T-018).
/// <para>T-011 (ARCHITETTURA §6.5, §6.6): il personaggio di ogni membro vive nella partita dell'ospite. Quando
/// questo PC apre una partita, Main la legge e la dà alla sessione con <see cref="HostedCharacters"/>, che
/// offre a ogni membro che entra il suo personaggio (o gli chiede di crearlo), tiene i rapporti dei client e
/// salva chi esce; «Entra in partita» porta l'ospite in gioco col suo personaggio. Sul client la scena di
/// prova si apre appena l'ospite lo accoglie; il personaggio arriva dall'ospite (o si crea con la schermata
/// di creazione sopra la scena, <see cref="JoinCreation"/>), e ogni suo salvataggio va all'ospite come
/// rapporto, mai sul disco del client. Chi gioca (da solo, ospitando o unendosi) ricomincia dall'ultimo punto in
/// cui era, che si salva uscendo (D-42); il personaggio nuovo comincia al campo base
/// (SNZ-24, <see cref="GamePlaces"/>). Se l'ospite lascia la partita, si torna al menu con
/// «L'ospite ha lasciato la partita».</para>
/// Registra nel log che la scena e la libreria Sanzen.Core sono caricate (la riga la cercano le prove
/// headless di strumenti/).
/// </summary>
public partial class Main : Node3D
{
    private const string DataDirectory = "res://dati";
    private const string ContentErrorsScene = "res://scenes/boot/content_errors.tscn";
    private const string MainMenuScene = "res://scenes/ui/main_menu.tscn";
    private const string TestPlayScene = "res://scenes/world/test_play.tscn";
    private const string GameMenuScene = "res://scenes/ui/game_menu.tscn";
    private const string InventoryScene = "res://scenes/ui/inventory_screen.tscn";
    private const string CraftingScene = "res://scenes/ui/crafting_screen.tscn";
    private const string BuildScene = "res://scenes/ui/build_screen.tscn";
    private const string CharacterCreationScene = "res://scenes/ui/character_creation.tscn";
    private static readonly StringName MenuAction = "menu_toggle";
    private const double LastReportSeconds = 0.25;
    private const string HostLeftNotice = "menu.main.host_left";
    private const string ServerStoppedNotice = "menu.main.server_stopped";

    // Coi comandi di prova, dopo «--»: le partite nuove cominciano nella scena di prova (SNZ-24).
    private const string TestSceneArgument = "--scena-di-prova";
    private const string LoadFailedNotice = "menu.main.load_failed";

    // Il luogo salvato di chi sta nella scena di prova.
    private const string TestPlayLocationId = "test_play";

    /// <summary>Il nodo dell'invito sulle pile a terra e sui corpi (SNZ-43), figlio della scena di prova.</summary>
    public const string ItemsInviteName = "ItemsInvite";

    private static readonly NodePath PointerPath = "PointerControl";

    /// <summary>
    /// Il punto d'inizio della scena di prova (il nodo <c>Player</c>), che col suo nome di prima usano le prove: il gioco comincia
    /// al campo base vero (SNZ-24), che è <see cref="Places"/>. Vale ancora se i luoghi letti non hanno un campo base.
    /// </summary>
    public static CharacterLocation BaseCampStart { get; } = new(TestPlayLocationId, 0f, 0f, 3f);

    // Il punto che ogni salvataggio aveva prima del rientro nell'ultimo punto (D-42): nessuno c'è mai stato,
    // perché è dentro il cubo della scena di prova.
    private static readonly CharacterLocation NeverSavedPoint = new(TestPlayLocationId, 0f, 0f, 0f);

    /// <summary>
    /// I luoghi del gioco per il rientro (D-42): il campo base e la città (SNZ-24) e, coi comandi di prova, la scena di prova.
    /// Nessun dungeon: lo daranno le loro card (T-040 e seguenti).
    /// </summary>
    public WorldPlaces Places { get; set; }

    /// <summary>Se impostato prima che la scena entri nell'albero, le partite nuove cominciano nella scena di prova: per le prove che camminano lì.</summary>
    public bool StartsInTestScene { get; set; }

    /// <summary>Se impostato prima che la scena entri nell'albero, decide i comandi di prova (<see cref="TestPlay.DebugCommandsOverride"/>).</summary>
    public bool? DebugCommandsOverride { get; set; }

    /// <summary>I file dei luoghi; se mancano si leggono quelli del gioco. Li sostituiscono le prove di livello 2.</summary>
    public IReadOnlyList<(string File, string Text)>? LevelSource { get; set; }

    /// <summary>I luoghi del gioco, letti all'avvio; <c>null</c> se i dati hanno errori.</summary>
    public LevelLibrary? Levels { get; private set; }

    /// <summary>La sorgente dei dati; se manca si leggono quelli del gioco. La sostituiscono le prove di livello 2.</summary>
    public IContentSource? ContentSource { get; set; }

    /// <summary>
    /// I tipi di entità che l'ospite fa nascere per tutti (T-010): gli oggetti a terra e il nemico di
    /// prova; i nemici veri li registrerà la loro card, e le prove di rete ci mettono i loro.
    /// </summary>
    public ReplicatedKinds EntityKinds { get; } = new();

    /// <summary>La simulazione composta all'avvio; <c>null</c> se i dati hanno errori.</summary>
    public Simulation? Simulation { get; private set; }

    /// <summary>Chi veste i personaggi (SNZ-121), coi modelli e le tinte già pronti; <c>null</c> se i dati hanno errori.</summary>
    public Wardrobe? Wardrobe { get; private set; }

    /// <summary>Le interazioni dei luoghi (SNZ-30), coi mercanti vestiti; <c>null</c> se i dati hanno errori.</summary>
    public Gameplay.Interactions.InteractionCatalog? Interactions { get; private set; }

    /// <summary>I nodi di risorse e i distruttibili dei luoghi di questo PC, e i loro segni (SNZ-34).</summary>
    public GatheringBoard Gathering { get; } = new();

    /// <summary>I fatti della simulazione per la UI (T-014: l'avviso «Livello N»).</summary>
    public GameEvents GameEvents { get; } = new();

    /// <summary>
    /// La partita in cui si sta giocando, com'era all'ultimo salvataggio; anche quella che questo PC ospita,
    /// da quando la apre. <c>null</c> nel menu; sul client, solo il personaggio di questo PC (T-011), che non
    /// si scrive mai sul disco del client.
    /// </summary>
    public Campaign? Campaign { get; private set; }

    // La partita da cui sono stati letti i depositi delle strutture (SNZ-216): solo quelli si riscrivono nel suo salvataggio.
    private Guid? _storesOf;
    private Guid? _chestsOf;

    /// <summary>Il menu principale, finché è a schermo.</summary>
    public MainMenu? Menu { get; private set; }

    /// <summary>La sessione di rete: ospitare una partita o entrare in quella di un altro.</summary>
    public Session Session => GetNode<Session>("Session");

    /// <summary>La schermata di caricamento, sopra tutto mentre una scena si prepara (SNZ-105).</summary>
    public LoadingScreen Loading => GetNode<LoadingScreen>("LoadingScreen");

    /// <summary>Il luogo in gioco: vuoto nel menu, la scena di prova dopo «Nuova partita».</summary>
    public Node3D World => GetNode<Node3D>("World");

    /// <summary>L'inventario del personaggio nella scena di prova; <c>null</c> senza personaggio (il client, per ora).</summary>
    public InventoryScreen? Inventory => World.GetChildCount() > 0 ? World.GetChild(0).GetNodeOrNull<InventoryScreen>("InventoryScreen") : null;

    /// <summary>
    /// La schermata della lavorazione del personaggio di questo PC (SNZ-27), chiusa finché qualcuno non la apre su una struttura con
    /// <see cref="CraftingScreen.Open"/>; <c>null</c> senza personaggio.
    /// </summary>
    public CraftingScreen? Crafting => World.GetChildCount() > 0 ? World.GetChild(0).GetNodeOrNull<CraftingScreen>("CraftingScreen") : null;

    /// <summary>
    /// La schermata dell'albero della classe del personaggio di questo PC (SNZ-351), chiusa finché non la apre il posto della gilda
    /// (<c>albero_classe</c>) o il comando di prova «albero»; <c>null</c> senza personaggio.
    /// </summary>
    public ClassTreeScreen? ClassTree => World.GetChildCount() > 0 ? World.GetChild(0).GetNodeOrNull<ClassTreeScreen>("ClassTreeScreen") : null;

    /// <summary>La scelta della classe della run all'altare (SNZ-350), del personaggio di questo PC; <c>null</c> senza personaggio.</summary>
    public RunClassScreen? RunClass => World.GetChildCount() > 0 ? World.GetChild(0).GetNodeOrNull<RunClassScreen>("RunClassScreen") : null;

    private const string AltarWaitName = "AltarWait";

    /// <summary>La scritta della chiamata all'altare, «in attesa di…» (SNZ-409), se la partita c'è: visibile mentre il gruppo sceglie la classe.</summary>
    public Label? AltarWait => World.GetChildCount() > 0 ? World.GetChild(0).GetNodeOrNull<Label>(AltarWaitName) : null;

    /// <summary>Il lavoro a mano (SNZ-276), che «Lavora a mano» della lavorazione comincia; <c>null</c> senza personaggio.</summary>
    public HandworkScreen? Handwork => World.GetChildCount() > 0 ? World.GetChild(0).GetNodeOrNull<HandworkScreen>("HandworkScreen") : null;

    /// <summary>
    /// La schermata della costruzione del personaggio di questo PC (SNZ-26), chiusa finché qualcuno non la apre su un lotto con
    /// <see cref="BuildScreen.Open"/>; <c>null</c> senza personaggio.
    /// </summary>
    public BuildScreen? Building => World.GetChildCount() > 0 ? World.GetChild(0).GetNodeOrNull<BuildScreen>("BuildScreen") : null;

    /// <summary>Il menu in partita (SNZ-93), da quando si è aperto la prima volta; <c>null</c> nel menu principale.</summary>
    public GameMenu? GameMenu => World.GetChildCount() > 0 ? World.GetChild(0).GetNodeOrNull<GameMenu>("GameMenu") : null;

    /// <summary>Come si chiude il gioco; se manca, davvero. La sostituiscono le prove di livello 2.</summary>
    public Action? QuitOverride { get; set; }

    /// <summary>Sul client: la creazione del personaggio sopra la scena di prova, finché è aperta (T-011).</summary>
    public CharacterCreationScreen? JoinCreation { get; private set; }

    // Ciò che il personaggio di questo PC ha addosso nella partita in corso (T-015), e di chi è.
    private CarriedItems? _carried;
    private Guid? _carriedBy;

    // SNZ-42: lo stesso, per la morte e la rinascita; e i punti accanto ai letti del campo base, trovati la prima volta che servono.
    private MatchDeaths.Own? _own;
    private List<CharacterLocation>? _beds;
    private readonly Dictionary<string, LevelPlan> _floorPlans = [];

    // T-011: il personaggio di questo PC vive nella partita dell'ospite (questo PC è un client).
    private bool _remoteCharacter;
    private MatchSync? _match;

    // SNZ-23: come cambia la luce con l'ora.
    private Daylight? _daylight;

    // SNZ-24: dove stanno i luoghi del gioco.
    private PlaceMap? _map;

    public Main() => Places = new(BaseCampStart, IsARealPlace, _ => false);

    public override void _Ready()
    {
        var coreName = typeof(AssemblyMarker).Assembly.GetName();
        GD.Print($"[Sanzen] scena principale avviata ({coreName.Name} {coreName.Version})");

        // La X della finestra la segue _Notification.
        GetTree().AutoAcceptQuit = false;
        EntityKinds.RegisterStill(GroundItem.Kind, detail => GroundItem.Create(CharacterWire.PileFromText(detail)));
        EntityKinds.RegisterStill(Corpse.Kind, detail => Corpse.Create(detail, Wardrobe, IsLying, Simulation?.Content));
        var source = ContentSource ?? new GodotContentSource(DataDirectory);
        var composed = GameComposition.Compose(source, GameEvents);
        var graphics = GraphicsReader.Load(source);
        var daylight = DaylightReader.Load(source);
        if (!composed.IsSuccess || !graphics.IsSuccess || !daylight.IsSuccess)
        {
            ShowContentErrors([.. composed.Errors, .. graphics.Errors, .. daylight.Errors]);
            return;
        }

        _daylight = daylight.Value;

        var levels = LevelLibrary.Load(LevelSource ?? LevelFiles.ReadAll(), composed.Value.Content);
        if (!levels.IsSuccess)
        {
            ShowContentErrors(levels.Errors);
            return;
        }

        // Ogni mercante dei dati ha il suo modello (SNZ-5): chi non ce l'ha è un errore nei dati, come gli altri.
        var missingModels = Gameplay.Interactions.MerchantInteraction.MissingModels(composed.Value.Content);
        if (missingModels.Count > 0)
        {
            ShowContentErrors(missingModels);
            return;
        }

        Levels = levels.Value;
        _map = new PlaceMap(Levels.All, TestPlayLocationId);
        StartsInTestScene |= TestPlay.HasDebugCommands && OS.GetCmdlineUserArgs().Contains(TestSceneArgument);
        if (!StartsInTestScene && _map.Start is { } start)
        {
            Places = Places with { BaseCamp = new CharacterLocation(start.Place, start.At.X, start.At.Y, start.At.Z) };

            // ND-01: chi era in un luogo che non è più del gioco ricomincia davanti al portale della città in cui torna il dungeon.
            var map = _map;
            if (DungeonFloorPlaces.DungeonBiome(composed.Value.Content)?.ExitTo is { } town && map.AltarOf(town) is { } altar)
            {
                Places = Places with
                {
                    Altar = new CharacterLocation(altar.Place, altar.At.X, altar.At.Y, altar.At.Z),
                    Knows = name => name == TestPlayLocationId || map.Find(name) is not null,
                };
            }
        }

        GD.Print($"[livelli] {Levels.All.Count} file letti");
        var simulation = Simulation = composed.Value;
        EntityKinds.RegisterStill(TestDummy.Kind, detail => TestDummy.Create(detail, simulation, GameEvents, TestPlayLocationId, gone => _match?.RemoveEntity(gone)));
        EntityKinds.RegisterMoving(Enemy.Kind, detail => Enemy.Create(detail, simulation, GameEvents, _match is not { IsClient: true }, gone => _match?.RemoveEntity(gone)));
        EntityKinds.RegisterStill(GatheringMark.EntityKind, detail => GatheringMark.Create(detail, Gathering, simulation));
        GD.Print($"[Sanzen] dati di gioco caricati (contentHash {Levels.ContentHash})");
        GD.Print($"[Sanzen] parametri: player.maxHealth = {Simulation.Content.Parameters.Player.MaxHealth}");
        GD.Print($"[Sanzen] difficoltà per giocatori: {Simulation.Content.Difficulty.PerPlayers.Count} righe, {Simulation.Content.Difficulty.Density.Count} fasce di piani");
        PrepareSession(Levels.ContentHash, graphics.Value);
        var began = Time.GetTicksMsec();
        Wardrobe = new Wardrobe(simulation.Content);
        Wardrobe.Prepare();
        Interactions = GameComposition.Interactions(
            simulation.Content,
            structure => Crafting?.Open(structure),
            plot => Building?.Open(plot),
            Gathering,
            talk: npc => Dialogue?.Open(npc) == true,
            openQuests: () => QuestBoard?.Open(),
            openClassTree: () => ClassTree?.Open());
        GD.Print($"[vestiti] {Wardrobe.Tints.Count} materiali tinti pronti in {Time.GetTicksMsec() - began} ms");
        Session.Relay = Simulation.Content.Parameters.Relay;
        if (ServerOptions.IsRequested(OS.GetCmdlineUserArgs()))
        {
            // Il server dedicato (SNZ-291): niente menu, la partita si apre da sé.
            StartServer();
        }
        else
        {
            ShowMenu(Simulation);
        }

        StyleSamples.CheckIfAsked(this);
    }

    /// <summary>Lascia il menu e apre la scena di prova (segnaposto di «Nuova partita» e «Continua»).</summary>
    public void StartTestPlay() => OpenOrReturn(OpenTestPlay);

    /// <summary>
    /// Entra nella partita <paramref name="campaign"/>: la crescita di ogni suo personaggio
    /// passa allo stato della simulazione, poi la scena di prova, col personaggio
    /// <paramref name="characterId"/> se è di questo PC (senza, la scena non ha personaggio).
    /// </summary>
    public void EnterCampaign(Campaign campaign, Guid? characterId)
    {
        ArgumentNullException.ThrowIfNull(campaign);
        if (Simulation is null || World.GetChildCount() > 0)
        {
            return;
        }

        OpenOrReturn(() =>
        {
            OpenTestPlay();
            BindLocal(campaign, characterId);
        });
    }

    // La scena di prova coi suoi campioni c'è solo coi comandi di prova: senza, chi era lì ricomincia dal campo base (SNZ-24). Un luogo
    // da provare c'è solo col suo parametro, che ci riporta da sé (SNZ-131).
    private bool IsARealPlace(CharacterLocation at) => at.LocationId == TestPlayLocationId
        ? (DebugCommandsOverride ?? TestPlay.HasDebugCommands) && at != NeverSavedPoint && !LevelTrial.Covers(at.X) && _map?.At(at.X) is null
        : _map?.Contains(at.LocationId, new(at.X, at.Y, at.Z)) == true && HasFloor(at);

    // SNZ-114: un punto salvato dove il pavimento non c'è più (un aggiornamento ha cambiato il luogo) non è un posto da cui ricominciare:
    // si cadrebbe senza fine. Senza i livelli letti vale com'era.
    private bool HasFloor(CharacterLocation at)
    {
        if (Levels is null)
        {
            return true;
        }

        if (!_floorPlans.TryGetValue(at.LocationId, out var plan))
        {
            _floorPlans[at.LocationId] = plan = Levels.PlanOf(at.LocationId);
        }

        return LevelFloors.HasUnder(plan, new(at.X, at.Y, at.Z));
    }

    /// <summary>Il punto del mondo di un posto salvato.</summary>
    public Vector3 PointOf(CharacterLocation at) =>
        _map?.PointOf(at.LocationId, new(at.X, at.Y, at.Z)) is { } point ? new Vector3(point.X, point.Y, point.Z) : new Vector3(at.X, at.Y, at.Z);

    // Come si salva un punto del mondo.
    private CharacterLocation LocationOf(System.Numerics.Vector3 point) =>
        _map?.LocationOf(point) is var (place, at) ? new CharacterLocation(place, at.X, at.Y, at.Z) : new CharacterLocation(TestPlayLocationId, point.X, point.Y, point.Z);

    // Un luogo che si apre mentre si gioca: la schermata è già a schermo quando comincia a costruirsi.
    private void OpenUnderLoading(Action open) => OpenUnderLoading(open, null);

    private void OpenUnderLoading(Action open, string? placeKey) => OpenOrReturn(() =>
    {
        Loading.Cover(placeKey);
        open();
        Prepare(World.GetChild<TestPlay>(0));
    });

    // Qualunque cosa vada storta aprendo un luogo, non si resta su «Caricamento…» né in un luogo a metà: si torna al menu,
    // con l'avviso, e la partita su disco resta com'era.
    private void OpenOrReturn(Action open)
    {
        try
        {
            open();
        }
        catch (Exception problem)
        {
            GD.PrintErr($"[Sanzen] il luogo non si è aperto: {problem}");
            Session.Leave();
            ReturnToMenu(LoadFailedNotice);
            Loading.Uncover();
        }
    }

    /// <summary>
    /// La partita in corso e, se c'è, il personaggio di questo PC nella scena di prova già aperta, nell'ultimo
    /// punto in cui era (D-42): la strada è una sola per chi gioca da solo, per l'ospite e per il client.
    /// </summary>
    /// <param name="campaign">La partita.</param>
    /// <param name="characterId">Il personaggio di questo PC, se c'è.</param>
    /// <param name="offeredProtection">Sul client, i secondi senza danni decisi dall'ospite.</param>
    private void BindLocal(Campaign campaign, Guid? characterId, double? offeredProtection = null)
    {
        var simulation = Simulation!;
        if (campaign.Characters.FirstOrDefault(character => character.CharacterId == characterId) is { } mine)
        {
            campaign = MemberCharacters.Arrive(campaign, mine.MemberId, Places);
        }

        var local = campaign.Characters.FirstOrDefault(character => character.CharacterId == characterId);
        Campaign = campaign;
        if (!_remoteCharacter)
        {
            // Il tempo riprende da dov'era e lo decide questo PC (SNZ-23). Un client non sa l'ora finché non gliela dice l'ospite.
            simulation.State.Calendar.Decide(campaign.Time.GameDay, campaign.Time.MinuteOfDay, campaign.Time.TotalGameMinutes);

            // Le strutture del campo base le decide questo PC, dalla partita (SNZ-26); un client le sa dall'ospite.
            _match?.BaseCamp?.Load(campaign);

            // La mappa del gruppo nei dungeon la scrive questo PC, dalla partita (SNZ-243); un client la sa dall'ospite.
            _match?.DungeonMap?.Load(campaign);
        }

        foreach (var character in campaign.Characters)
        {
            TrackSaved(simulation, character);
        }

        if (!_remoteCharacter)
        {
            // I diari delle quest (SNZ-367) li tiene chi decide; un client sa il suo dall'ospite.
            LoadQuests(simulation, campaign);
        }

        if (!_remoteCharacter && _match?.Items is { Stores: { } stores } hosted && _storesOf != campaign.CampaignId)
        {
            // I depositi delle strutture (SNZ-216) li tiene chi decide: si rileggono dalla partita una volta, poi vivono nella scena.
            if (StoredItems.Load(stores, campaign.StructureStores ?? []) > 0)
            {
                GD.PrintErr("[Sanzen] un deposito salvato non sta nella sua griglia: resta com'era");
            }

            // SNZ-275: i lavori a mano rimasti aperti dopo la colata si chiudono come un Comune nel deposito, ora che c'è.
            hosted.CloseSavedHandwork(campaign.OpenHandwork ?? []);
            _storesOf = campaign.CampaignId;
        }

        if (!_remoteCharacter && _match?.Items is { Chests: { } chests } && _chestsOf != campaign.CampaignId)
        {
            // Le casse (SNZ-241) come i depositi: le tiene chi decide, rilette dalla partita una volta.
            if (StoredItems.Load(chests, campaign.Chests ?? [], simulation.Content) > 0)
            {
                GD.PrintErr("[Sanzen] una cassa salvata non sta nella sua griglia: resta com'era");
            }

            _chestsOf = campaign.CampaignId;
        }

        _carried = local is null ? null : new CarriedItems(local, simulation.Content);
        _carriedBy = local?.CharacterId;
        if (local is null && BindServerScene(campaign))
        {
            return;
        }

        if (local is null || _carried is null || World.GetChildCount() == 0 || World.GetChild(0) is not TestPlay testPlay)
        {
            return;
        }

        var start = local.Location;
        var body = testPlay.Player.GetNode<ModularRig>("Body");
        Wardrobe?.Dress(body, local.Appearance);
        if (_match is not { IsClient: true, IsPlaced: true })
        {
            // Su un client, da quando l'ospite ha detto dove comincia, lo mette lui: col gruppo in un luogo di prova non è il punto salvato (SNZ-130).
            testPlay.Player.GlobalPosition = PointOf(start);
        }

        if (Wardrobe is { } wardrobe)
        {
            // SNZ-352: la classe addosso, con le armi, solo dove vale; fuori dal dungeon il personaggio non ha armi.
            wardrobe.ClassKitAt = testPlay.ClassKitAt;
            wardrobe.WearInPlace(body, local.CharacterClass.Value);
        }

        testPlay.Places?.Follow();
        var protection = offeredProtection ?? MemberCharacters.ProtectionSeconds(start, Places, simulation.Content.Parameters.Dungeon);
        testPlay.Bind(new LocalPlay(simulation, GameEvents, local.CharacterId, start.LocationId, SaveCampaign, _match!.Combat!, _carried, protection));
        _own = new MatchDeaths.Own(local.CharacterId, testPlay.Player, _carried);
        ShowInventory(_carried, local.CharacterId, rig =>
        {
            Wardrobe?.Dress(rig, local.Appearance);
            Wardrobe?.Outfits.Wear(rig, (_carried?.CharacterClass.Id ?? local.CharacterClass).Value); // SNZ-350: la classe della run di adesso
        });
        ShowCrafting(_carried);
        ShowClassTree(local.CharacterId);
        ShowRunClass(testPlay, local.CharacterId);
        ShowBuilding(_carried);
        ShowDialogue(local);
        ShowQuests();

        // Sull'ospite: chi è già dentro sa che c'è anche il suo personaggio.
        _match?.AnnouncePresent();
    }

    /// <summary>
    /// <c>interact</c> sulle pile a terra e sui corpi a portata (SNZ-43): un invito che sceglie insieme a quelli dei luoghi. Su una pila la
    /// raccoglie, su un corpo apre la sua lista nella schermata dell'inventario.
    /// </summary>
    private void AddItemsInvite(TestPlay testPlay, InventoryScreen screen, MatchItems items)
    {
        items.OwnIsDown = () => testPlay.PlayerCombat.IsDown;
        if (Interactions is not { } interactions)
        {
            return;
        }

        var invite = GameScenes.Instantiate<InteractionInvite>(InteractionInvite.Scene);
        invite.Name = ItemsInviteName;
        invite.Nearby = new ItemsInReach(items.InReach, items.PickUp, screen.OpenCorpse).Spots;
        (invite.Player, invite.Camera, invite.Reach) = (testPlay.Player, testPlay.Camera, interactions.Reach);
        PointerControl? pointer = null;
        // Da KO non si fruga né si raccoglie (SNZ-203).
        invite.CanAct = () => !screen.Visible && !testPlay.PlayerCombat.IsDead && !testPlay.PlayerCombat.IsDown
            && (GodotObject.IsInstanceValid(pointer) ? pointer : pointer = testPlay.GetNodeOrNull<PointerControl>(PointerPath)) is not { IsScreenOpen: true };
        testPlay.AddChild(invite);
    }

    /// <summary>L'inventario del personaggio di questo PC nella scena di prova: ogni cambio salva la partita.</summary>
    private void ShowInventory(CarriedItems carried, Guid characterId, Action<ModularRig> dressAvatar)
    {
        var content = Simulation!.Content;
        var screen = GameScenes.Instantiate<InventoryScreen>(InventoryScene);
        var progression = Simulation.State.Progression;
        var testPlay = World.GetChild<TestPlay>(0);
        screen.Setup(
            new ItemRules(content.Items, content.Parameters.Inventory, Guid.NewGuid),
            carried,
            content,
            () => progression.ProgressOf(characterId),
            testPlay.PlayerCombat.Combatant!.Stats);
        screen.Quick = testPlay.PlayerCombat.Quick;
        testPlay.Hud.RomboCovered = () => IsInstanceValid(screen) && screen.Visible;
        screen.DressAvatar = dressAvatar;
        screen.ShowPieces = (rig, equipment) => Wardrobe?.Pieces.Show(rig, equipment);
        screen.WalkInput = testPlay.Player.TakeMoveInput;
        if (_match?.Items is { } items)
        {
            screen.Exchange = items;
            screen.Companions = items;
            screen.ChestExchange = items;
            AddItemsInvite(testPlay, screen, items);

            // SNZ-241: «Apri la cassa» apre la sua griglia accanto allo zaino.
            Action<string> openChest = key =>
            {
                if (IsInstanceValid(screen))
                {
                    screen.OpenChest(key);
                }
            };
            Gathering.Opened += openChest;
            screen.TreeExiting += () => Gathering.Opened -= openChest;
        }

        screen.Changed += () =>
        {
            var saved = SaveCampaign();
            if (!saved.IsSuccess)
            {
                screen.ShowMessage(saved.Errors[0].Code);
            }
        };
        testPlay.AddChild(screen);
        GD.Print($"[Sanzen] inventario del personaggio {characterId:D} pronto ({carried.Inventory.Slots.Count} posti)");
    }

    private static StructureStores NewStores(ContentDb content) => new(content.Structures, id => content.Items.Get(id).Size);

    // SNZ-241: una cassa del dungeon si riempie dalla tabella del suo piano e si azzera alla settimana nuova; altrove resta vuota e com'è.
    private static (IReadOnlyList<BiomeLootDef> Table, long? Week) ChestFillOf(ContentDb content, string place)
    {
        var biome = DungeonFloorPlaces.DungeonBiome(content);
        return (ChestFill.TableOf(content, biome, place), ChestFill.IsDungeon(biome, place) ? DungeonFloorPlaces.Week : null);
    }

    /// <summary>La schermata della lavorazione (SNZ-27), chiusa: la apre chi offre una struttura, e decide <see cref="MatchItems"/>.</summary>
    private void ShowCrafting(CarriedItems carried)
    {
        if (_match?.Items is not { Crafting: { } crafting } items)
        {
            return;
        }

        var screen = GameScenes.Instantiate<CraftingScreen>(CraftingScene);
        var content = Simulation!.Content;
        screen.Setup(crafting, new ItemRules(content.Items, content.Parameters.Inventory, Guid.NewGuid), content, carried);
        screen.Work = items;
        var testPlay = World.GetChild<TestPlay>(0);
        testPlay.AddChild(screen);

        // SNZ-276: il lavoro a mano, in prima persona, dalla stessa schermata; e le pose di chi lavora, viste da fuori.
        HandworkScreen? handwork = null;
        if (items.HandworkRules is { } handworkRules && _match is { } match)
        {
            screen.Handwork = items;
            handwork = GameScenes.Instantiate<HandworkScreen>(HandworkScreen.Scene);
            testPlay.AddChild(handwork);
            handwork.Setup(items, handworkRules, content, carried, testPlay.Player, testPlay.Camera, () => testPlay.GetNodeOrNull<LevelTrial>("LevelTrial")?.Level is { } trial && testPlay.Places?.Current is null ? trial : testPlay.Places?.Level ?? testPlay.GetNodeOrNull<LevelTrial>("LevelTrial")?.Level);
            screen.HandworkRequested += handwork.Ask;
            handwork.Refused += screen.ShowRefusal;
            handwork.Entered += screen.Close;
            var watch = new HandworkWatch(items, content, peer => match.Avatars.GetValueOrDefault(peer), handwork.TakeTools);
            handwork.TreeExiting += watch.Stop;
        }

        // SNZ-253: aperta la lavorazione, il rombo dell'HUD non si vede, come con l'inventario; torna alla chiusura.
        var covered = testPlay.Hud.RomboCovered;
        testPlay.Hud.RomboCovered = () => (covered?.Invoke() ?? false) || (IsInstanceValid(screen) && screen.Visible)
            || (handwork is not null && IsInstanceValid(handwork) && handwork.Visible);

        // E non si vedono la barra della vita e, sotto, quella della stamina (la colonna Bars); tornano alla chiusura.
        var hud = testPlay.Hud;
        // SNZ-276: anche mentre si lavora a mano, che apre la sua schermata mentre la lavorazione si chiude.
        void ShowBars()
        {
            if (IsInstanceValid(hud))
            {
                hud.Bars.Visible = !screen.Visible && !(handwork is not null && IsInstanceValid(handwork) && handwork.Visible);
            }
        }

        screen.VisibilityChanged += ShowBars;
        if (handwork is not null)
        {
            handwork.VisibilityChanged += ShowBars;
        }
    }

    /// <summary>
    /// La schermata dell'albero della classe (SNZ-351), chiusa: la apre il posto della gilda o il comando di prova «albero». Lo sblocco lo
    /// chiede a <see cref="MatchClasses"/>, e decide chi decide; la schermata segue il libro del personaggio nella crescita di questo PC.
    /// </summary>
    private void ShowClassTree(Guid characterId)
    {
        if (_match?.Classes is not { } classes)
        {
            return;
        }

        var screen = GameScenes.Instantiate<ClassTreeScreen>(ClassTreeScreen.Scene);
        var progression = Simulation!.State.Progression;
        var testPlay = World.GetChild<TestPlay>(0);
        var devices = testPlay.Player.Devices;
        screen.Setup(Simulation.Content, () => progression.ProgressOf(characterId).Book, () => devices.Active);
        screen.UnlockRequested += classes.RequestUnlock;
        // SNZ-351: la configurazione della classe, i posti delle abilità della run.
        screen.SlotRequested += classes.RequestSlot;
        Action<string?> slotAnswered = code =>
        {
            if (IsInstanceValid(screen))
            {
                screen.ShowSlotAnswer(code);
            }
        };
        classes.SlotAnswered += slotAnswered;
        screen.TreeExiting += () => classes.SlotAnswered -= slotAnswered;
        Action<ClassNodeAnswer> answered = answer =>
        {
            if (IsInstanceValid(screen))
            {
                screen.ShowAnswer(answer);
            }
        };
        classes.Answered += answered;
        screen.TreeExiting += () => classes.Answered -= answered;
        testPlay.AddChild(screen);

        // Aperta l'albero, come con la lavorazione, non si vedono il rombo dell'HUD e le barre; tornano alla chiusura.
        var covered = testPlay.Hud.RomboCovered;
        testPlay.Hud.RomboCovered = () => (covered?.Invoke() ?? false) || (IsInstanceValid(screen) && screen.Visible);
        var hud = testPlay.Hud;
        var barsBefore = true;
        screen.VisibilityChanged += () =>
        {
            if (!IsInstanceValid(hud))
            {
                return;
            }

            if (screen.Visible)
            {
                barsBefore = hud.Bars.Visible;
                hud.Bars.Visible = false;
            }
            else
            {
                hud.Bars.Visible = barsBefore;
            }
        };
    }

    /// <summary>La schermata della costruzione (SNZ-26), chiusa: la apre un lotto libero, e decide <see cref="MatchItems"/>.</summary>
    private void ShowBuilding(CarriedItems carried)
    {
        if (_match?.Items is not { Building: { } building, BaseCamp: { } baseCamp } items)
        {
            return;
        }

        var screen = GameScenes.Instantiate<BuildScreen>(BuildScene);
        screen.Setup(building, baseCamp.Built, Simulation!.Content, carried);
        screen.Work = items;
        baseCamp.Changed += screen.OnBuiltChanged;
        screen.TreeExiting += () => baseCamp.Changed -= screen.OnBuiltChanged;
        World.GetChild<TestPlay>(0).AddChild(screen);
    }

    /// <summary>
    /// Salva la partita in cui si sta giocando, con la crescita che i suoi personaggi hanno ora
    /// nello stato della simulazione (T-014) e l'inventario e l'equipaggiamento del personaggio di questo PC
    /// (T-015), che è salvato nel punto in cui si trova (D-42), col giorno e l'ora di adesso (SNZ-23). Gli altri campi restano quelli dell'ultimo
    /// salvataggio.
    /// </summary>
    public Result<Campaign> SaveCampaign()
    {
        if (Simulation is null || Campaign is null)
        {
            throw new InvalidOperationException("Nessuna partita in corso da salvare.");
        }

        var progression = Simulation.State.Progression;

        // SNZ-367: il diario delle quest di ogni personaggio lo scrive chi lo tiene, chi decide; su un client la simulazione non ne ha.
        var current = Campaign with
        {
            Time = TimeNow(Campaign),
            Characters = Campaign.Characters
                .Select(character => progression.Characters.Contains(character.CharacterId)
                    ? character with
                    {
                        JobExperience = progression.ProgressOf(character.CharacterId).JobExperience,
                        Classes = ClassBooks.ToSave(progression.ProgressOf(character.CharacterId).Book),
                        Run = ClassBooks.ToSave(Simulation.State.Runs.Of(character.CharacterId)),
                    }
                    : character)
                .Select(character => _carried is not null && character.CharacterId == _carriedBy ? _carried.WriteTo(character) with { Location = PlaceNow(character) } : character)
                .Select(character => Simulation.State.Quests.JournalOf(character.CharacterId) is { } journal ? character with { Quests = QuestDiaries.ToSave(journal) } : character)
                .ToList(),
            // I depositi (SNZ-216) li scrive chi li tiene, se sono quelli di questa partita.
            StructureStores = !_remoteCharacter && _storesOf == Campaign.CampaignId && _match?.Items?.Stores is { } stores ? StoredItems.ToSave(stores) : Campaign.StructureStores,
            Chests = !_remoteCharacter && _chestsOf == Campaign.CampaignId && _match?.Items?.Chests is { } chests ? StoredItems.ToSave(chests) : Campaign.Chests,
            // SNZ-275: il lavoro a mano aperto dopo la colata lo tiene chi decide, coi depositi.
            OpenHandwork = !_remoteCharacter && _storesOf == Campaign.CampaignId && _match?.Items is { } items ? items.OpenHandworkToSave() : Campaign.OpenHandwork,
        };
        if (_remoteCharacter)
        {
            // Il personaggio di questo PC vive nella partita dell'ospite (T-011): lo si dice all'ospite, che lo
            // salva; sul disco di questo PC niente.
            if (current.Characters.FirstOrDefault(character => character.CharacterId == _carriedBy) is { } mine)
            {
                Session.ReportCharacter(CharacterWire.ToNet(mine), _match?.Items?.Applied ?? 0, _match?.Items?.Spilled ?? []);
            }

            Campaign = current;
            return Result<Campaign>.Success(current);
        }

        var saved = Store(Simulation.Content).Save(current, DateTimeOffset.Now);
        if (saved.IsSuccess)
        {
            Campaign = saved.Value;
        }
        else
        {
            GD.PrintErr($"[Sanzen] partita non salvata: {string.Join("; ", saved.Errors)}");
        }

        return saved;
    }

    /// <summary>
    /// Il gioco si chiude: se il personaggio di questo PC non è dove dice l'ultimo salvataggio, o è passato del tempo (SNZ-23), la
    /// partita si salva, così «Continua» ricomincia da lì (D-42). L'ospite l'ha già salvata chiudendo la sessione.
    /// </summary>
    public override void _ExitTree()
    {
        // Il server dedicato che il sistema chiude per un'altra via: salva come allo spegnimento (SNZ-292).
        SaveServerOnExit();
        if (!_remoteCharacter && Campaign?.Characters.FirstOrDefault(character => character.CharacterId == _carriedBy) is { } mine
            && (PlaceNow(mine) != mine.Location || TimeNow(Campaign) != Campaign.Time))
        {
            SaveCampaign();
        }

        Simulation?.State.Calendar.Stop();
    }

    /// <summary>
    /// La X della finestra fa la strada di «Esci dal gioco» del menu in partita, ma senza chiedere niente: chiude
    /// anche se la partita non si salva.
    /// </summary>
    public override void _Notification(int what)
    {
        if (what != NotificationWMCloseRequest)
        {
            return;
        }

        try
        {
            SaveBeforeLeaving();
        }
        finally
        {
            Quit();
        }
    }

    /// <summary>
    /// Esc o Start mentre si gioca, senza una schermata aperta. Da aperto il menu risponde da sé, anche col gioco fermo.
    /// </summary>
    public override void _UnhandledInput(InputEvent @event)
    {
        if (World.GetChildCount() > 0 && @event.IsActionPressed(MenuAction) && GetViewport().GuiGetFocusOwner()?.IsVisibleInTree() != true)
        {
            GetViewport().SetInputAsHandled();
            OpenGameMenu();
        }
    }

    /// <summary>
    /// Apre il menu in partita. Nasce qui la prima volta, e non entrando nella scena: il client che si unisce ha già
    /// il fotogramma più lungo, e ogni millisecondo in più ritarda i primi stati degli altri (test-sync).
    /// </summary>
    public void OpenGameMenu()
    {
        if (World.GetChildCount() == 0)
        {
            return;
        }

        if (GameMenu is null)
        {
            var menu = GameScenes.Instantiate<GameMenu>(GameMenuScene);
            menu.Session = Session;
            menu.Save = SaveBeforeLeaving;
            menu.ReturnRequested += LeaveToMenu;
            menu.QuitRequested += Quit;
            World.GetChild(0).AddChild(menu);
        }

        GameMenu!.Open();
    }

    private string? SaveBeforeLeaving() =>
        World.GetChildCount() > 0 && Campaign is not null && SaveCampaign() is { IsSuccess: false } failed ? failed.Errors[0].Code : null;

    // Dove si trova ora il personaggio di questo PC: lo dice la scena alla simulazione a ogni passo. Da morto è già al letto (SNZ-42):
    // chi esce mentre aspetta di rinascere rientra rinato.
    private CharacterLocation PlaceNow(CampaignCharacter mine) =>
        Simulation!.State.Deaths.IsWaiting(mine.CharacterId) ? BedOf(mine.CharacterId)
        : Simulation.State.Progression.PlaceOf(mine.CharacterId) is { } place
            ? LocationOf(place.Position)
            : mine.Location;

    /// <summary>
    /// Dove rinasce un personaggio (SNZ-42): accanto a un letto del campo base (<see cref="BedSpots"/>), uno per personaggio nell'ordine della
    /// partita, finché ce ne sono; senza letti, dove comincia il personaggio nuovo.
    /// </summary>
    public CharacterLocation BedOf(Guid characterId)
    {
        _beds ??= FindBeds();
        if (_beds.Count == 0)
        {
            return Places.BaseCamp;
        }

        var index = Campaign?.Characters.Select(character => character.CharacterId).ToList().IndexOf(characterId) ?? 0;
        return _beds[Math.Max(0, index) % _beds.Count];
    }

    private List<CharacterLocation> FindBeds()
    {
        var movement = ProvisionalParameters.LoadMovement();
        if (Levels is null || Simulation is null || !movement.IsSuccess || _map?.All.FirstOrDefault(place => place.Level.Kind == LevelKind.BaseCamp) is not { } camp)
        {
            return [];
        }

        var clearance = Simulation.Content.Parameters.Death.BedClearance;
        return [.. BedSpots.Of(Levels.PlanOf(camp.Name), clearance, movement.Value.StandHeight).Select(spot => new CharacterLocation(camp.Name, spot.X, spot.Y, spot.Z))];
    }

    // Se il personaggio è ancora a terra, morto: il suo corpo non si vede, perché è lui (SNZ-42). Così il nemico che muore, finché c'è
    // il suo combattente, cioè finché fa l'animazione della morte (SNZ-214).
    private bool IsLying(Guid characterId) =>
        (_own is { } own && own.CharacterId == characterId && own.Player.IsDead) || _match?.Combat?.PawnOf(characterId) is { IsDead: true }
        || (Simulation is { } simulation && simulation.State.Combat.TryGet(characterId, out var fighter) && fighter.Team == Sanzen.Core.Rules.Combat.CombatTeam.Enemies);

    // Il giorno e l'ora di adesso (SNZ-23): quelli del calendario, se il tempo lo decide questo PC.
    private CampaignTime TimeNow(Campaign campaign) =>
        Simulation!.State.Calendar is { IsDeciding: true } calendar ? new CampaignTime(calendar.Day, calendar.MinuteOfDay, calendar.TotalGameMinutes) : campaign.Time;

    private void OpenTestPlay()
    {
        // Due pressioni nello stesso fotogramma (mouse e controller insieme) aprono una scena sola.
        if (World.GetChildCount() > 0)
        {
            return;
        }

        // Subito a schermo, prima di ciò che blocca il gioco: caricare la scena e disegnarla la prima volta (SNZ-105).
        Loading.Cover();
        if (Menu is not null)
        {
            Menu.GetParent().RemoveChild(Menu);
            Menu.QueueFree();
            Menu = null;
        }

        var testPlay = GameScenes.Instantiate<TestPlay>(TestPlayScene);
        testPlay.Levels = Levels;
        testPlay.Daylight = _daylight;
        testPlay.Interactions = Interactions;
        testPlay.UnderLoading = OpenUnderLoading;
        testPlay.UnderLoadingTitled = OpenUnderLoading;
        testPlay.DebugCommandsOverride = DebugCommandsOverride;
        if (Simulation is not null)
        {
            testPlay.Dummies = new TrainingDummies(Simulation, GameEvents, testPlay.PlaceOfFighter);
            // SNZ-244: le schegge di ciò che si rompe, su ogni PC.
            var bursts = GameScenes.Instantiate<ShatterBursts>(ShatterBursts.Scene);
            (bursts.Name, bursts.Board, bursts.Content) = (ShatterBursts.NodeName, Gathering, Simulation.Content);
            testPlay.AddChild(bursts);
        }

        GamePlaces? places = null;
        if (_map is { } map)
        {
            testPlay.AddChild(places = new GamePlaces { Name = GamePlaces.NodeName, Map = map, Open = (place, open) => OpenUnderLoading(open, GamePlaces.NameKey(place)) });
            testPlay.Player.Position = PointOf(Places.BaseCamp);
        }

        if (testPlay.GetNodeOrNull<MatchSync>("Match") is { } match)
        {
            match.Session = Session;
            match.Kinds = EntityKinds;
            match.Wardrobe = Wardrobe;
            match.Places = places;
            if (Simulation is { } simulation)
            {
                match.Faces = new MatchFaces(match, simulation.Content);
                match.ItemPickedUp += match.Faces.ShowPickUp;
                match.Clock = new MatchClock(match, simulation, () => _carried is not null);
                var rules = new ItemRules(simulation.Content.Items, simulation.Content.Parameters.Inventory, Guid.NewGuid);
                // SNZ-26: le strutture si costruiscono sui lotti del campo base.
                var camp = _map?.All.FirstOrDefault(place => place.Level.Kind == LevelKind.BaseCamp);
                match.BaseCamp = new MatchBaseCamp(match, simulation.Content, () => Campaign, campaign => CommitHosted(campaign, false))
                {
                    Place = camp?.Name,
                    Plots = camp is null ? [] : [.. Plots.Of(camp.Level.Markers).Select(Plots.IdOf)],
                    PlotMarkers = camp is null ? [] : Plots.Of(camp.Level.Markers),
                    Locate = point => _map is { } map && map.At(point.X) is { } place ? (place.Name, point - (place.CornerX * Vector3.Right)) : (null, point),
                };
                match.DungeonMap = new MatchDungeonMap(match, () => Campaign, campaign => CommitHosted(campaign, false));
                // SNZ-345: lo sblocco dei nodi dell'albero della classe lo decide chi decide, sulla crescita della simulazione, e salva.
                match.Classes = new MatchClasses(match, GameEvents, simulation.Content, simulation.State.Progression, () => _carried?.CharacterId, SaveCampaign);
                // SNZ-350: la classe della run, scelta all'altare, la decide chi decide.
                DecideRunClasses(match, match.Classes, simulation);
                // SNZ-347: a fine run, «‹Classe›: +N punti» nel banner in alto, a chi gioca quel personaggio.
                match.Classes.RunEnded += notice => ClassRunText.Show(testPlay.LevelNotice, notice);
                // SNZ-367: la bacheca della gilda la decide chi decide, sui diari della simulazione, e salva; la settimana è quella del dungeon.
                var quests = match.Quests = new MatchQuests(match, simulation, () => _carried?.CharacterId,
                    id => Campaign?.Characters.FirstOrDefault(character => character.CharacterId == id)?.CharacterClass, () => DungeonFloorPlaces.Week, SaveCampaign);
                GameEvents.QuestsCounted += quests.OnCounted;
                testPlay.TreeExiting += () => GameEvents.QuestsCounted -= quests.OnCounted;
                match.Items = new MatchItems(match, rules, () => _carried, SaveCampaign)
                {
                    Crafting = new CraftingRules(simulation.Content.Recipes, rules, Guid.NewGuid, simulation.Events.Publish),
                    HandworkRules = new HandworkRules(simulation.Content.Parameters.Crafting),
                    ItemDefs = simulation.Content.Items,
                    Stores = NewStores(simulation.Content),
                    Building = new BuildingRules(simulation.Content.Structures, rules),
                    BaseCamp = match.BaseCamp,
                    Chests = new Chests(rules, id => simulation.Content.Items.Get(id).Size),
                    Board = Gathering,
                    ChestFillOf = place => ChestFillOf(simulation.Content, place),
                    ChestReach = ((float)simulation.Content.Parameters.Interaction.Reach, (float)simulation.Content.Parameters.Combat.RemoteReachTolerance),
                    Deposits = new ChestDeposits(rules, simulation.Content.Items),
                };
                // SNZ-254: arrivati nel luogo della grande cassa, un avviso piccolo per oggetto dice che cosa vi è andato da solo (SNZ-269).
                testPlay.Toasts.Parameters = simulation.Content.Parameters.Toasts;
                match.Items.Deposited += notice => testPlay.Toasts.Show(DepositToasts.Of(notice));
                _chestsOf = null;
                match.StoreStructures = [.. simulation.Content.Structures.All.Where(structure => structure.Store is not null).Select(structure => structure.Id)];
                _storesOf = null;
                if (places is not null && camp is not null)
                {
                    var baseCamp = match.BaseCamp;
                    places.BuiltOn = baseCamp.BuildingsOn;
                    void ShowPlots() => places.CanBuild = match.Items?.Building is not { } rules || rules.Choices(baseCamp.Built).Count > 0;
                    ShowPlots();
                    baseCamp.Changed += () =>
                    {
                        if (IsInstanceValid(places))
                        {
                            ShowPlots();
                            places.Rebuild(camp.Name);
                        }
                    };
                }
                match.Combat = new MatchCombat(match, simulation, GameEvents, rules, () => _carried, TestPlayLocationId,
                    character => MemberCharacters.ProtectionSeconds(character.Location, Places, simulation.Content.Parameters.Dungeon), SaveCampaign);
                // SNZ-297: un'abilità che l'ospite non accetta per la stamina ha lo stesso segno di quella che non parte qui.
                match.Combat.Refused += (_, code) => testPlay.ShowAbilityRefusal(code);
                // Il luogo del proprio corpo non è chiuso a nessuno finché non c'è il blocco del morto (SNZ-44).
                var spots = new MatchDeaths.Places(BedOf, PointOf, at => LocationOf(new(at.X, at.Y, at.Z)), place => Places.IsDungeon(place), (_, _) => false);
                match.Deaths = new MatchDeaths(match, simulation, GameEvents, () => _own, new(() => Campaign, (campaign, save) => CommitHosted(campaign, save)), spots);
                match.Leftovers = new MatchLeftovers(match, () => Campaign, campaign => CommitHosted(campaign, true), () => PointOf(Places.BaseCamp));
                match.Gathering = new MatchGathering(match, Gathering, simulation, GameEvents, () => Campaign, CommitHosted) { Items = match.Items };
                match.Falls = new MatchFalls(match, simulation, () => _own, spots, () => PointOf(Places.BaseCamp), () => SaveCampaign());
                var pointer = testPlay.GetNodeOrNull<PointerControl>("PointerControl");
                var view = new MatchKnockouts.View(testPlay.Player, testPlay.Camera, () => pointer is not { IsScreenOpen: true });
                match.Knockouts = new MatchKnockouts(match, simulation, GameEvents, () => _own, view);
                testPlay.OffersRescue = () => match.Knockouts.Offers;
            }

            _match = match;
        }

        World.AddChild(testPlay);
        if (Simulation is not null)
        {
            // Già da qui, e non dal personaggio: chi si unisce e lo sta creando vede la luce dell'ora (SNZ-23).
            testPlay.GetNode<DayLight>("DayLight").Follow(Simulation.State.Calendar, _daylight);
        }

        Prepare(testPlay);
        GD.Print("[Sanzen] scena di prova del movimento aperta dal menu");
    }

    // I primi fotogrammi di un luogo, e poi «Caricamento…» si toglie. Se ne sta già preparando uno, ci pensa quello.
    private void Prepare(TestPlay testPlay)
    {
        if (testPlay.HasNode(ScenePreparation.NodeName))
        {
            return;
        }

        testPlay.AddChild(new ScenePreparation
        {
            Name = ScenePreparation.NodeName,
            Camera = testPlay.Camera,
            FlashMaterial = testPlay.PlayerHitFlash.FlashMaterial,
            DodgeMaterial = testPlay.PlayerHitFlash.DodgeMaterial,
            Wardrobe = Wardrobe,
            WithBoss = testPlay.DebugCommandsEnabled,
            Finished = Loading.Uncover,
        });
    }

    private void ShowMenu(Simulation simulation)
    {
        var menu = GameScenes.Instantiate<MainMenu>(MainMenuScene);
        menu.Campaigns = Store(simulation.Content);
        menu.Choices = CharacterChoices.From(simulation.Content);
        menu.Wardrobe = Wardrobe;
        menu.NewGameRequested += CreateNewGame;
        menu.CampaignChosen += OnCampaignChosen;
        menu.QuitRequested += Quit;
        menu.Session = Session;
        menu.PlayRequested += EnterHostedGame;
        GetNode("UiRoot").AddChild(menu);
        Menu = menu;
        GD.Print("[Sanzen] menu principale pronto");
    }

    private void PrepareSession(string contentHash, GraphicsData graphics)
    {
        var session = Session;
        session.Identity = new HostIdentity(GameVersion.Current, NetProtocol.Version, contentHash);
        session.DebugCommands = DebugCommandsOverride ?? TestPlay.HasDebugCommands;
        if (ServerOptions.IsRequested(OS.GetCmdlineUserArgs()))
        {
            // Il server dedicato non è un membro e non scrive settings.json (ARCHITETTURA §8.2): niente memberId, le impostazioni di base.
            session.MemberId = Guid.Empty;
            CameraOptions.Use(CameraSettings.Default);
            DamageNumberOptions.Use(false);
            GraphicsOptions.Load(graphics, GraphicsSettings.Default);
        }
        else
        {
            UseLocalSettings(session, graphics);
        }

        // La chiave del gruppo (R-3) si rilegge a ogni «Ospita»: le Opzioni la possono cambiare nel frattempo.
        session.GroupKeySource = ReadGroupKey;
        session.Joined += OnJoined;
        session.CharacterOffered += OnCharacterOffered;
        session.HostLeft += () => ReturnToMenu(Session.HostStopped ? ServerStoppedNotice : HostLeftNotice);
        session.HostingStarted += OnHostingStarted;
        session.HostingEnded += OnHostingEnded;
    }

    private static void UseLocalSettings(Session session, GraphicsData graphics)
    {
        var settings = new SettingsStore(SaveLocation.OpenStorage()).LoadOrCreate(Guid.NewGuid);
        if (settings.IsSuccess)
        {
            session.MemberId = settings.Value.MemberId;
            session.DisplayName = settings.Value.DisplayName;
            CameraOptions.Use(settings.Value.Camera);
            DamageNumberOptions.Use(settings.Value.DamageNumbers);
            GraphicsOptions.Load(graphics, settings.Value.Graphics);
            if (settings.Value.Graphics.Level is null && DisplayServer.GetName() != "headless")
            {
                // Il livello di partenza si sceglie una volta; senza finestra non c'è una scheda da cui sceglierlo.
                GraphicsOptions.Save();
            }
        }
        else
        {
            // Le impostazioni non si leggono (il menu lo dice): per questa sessione un memberId di passaggio.
            session.MemberId = Guid.NewGuid();
            CameraOptions.Use(CameraSettings.Default);
            DamageNumberOptions.Use(true);
            GraphicsOptions.Load(graphics, GraphicsSettings.Default);
            GD.PrintErr($"[Sanzen] rete: memberId di passaggio, impostazioni non lette ({settings.Errors[0]})");
        }
    }

    // ---------------------------------------------------------------- T-011: ospite

    /// <summary>
    /// Questo PC ha aperto una partita: la legge (se non la sta già giocando) e dà alla sessione chi tiene i
    /// personaggi dei membri. Se non si legge, la sessione resta senza: chi entra non ha personaggio.
    /// </summary>
    private void OnHostingStarted()
    {
        if (Simulation is null || Session.CampaignId is not { } campaignId)
        {
            return;
        }

        if (Campaign?.CampaignId != campaignId)
        {
            var loaded = Store(Simulation.Content).Load(campaignId);
            if (!loaded.IsSuccess)
            {
                GD.PrintErr($"[Sanzen] partita ospitata {campaignId:D} non letta, i membri entrano senza personaggio: {string.Join("; ", loaded.Errors)}");
                return;
            }

            Campaign = loaded.Value;
            foreach (var character in loaded.Value.Characters)
            {
                TrackSaved(Simulation, character);
            }

            LoadQuests(Simulation, loaded.Value);
        }

        var deaths = Simulation.State.Deaths;
        Session.Characters = new HostedCharacters(() => Campaign, CommitHosted, Simulation.Content, Places, LastSeen, Spill, id => deaths.IsWaiting(id) ? BedOf(id) : null);
    }

    /// <summary>La partita ospitata è chiusa: se l'ospite non stava giocando, nel menu non resta niente in corso.</summary>
    private void OnHostingEnded()
    {
        if (World.GetChildCount() == 0)
        {
            Campaign = null;
        }
    }

    /// <summary>
    /// Tiene la partita ospitata cambiata dai membri e, se chiesto, la salva. La crescita di un personaggio
    /// nuovo passa allo stato della simulazione; di chi c'è già vale quella dello stato, che li dà l'ospite (SNZ-92).
    /// </summary>
    private Result<Campaign> CommitHosted(Campaign campaign, bool save)
    {
        Campaign = campaign;
        var progression = Simulation!.State.Progression;
        foreach (var character in campaign.Characters.Where(character => !progression.Characters.Contains(character.CharacterId)))
        {
            TrackSaved(Simulation, character);
        }

        return save ? SaveCampaign() : Result<Campaign>.Success(campaign);
    }

    /// <summary>
    /// Le partite salvate di questo PC, lette coi dati <paramref name="content"/>; ciò che la lettura sistema da sé (SNZ-345: un nodo che
    /// l'albero della classe non ha più, col rimborso) va nel registro.
    /// </summary>
    private static CampaignStore Store(ContentDb content) => new(SaveLocation.OpenStorage(), content, line => GD.Print(line));

    /// <summary>I diari delle quest salvati (SNZ-367, <c>characters[].quests</c>) nella simulazione di chi decide; chi non ha mai guardato la bacheca non ne ha.</summary>
    private static void LoadQuests(Simulation simulation, Campaign campaign)
    {
        foreach (var character in campaign.Characters)
        {
            if (QuestDiaries.Of(character.Quests) is { } journal)
            {
                simulation.State.Quests.Load(character.CharacterId, journal);
            }
        }
    }

    /// <summary>La crescita salvata del personaggio: l'esperienza del job e, dalla SNZ-345, le classi coi punti e i nodi sbloccati.</summary>
    private static CharacterProgress SavedProgress(CampaignCharacter character) =>
        new(character.JobExperience, ClassBooks.Of(character.Classes));

    /// <summary>Il personaggio salvato entra nella simulazione con la sua crescita e, dalla SNZ-347, con la sua run aperta nel dungeon, se ne ha una.</summary>
    private static void TrackSaved(Simulation simulation, CampaignCharacter character)
    {
        simulation.State.Progression.Track(character.CharacterId, SavedProgress(character));
        simulation.State.Runs.Resume(character.CharacterId, ClassBooks.RunOf(character.Run));
    }

    /// <summary>Dove l'ospite ha visto l'ultima volta il personaggio del peer, nella scena di prova.</summary>
    private CharacterLocation? LastSeen(int peer) =>
        _match is { } match && IsInstanceValid(match) && match.TryGetLastPosition(peer, out var position)
            ? LocationOf(new(position.X, position.Y, position.Z))
            : null;

    /// <summary>Una pila che a un membro non è entrata va a terra accanto a lui (§6.5).</summary>
    private void Spill(int peer, ItemPile pile)
    {
        if (_match is { } match && IsInstanceValid(match))
        {
            match.Items?.Spill(peer, pile);
        }
    }

    /// <summary>«Entra in partita»: l'ospite gioca la partita che ospita, col suo personaggio se ce l'ha.</summary>
    private void EnterHostedGame()
    {
        if (Session.State == SessionState.Hosting && Campaign is { } campaign && campaign.CampaignId == Session.CampaignId)
        {
            EnterCampaign(campaign, MemberCharacters.Of(campaign, Session.MemberId)?.CharacterId);
            return;
        }

        StartTestPlay();
    }

    // ---------------------------------------------------------------- T-011: client

    /// <summary>L'ospite ha accolto questo PC: la scena di prova, e il personaggio se l'offerta è già arrivata.</summary>
    private void OnJoined()
    {
        StartTestPlay();
        if (Session.Offer is { } offer)
        {
            OnCharacterOffered(offer);
        }
    }

    /// <summary>L'ospite offre il personaggio di questo membro, o chiede di crearlo, o dice perché la creazione non è passata.</summary>
    private void OnCharacterOffered(CharacterOffer offer)
    {
        if (Simulation is null || Session.State != SessionState.Joined || World.GetChildCount() == 0 || _carriedBy is not null)
        {
            return;
        }

        if (offer.Character is { } character)
        {
            PlayJoinedCharacter(character, offer);
            return;
        }

        ShowJoinCreation().ShowError(offer.Refusal);
    }

    private CharacterCreationScreen ShowJoinCreation()
    {
        if (JoinCreation is { } open && IsInstanceValid(open))
        {
            return open;
        }

        GameMenu?.Close();
        // La stessa schermata a tutto schermo di «Nuova partita» (SNZ-195), senza il passo del salvataggio.
        var layer = new CanvasLayer { Name = "JoinCreation" };
        var screen = GameScenes.Instantiate<CharacterCreationScreen>(CharacterCreationScene);
        screen.ForJoinedGame = true;
        layer.AddChild(screen);
        World.GetChild(0).AddChild(layer);
        screen.ShowChoices(CharacterChoices.From(Simulation!.Content), Wardrobe);
        screen.FocusFirst();
        screen.CreateRequested += request => Session.RequestCharacter(
            new CharacterCreateRequest(request.CharacterName, request.Race.Value, request.CharacterClass.Value, request.Job.Value, request.Appearance));
        screen.Closed += LeaveJoinedGame;
        JoinCreation = screen;
        GD.Print("[Sanzen] creazione del personaggio per la partita dell'ospite");
        return screen;
    }

    /// <summary>Il personaggio dell'ospite: comincia dal punto che dice l'ospite, e ogni suo salvataggio va all'ospite.</summary>
    private void PlayJoinedCharacter(NetCharacter offered, CharacterOffer offer)
    {
        if (JoinCreation is { } screen && IsInstanceValid(screen))
        {
            var layer = screen.GetParent();
            layer.GetParent().RemoveChild(layer);
            layer.QueueFree();
        }

        JoinCreation = null;
        var character = CharacterWire.FromNet(offered, offer.Place is { } place ? CharacterWire.FromNet(place) : Places.BaseCamp);
        var member = new CampaignMember(offered.MemberId, Session.DisplayName ?? offered.Name);
        var onlyMine = new Campaign(CampaignSchema.CurrentVersion, Guid.Empty, string.Empty, 0, DateTimeOffset.Now, GameVersion.Current, CampaignTime.Start, [member], [character]);
        _remoteCharacter = true;
        OpenOrReturn(() => BindLocal(onlyMine, character.CharacterId, offer.ProtectionSeconds));
        GD.Print($"[Sanzen] personaggio dall'ospite: {character.CharacterId:D} ({character.Name}), {character.Inventory.Count} pile nell'inventario");
    }

    /// <summary>«Esci dalla partita» dalla creazione del personaggio: si lascia la partita e si torna al menu.</summary>
    private void LeaveJoinedGame()
    {
        Session.Leave();
        ReturnToMenu(null);
    }

    /// <summary>
    /// «Torna al menu principale» dal menu in partita, già salvata: chi ospita chiude la partita, chi si è unito
    /// esce. Le richieste all'ospite ancora in viaggio le decide lui, che ha gli inventari veri (§6.5).
    /// </summary>
    private async void LeaveToMenu()
    {
        await LastReportArrives();
        if (IsInstanceValid(this) && World.GetChildCount() > 0)
        {
            Session.Leave();
            ReturnToMenu(null);
        }
    }

    private async void Quit()
    {
        await LastReportArrives();
        if (QuitOverride is { } quit)
        {
            quit();
        }
        else if (IsInstanceValid(this))
        {
            GameExit.Quit(GetTree());
        }
    }

    // Sul client: se il rapporto e la chiusura arrivano all'ospite nello stesso fotogramma, il motore scarta il
    // rapporto di chi è già uscito.
    private async Task LastReportArrives()
    {
        if (_remoteCharacter)
        {
            await ToSignal(GetTree().CreateTimer(LastReportSeconds), SceneTreeTimer.SignalName.Timeout);
        }
    }

    /// <summary>Lascia la scena di gioco e torna al menu, con l'avviso <paramref name="notice"/> (una chiave di testo) se c'è.</summary>
    private void ReturnToMenu(string? notice)
    {
        foreach (var child in World.GetChildren())
        {
            World.RemoveChild(child);
            child.QueueFree();
        }

        Simulation?.State.Calendar.Stop();
        Campaign = null;
        _carried = null;
        _carriedBy = null;
        _own = null;
        _remoteCharacter = false;
        _match = null;
        JoinCreation = null;
        if (Menu is null && Simulation is not null)
        {
            ShowMenu(Simulation);
        }

        Menu?.ShowNotice(notice);
        GD.Print($"[Sanzen] di nuovo nel menu{(notice is null ? string.Empty : $" con l'avviso {notice}")}");
    }

    private static string? ReadGroupKey()
    {
        var settings = new SettingsStore(SaveLocation.OpenStorage()).LoadOrCreate(Guid.NewGuid);
        return settings.IsSuccess ? settings.Value.GroupKey : null;
    }

    /// <summary>
    /// «Crea»: la partita nuova col personaggio del membro di questo PC (il <c>memberId</c> delle impostazioni
    /// locali), scritta una volta sola; poi la scena di prova. Se non riesce, il motivo resta a schermo.
    /// </summary>
    private void CreateNewGame(NewGameRequest request)
    {
        if (Simulation is null || Menu is not { } menu || World.GetChildCount() > 0)
        {
            return;
        }

        var settings = new SettingsStore(SaveLocation.OpenStorage()).LoadOrCreate(Guid.NewGuid);
        if (!settings.IsSuccess)
        {
            // Senza il memberId di questo PC il personaggio non saprebbe di chi è: non si crea.
            menu.CharacterCreation.ShowError(settings.Errors[0].Code);
            return;
        }

        var member = new CampaignMember(settings.Value.MemberId, settings.Value.DisplayName ?? request.CharacterName.Trim());
        var character = request.ToCharacter(Guid.NewGuid(), member, Places.BaseCamp);
        var store = Store(Simulation.Content);
        var created = NewGame.Create(store, Simulation.Content, Guid.NewGuid(), request.CampaignName, character, GameVersion.Current, DateTimeOffset.Now);
        if (!created.IsSuccess)
        {
            GD.PrintErr($"[Sanzen] partita non creata: {string.Join("; ", created.Errors)}");
            menu.CharacterCreation.ShowError(created.Errors[0].Code);
            return;
        }

        var campaign = created.Value;
        var saved = campaign.Characters[^1];
        GD.Print($"[Sanzen] partita {campaign.CampaignId:D} creata col personaggio {saved.CharacterId:D} (razza {saved.Race}, classe {saved.CharacterClass}, job {saved.Job})");
        EnterCampaign(campaign, saved.CharacterId);
    }

    private void OnCampaignChosen(Guid campaignId) => ContinueCampaign(campaignId);

    /// <summary>
    /// «Continua»: la partita riletta dal disco, col personaggio del membro di questo PC se c'è; una partita
    /// che non si rilegge porta lo stesso alla scena di prova, senza personaggio.
    /// </summary>
    public void ContinueCampaign(Guid campaignId)
    {
        GD.Print($"[Sanzen] Continua: partita {campaignId:D} (scena di prova)");
        var loaded = Simulation is null
            ? Result<Campaign>.Failure([new CoreError(SaveErrorCodes.SaveUnreadable, "dati di gioco non caricati")])
            : Store(Simulation.Content).Load(campaignId);
        if (!loaded.IsSuccess)
        {
            // L'elenco di «Continua» mostra solo partite leggibili: se nel frattempo il file si è rotto,
            // si entra nella scena di prova senza personaggio, come prima di T-014.
            GD.PrintErr($"[Sanzen] Continua: partita {campaignId:D} non caricata: {string.Join("; ", loaded.Errors)}");
            StartTestPlay();
            return;
        }

        var mine = loaded.Value.Characters.FirstOrDefault(character => character.MemberId == Session.MemberId);
        EnterCampaign(loaded.Value, mine?.CharacterId);
    }

    private void ShowContentErrors(IReadOnlyList<CoreError> errors)
    {
        foreach (var error in errors)
        {
            GD.PrintErr($"[Sanzen] errore nei dati: {error}");
        }

        var screen = GameScenes.Instantiate<ContentErrorsScreen>(ContentErrorsScene);
        AddChild(screen);
        screen.ShowErrors(errors);
    }
}
