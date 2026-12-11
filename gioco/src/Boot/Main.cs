using System;
using System.Collections.Generic;
using Godot;
using Sanzen.Core;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Net.Protocol;
using Sanzen.Core.Save;
using Sanzen.Core.Sim;
using Sanzen.Net;
using Sanzen.UI;
using CoreError = Sanzen.Core.Common.Error;
using GameVersion = Sanzen.Core.Common.GameVersion;

namespace Sanzen.Boot;

/// <summary>
/// Radice della scena principale (ARCHITETTURA §7.3). Non ha regole: all'avvio compone la simulazione
/// con <see cref="GameComposition"/> dai dati di <c>res://dati/</c>; se i dati hanno errori mostra la
/// schermata con la loro lista e non entra in partita, altrimenti mostra il menu principale (T-007) in
/// <c>UiRoot</c>. «Nuova partita» e una partita di «Continua» portano, per ora, alla scena di prova del
/// movimento in <c>World</c>: è il segnaposto finché la creazione del personaggio (T-013) e la sessione
/// (T-009) non prendono il loro posto. «Ospita» e «Unisciti» (T-009) passano dalla <see cref="Session"/>:
/// Main le dà l'identità del gioco (versioni e <c>contentHash</c>) e il <c>memberId</c> delle impostazioni
/// locali, e porta alla scena di prova chi entra in una partita (l'ospite con «Entra in partita», il client
/// quando l'ospite lo accoglie); la sincronizzazione della partita è di T-010. Registra nel log che la scena
/// e la libreria Sanzen.Core sono caricate (la riga la cercano le prove headless di strumenti/).
/// </summary>
public partial class Main : Node3D
{
    private const string DataDirectory = "res://dati";
    private const string ContentErrorsScene = "res://scenes/boot/content_errors.tscn";
    private const string MainMenuScene = "res://scenes/ui/main_menu.tscn";
    private const string TestPlayScene = "res://scenes/world/test_play.tscn";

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
        menu.NewGameRequested += StartTestPlay;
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
