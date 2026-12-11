using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Sanzen.Core;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Net.Protocol;
using Sanzen.Core.Rules.Inventory;
using Sanzen.Core.Save;
using Sanzen.Core.Sim;
using Sanzen.Gameplay;
using Sanzen.Net;
using Sanzen.UI;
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
/// l'ospite lo accoglie, per ora senza personaggio: T-011); la sincronizzazione della partita è di T-010.
/// La versione del gioco, per il salvataggio e per l'ingresso, è una sola: <see cref="GameVersion.Current"/>.
/// Con «Crea» e con «Continua» il personaggio del membro di questo PC porta nella scena di prova il suo
/// inventario (T-015, <see cref="InventoryScreen"/>): ogni cambio si salva nella partita.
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

    /// <summary>La simulazione composta all'avvio; <c>null</c> se i dati hanno errori.</summary>
    public Simulation? Simulation { get; private set; }

    /// <summary>Il menu principale, finché è a schermo.</summary>
    public MainMenu? Menu { get; private set; }

    /// <summary>La sessione di rete: ospitare una partita o entrare in quella di un altro.</summary>
    public Session Session => GetNode<Session>("Session");

    /// <summary>Il luogo in gioco: vuoto nel menu, la scena di prova dopo «Nuova partita».</summary>
    public Node3D World => GetNode<Node3D>("World");

    /// <summary>L'inventario del personaggio nella scena di prova; <c>null</c> senza personaggio (il client, per ora).</summary>
    public InventoryScreen? Inventory => World.GetChildCount() > 0 ? World.GetChild(0).GetNodeOrNull<InventoryScreen>("InventoryScreen") : null;

    public override void _Ready()
    {
        var coreName = typeof(AssemblyMarker).Assembly.GetName();
        GD.Print($"[Sanzen] scena principale avviata ({coreName.Name} {coreName.Version})");

        var composed = GameComposition.Compose(ContentSource ?? new GodotContentSource(DataDirectory));
        if (!composed.IsSuccess)
        {
            ShowContentErrors(composed.Errors);
            return;
        }

        Simulation = composed.Value;
        GD.Print($"[Sanzen] dati di gioco caricati (contentHash {Simulation.Content.ContentHash})");
        GD.Print($"[Sanzen] parametri: player.maxHealth = {Simulation.Content.Parameters.Player.MaxHealth}");
        PrepareSession(Simulation.Content.ContentHash);
        ShowMenu(Simulation);
    }

    /// <summary>Lascia il menu e apre la scena di prova (segnaposto di «Nuova partita» e «Continua»).</summary>
    public void StartTestPlay()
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

        World.AddChild(GD.Load<PackedScene>(TestPlayScene).Instantiate());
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

        session.Joined += StartTestPlay;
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
        StartTestPlay(campaign, saved.CharacterId);
    }

    private void OnCampaignChosen(Guid campaignId) => ContinueCampaign(campaignId);

    /// <summary>
    /// «Continua»: la scena di prova, e se nella partita c'è il personaggio del membro di questo PC il suo
    /// inventario. Una partita che non si rilegge porta lo stesso alla scena di prova, senza inventario.
    /// </summary>
    public void ContinueCampaign(Guid campaignId)
    {
        GD.Print($"[Sanzen] Continua: partita {campaignId:D} (scena di prova)");
        if (Simulation is null)
        {
            return;
        }

        var loaded = new CampaignStore(SaveLocation.OpenStorage(), Simulation.Content).Load(campaignId);
        if (!loaded.IsSuccess)
        {
            GD.PrintErr($"[Sanzen] Continua: partita {campaignId:D} non riletta ({loaded.Errors[0]})");
            StartTestPlay();
            return;
        }

        var mine = loaded.Value.Characters.FirstOrDefault(character => character.MemberId == Session.MemberId);
        if (mine is null)
        {
            StartTestPlay();
            return;
        }

        StartTestPlay(loaded.Value, mine.CharacterId);
    }

    /// <summary>La scena di prova con l'inventario del personaggio <paramref name="characterId"/>, salvato a ogni cambio.</summary>
    private void StartTestPlay(Campaign campaign, Guid characterId)
    {
        if (Simulation is null || World.GetChildCount() > 0)
        {
            return;
        }

        StartTestPlay();
        var content = Simulation.Content;
        var store = new CampaignStore(SaveLocation.OpenStorage(), content);
        var carried = new CarriedItems(campaign.Characters.Single(character => character.CharacterId == characterId), content);
        var screen = GD.Load<PackedScene>(InventoryScene).Instantiate<InventoryScreen>();
        screen.Setup(new ItemRules(content.Items, content.Parameters.Inventory, Guid.NewGuid), carried, content);
        var current = campaign;
        screen.Changed += () =>
        {
            var characters = current.Characters
                .Select(character => character.CharacterId == characterId ? carried.WriteTo(character) : character)
                .ToList();
            var saved = store.Save(current with { Characters = characters }, DateTimeOffset.Now);
            if (saved.IsSuccess)
            {
                current = saved.Value;
            }
            else
            {
                GD.PrintErr($"[Sanzen] inventario non salvato: {saved.Errors[0]}");
                screen.ShowMessage(saved.Errors[0].Code);
            }
        };
        World.GetChild(0).AddChild(screen);
        GD.Print($"[Sanzen] inventario del personaggio {characterId:D} pronto ({carried.Inventory.Slots.Count} posti)");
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
