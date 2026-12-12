using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Sanzen.Core;
using Sanzen.Core.Common;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Net.Protocol;
using Sanzen.Core.Rules.Characters;
using Sanzen.Core.Rules.Inventory;
using Sanzen.Core.Save;
using Sanzen.Core.Sim;
using Sanzen.Gameplay;
using Sanzen.Net;
using Sanzen.UI;
using Sanzen.World;
using CoreError = Sanzen.Core.Common.Error;
using GameVersion = Sanzen.Core.Common.GameVersion;

namespace Sanzen.Boot;

/// <summary>
/// Radice della scena principale (ARCHITETTURA §7.3). Non ha regole: all'avvio compone la simulazione
/// con <see cref="GameComposition"/> dai dati di <c>res://dati/</c>; se i dati hanno errori mostra la
/// schermata con la loro lista e non entra in partita, altrimenti mostra il menu principale (T-007) in
/// <c>UiRoot</c>. «Nuova partita» apre la creazione del personaggio (T-013): con «Crea» la partita
/// nuova si salva col personaggio (<see cref="NewGame"/> di Sanzen.Core) e si apre la scena di prova del
/// movimento in <c>World</c>, come con una partita di «Continua»: è il segnaposto finché i luoghi veri non
/// prendono il suo posto. «Ospita» e «Unisciti» (T-009) passano dalla <see cref="Session"/>: Main le dà
/// l'identità del gioco (versioni e <c>contentHash</c>) e il <c>memberId</c> delle impostazioni locali, e
/// porta alla scena di prova chi entra in una partita (l'ospite con «Entra in partita», il client quando
/// l'ospite lo accoglie, per ora senza personaggio: T-011). Aprendo la scena le dà la sessione e i tipi di
/// entità replicate (<see cref="EntityKinds"/>): il suo <see cref="MatchSync"/> sincronizza la partita (T-010).
/// Alla sessione dà anche il relay di <c>parametri.json</c> e la chiave del gruppo delle impostazioni (R-3).
/// La versione del gioco, per il salvataggio e per l'ingresso, è una sola: <see cref="GameVersion.Current"/>.
/// Entrando in una partita (T-014) il livello e l'esperienza dei suoi personaggi passano dal salvataggio
/// allo stato della simulazione, la scena di prova riceve il personaggio di questo PC, e
/// <see cref="SaveCampaign"/> li riscrive nel salvataggio. Il personaggio di questo PC porta nella scena di
/// prova anche il suo inventario (T-015, <see cref="InventoryScreen"/>): ogni cambio salva la partita, con
/// inventario ed equipaggiamento; la schermata legge livello ed esperienza dallo stato della simulazione (T-016)
/// e vita massima, danno e difesa dalle statistiche del combattente (T-018).
/// Registra nel log che la scena e la libreria Sanzen.Core sono caricate (la riga la cercano le prove
/// headless di strumenti/).
/// </summary>
public partial class Main : Node3D
{
    private const string DataDirectory = "res://dati";
    private const string ContentErrorsScene = "res://scenes/boot/content_errors.tscn";
    private const string MainMenuScene = "res://scenes/ui/main_menu.tscn";
    private const string TestPlayScene = "res://scenes/world/test_play.tscn";
    private const string InventoryScene = "res://scenes/ui/inventory_screen.tscn";

    // Segnaposto: il personaggio nuovo comincia nella scena di prova, finché i luoghi (campo base) non ci sono.
    private const string TestPlayLocationId = "test_play";

    /// <summary>La sorgente dei dati; se manca si leggono quelli del gioco. La sostituiscono le prove di livello 2.</summary>
    public IContentSource? ContentSource { get; set; }

    /// <summary>
    /// I tipi di entità che l'ospite fa nascere per tutti (T-010). Nella MVP di oggi nessuno: li
    /// registreranno le card dei nemici e degli oggetti a terra; le prove di rete ci mettono i loro.
    /// </summary>
    public ReplicatedKinds EntityKinds { get; } = new();

    /// <summary>La simulazione composta all'avvio; <c>null</c> se i dati hanno errori.</summary>
    public Simulation? Simulation { get; private set; }

    /// <summary>I fatti della simulazione per la UI (T-014: l'avviso «Livello N»).</summary>
    public GameEvents GameEvents { get; } = new();

    /// <summary>La partita in cui si sta giocando, com'era all'ultimo salvataggio; <c>null</c> nel menu o da client.</summary>
    public Campaign? Campaign { get; private set; }

    /// <summary>Il menu principale, finché è a schermo.</summary>
    public MainMenu? Menu { get; private set; }

    /// <summary>La sessione di rete: ospitare una partita o entrare in quella di un altro.</summary>
    public Session Session => GetNode<Session>("Session");

    /// <summary>Il luogo in gioco: vuoto nel menu, la scena di prova dopo «Nuova partita».</summary>
    public Node3D World => GetNode<Node3D>("World");

    /// <summary>L'inventario del personaggio nella scena di prova; <c>null</c> senza personaggio (il client, per ora).</summary>
    public InventoryScreen? Inventory => World.GetChildCount() > 0 ? World.GetChild(0).GetNodeOrNull<InventoryScreen>("InventoryScreen") : null;

    // Ciò che il personaggio di questo PC ha addosso nella partita in corso (T-015), e di chi è.
    private CarriedItems? _carried;
    private Guid? _carriedBy;

    public override void _Ready()
    {
        var coreName = typeof(AssemblyMarker).Assembly.GetName();
        GD.Print($"[Sanzen] scena principale avviata ({coreName.Name} {coreName.Version})");

        var composed = GameComposition.Compose(ContentSource ?? new GodotContentSource(DataDirectory), GameEvents);
        if (!composed.IsSuccess)
        {
            ShowContentErrors(composed.Errors);
            return;
        }

        Simulation = composed.Value;
        GD.Print($"[Sanzen] dati di gioco caricati (contentHash {Simulation.Content.ContentHash})");
        GD.Print($"[Sanzen] parametri: player.maxHealth = {Simulation.Content.Parameters.Player.MaxHealth}");
        PrepareSession(Simulation.Content.ContentHash);
        Session.Relay = Simulation.Content.Parameters.Relay;
        ShowMenu(Simulation);
    }

    /// <summary>Lascia il menu e apre la scena di prova (segnaposto di «Nuova partita» e «Continua»).</summary>
    public void StartTestPlay() => OpenTestPlay(null);

    /// <summary>
    /// Entra nella partita <paramref name="campaign"/>: il livello e l'esperienza di ogni suo personaggio
    /// passano allo stato della simulazione, poi la scena di prova, col personaggio
    /// <paramref name="characterId"/> se è di questo PC (senza, la scena non ha personaggio).
    /// </summary>
    public void EnterCampaign(Campaign campaign, Guid? characterId)
    {
        ArgumentNullException.ThrowIfNull(campaign);
        if (Simulation is null || World.GetChildCount() > 0)
        {
            return;
        }

        Campaign = campaign;
        var progression = Simulation.State.Progression;
        foreach (var character in campaign.Characters)
        {
            progression.Track(character.CharacterId, new CharacterProgress(character.Level, character.Experience));
        }

        var local = campaign.Characters.FirstOrDefault(character => character.CharacterId == characterId);
        _carried = local is null ? null : new CarriedItems(local, Simulation.Content);
        _carriedBy = local?.CharacterId;
        OpenTestPlay(local is null ? null : new LocalPlay(Simulation, GameEvents, local.CharacterId, local.Location.LocationId, SaveCampaign, _carried));
        if (_carried is not null)
        {
            ShowInventory(_carried, local!.CharacterId);
        }
    }

    /// <summary>L'inventario del personaggio di questo PC nella scena di prova: ogni cambio salva la partita.</summary>
    private void ShowInventory(CarriedItems carried, Guid characterId)
    {
        var content = Simulation!.Content;
        var screen = GD.Load<PackedScene>(InventoryScene).Instantiate<InventoryScreen>();
        var progression = Simulation.State.Progression;
        var testPlay = World.GetChild<TestPlay>(0);
        screen.Setup(
            new ItemRules(content.Items, content.Parameters.Inventory, Guid.NewGuid),
            carried,
            content,
            () => progression.ProgressOf(characterId),
            testPlay.PlayerCombat.Combatant!.Stats);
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

    /// <summary>
    /// Salva la partita in cui si sta giocando, col livello e l'esperienza che i suoi personaggi hanno ora
    /// nello stato della simulazione (T-014) e l'inventario e l'equipaggiamento del personaggio di questo PC
    /// (T-015). Gli altri campi restano quelli dell'ultimo salvataggio.
    /// </summary>
    public Result<Campaign> SaveCampaign()
    {
        if (Simulation is null || Campaign is null)
        {
            throw new InvalidOperationException("Nessuna partita in corso da salvare.");
        }

        var progression = Simulation.State.Progression;
        var current = Campaign with
        {
            Characters = Campaign.Characters
                .Select(character => progression.Characters.Contains(character.CharacterId)
                    ? character with
                    {
                        Level = progression.ProgressOf(character.CharacterId).Level,
                        Experience = progression.ProgressOf(character.CharacterId).Experience,
                    }
                    : character)
                .Select(character => _carried is not null && character.CharacterId == _carriedBy ? _carried.WriteTo(character) : character)
                .ToList(),
        };
        var saved = new CampaignStore(SaveLocation.OpenStorage(), Simulation.Content).Save(current, DateTimeOffset.Now);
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

    private void OpenTestPlay(LocalPlay? play)
    {
        // Due pressioni nello stesso fotogramma (mouse e controller insieme) aprono una scena sola.
        if (World.GetChildCount() > 0)
        {
            return;
        }

        if (Menu is not null)
        {
            Menu.GetParent().RemoveChild(Menu);
            Menu.QueueFree();
            Menu = null;
        }

        var testPlay = GD.Load<PackedScene>(TestPlayScene).Instantiate<TestPlay>();
        if (testPlay.GetNodeOrNull<MatchSync>("Match") is { } match)
        {
            match.Session = Session;
            match.Kinds = EntityKinds;
        }

        World.AddChild(testPlay);
        if (play is not null)
        {
            testPlay.Bind(play);
        }

        GD.Print("[Sanzen] scena di prova del movimento aperta dal menu");
    }

    private void ShowMenu(Simulation simulation)
    {
        var menu = GD.Load<PackedScene>(MainMenuScene).Instantiate<MainMenu>();
        menu.Campaigns = new CampaignStore(SaveLocation.OpenStorage(), simulation.Content);
        menu.Choices = CharacterChoices.From(simulation.Content);
        menu.NewGameRequested += CreateNewGame;
        menu.CampaignChosen += OnCampaignChosen;
        menu.QuitRequested += () => GetTree().Quit();
        menu.Session = Session;
        menu.PlayRequested += StartTestPlay;
        GetNode("UiRoot").AddChild(menu);
        Menu = menu;
        GD.Print("[Sanzen] menu principale pronto");
    }

    private void PrepareSession(string contentHash)
    {
        var session = Session;
        session.Identity = new HostIdentity(GameVersion.Current, NetProtocol.Version, contentHash);
        var settings = new SettingsStore(SaveLocation.OpenStorage()).LoadOrCreate(Guid.NewGuid);
        if (settings.IsSuccess)
        {
            session.MemberId = settings.Value.MemberId;
            session.DisplayName = settings.Value.DisplayName;
        }
        else
        {
            // Le impostazioni non si leggono (il menu lo dice): per questa sessione un memberId di passaggio.
            session.MemberId = Guid.NewGuid();
            GD.PrintErr($"[Sanzen] rete: memberId di passaggio, impostazioni non lette ({settings.Errors[0]})");
        }

        // La chiave del gruppo (R-3) si rilegge a ogni «Ospita»: le Opzioni la possono cambiare nel frattempo.
        session.GroupKeySource = ReadGroupKey;
        session.Joined += StartTestPlay;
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
        var character = request.ToCharacter(Guid.NewGuid(), member, new CharacterLocation(TestPlayLocationId, 0f, 0f, 0f));
        var store = new CampaignStore(SaveLocation.OpenStorage(), Simulation.Content);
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
            : new CampaignStore(SaveLocation.OpenStorage(), Simulation.Content).Load(campaignId);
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

        var screen = GD.Load<PackedScene>(ContentErrorsScene).Instantiate<ContentErrorsScreen>();
        AddChild(screen);
        screen.ShowErrors(errors);
    }
}
