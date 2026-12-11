using System;
using System.Collections.Generic;
using Godot;
using Sanzen.Core;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Save;
using Sanzen.Core.Sim;
using Sanzen.UI;
using CoreError = Sanzen.Core.Common.Error;

namespace Sanzen.Boot;

/// <summary>
/// Radice della scena principale (ARCHITETTURA §7.3). Non ha regole: all'avvio compone la simulazione
/// con <see cref="GameComposition"/> dai dati di <c>res://dati/</c>; se i dati hanno errori mostra la
/// schermata con la loro lista e non entra in partita, altrimenti mostra il menu principale (T-007) in
/// <c>UiRoot</c>. «Nuova partita» apre la creazione del personaggio (T-013): con «Crea» la partita
/// nuova si salva col personaggio (<see cref="NewGame"/> di Sanzen.Core) e si apre la scena di prova del
/// movimento in <c>World</c>, come con una partita di «Continua»: è il segnaposto finché la sessione
/// (T-009) e i luoghi veri non prendono il suo posto. Registra nel log che la scena e la libreria Sanzen.Core sono
/// caricate (la riga la cercano le prove headless di strumenti/).
/// </summary>
public partial class Main : Node3D
{
    private const string DataDirectory = "res://dati";
    private const string ContentErrorsScene = "res://scenes/boot/content_errors.tscn";
    private const string MainMenuScene = "res://scenes/ui/main_menu.tscn";
    private const string TestPlayScene = "res://scenes/world/test_play.tscn";

    // Segnaposto: il personaggio nuovo comincia nella scena di prova, finché i luoghi (campo base) non ci sono.
    private const string TestPlayLocationId = "test_play";

    /// <summary>La sorgente dei dati; se manca si leggono quelli del gioco. La sostituiscono le prove di livello 2.</summary>
    public IContentSource? ContentSource { get; set; }

    /// <summary>La simulazione composta all'avvio; <c>null</c> se i dati hanno errori.</summary>
    public Simulation? Simulation { get; private set; }

    /// <summary>Il menu principale, finché è a schermo.</summary>
    public MainMenu? Menu { get; private set; }

    /// <summary>Il luogo in gioco: vuoto nel menu, la scena di prova dopo «Nuova partita».</summary>
    public Node3D World => GetNode<Node3D>("World");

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
        GetNode("UiRoot").AddChild(menu);
        Menu = menu;
        GD.Print("[Sanzen] menu principale pronto");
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
        var created = NewGame.Create(store, Simulation.Content, Guid.NewGuid(), request.CampaignName, character, GameVersion(), DateTimeOffset.Now);
        if (!created.IsSuccess)
        {
            GD.PrintErr($"[Sanzen] partita non creata: {string.Join("; ", created.Errors)}");
            menu.CharacterCreation.ShowError(created.Errors[0].Code);
            return;
        }

        var campaign = created.Value;
        var saved = campaign.Characters[^1];
        GD.Print($"[Sanzen] partita {campaign.CampaignId:D} creata col personaggio {saved.CharacterId:D} (razza {saved.Race}, classe {saved.CharacterClass}, job {saved.Job})");
        StartTestPlay();
    }

    private static string GameVersion() =>
        typeof(Main).Assembly.GetName().Version?.ToString() ?? string.Empty;

    private void OnCampaignChosen(Guid campaignId)
    {
        GD.Print($"[Sanzen] Continua: partita {campaignId:D} (segnaposto: scena di prova fino a T-009)");
        StartTestPlay();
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
