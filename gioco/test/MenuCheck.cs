using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Save;
using Sanzen.Gameplay;
using Sanzen.UI;

namespace Sanzen.Tests;

/// <summary>
/// Livello 2 di T-007 sul menu principale, avviato dalla scena principale: le sei voci tradotte, il
/// focus e la navigazione col controller o la tastiera, il clic del mouse, «Continua» disattivato
/// senza partite e attivo con una partita di prova (e un file rotto) nella cartella di prova
/// (<c>--saves-dir</c>), l'apertura e la chiusura di Ospita e Unisciti (il resto è in HostJoinCheck), «Esci», e
/// «Nuova partita» che apre la creazione del personaggio (T-013; ciò che segue lo prova <see cref="CharacterCreationCheck"/>).
/// </summary>
public static class MenuCheck
{
    private const string MenuScene = "res://scenes/ui/main_menu.tscn";
    // Il nome e la cartella rotta contengono marcatori dei testi: devono comparire così come sono.
    private const string CampaignName = "{day} {name}";
    private const string BrokenDirectory = "r{reason}";
    private const int CampaignDay = 7;

    private static readonly (string Key, string It, string En)[] Items =
    [
        ("menu.main.new_game", "Nuova partita", "New game"),
        ("menu.main.continue", "Continua", "Continue"),
        ("menu.main.host", "Ospita", "Host"),
        ("menu.main.join", "Unisciti", "Join"),
        ("menu.main.options", "Opzioni", "Options"),
        ("menu.main.quit", "Esci", "Quit"),
    ];

    public static async Task<List<string>> Run(Node host, PackedScene mainScene)
    {
        var failures = new List<string>();
        var root = SaveLocation.FromCommandLine();
        if (root is null)
        {
            failures.Add($"menu: la prova non ha la cartella di prova ({SaveLocation.SavesDirArgument}<cartella> dopo --)");
            return failures;
        }

        var campaigns = Path.Combine(root, CampaignStore.CampaignsDirectory);
        DeleteDirectory(campaigns);
        try
        {
            failures.AddRange(await WithoutCampaigns(host, mainScene));
            failures.AddRange(await WithACampaignAndABrokenFile(host, mainScene));
            failures.AddRange(await QuitIsRequested(host));
            failures.AddRange(await TheRealControllerConfirmsAndGoesBack(host, mainScene));
        }
        finally
        {
            DeleteDirectory(campaigns);
            Localization.SetLanguage("it", persist: false);
        }

        return failures;
    }

    private static async Task<List<string>> WithoutCampaigns(Node host, PackedScene mainScene)
    {
        var failures = new List<string>();
        var main = await Start(host, mainScene);
        var menu = main.Menu;
        if (menu is null)
        {
            failures.Add("menu: la scena principale non mostra il menu");
            Stop(host, main);
            return failures;
        }

        foreach (var language in new[] { "it", "en" })
        {
            Localization.SetLanguage(language, persist: false);
            var buttons = new[] { menu.NewGameButton, menu.ContinueButton, menu.HostButton, menu.JoinButton, menu.OptionsButton, menu.QuitButton };
            for (var index = 0; index < Items.Length; index++)
            {
                var expected = language == "it" ? Items[index].It : Items[index].En;
                var shown = buttons[index].Atr(buttons[index].Text);
                if (buttons[index].Text != Items[index].Key || shown != expected || !buttons[index].Visible)
                {
                    failures.Add($"menu: la voce {index + 1} in {language} è «{shown}» ({buttons[index].Text}), attesa «{expected}»");
                }
            }
        }

        Localization.SetLanguage("it", persist: false);
        if (!menu.ContinueButton.Disabled)
        {
            failures.Add("menu: senza partite salvate «Continua» è attivo");
        }

        if (Focus(menu) != menu.NewGameButton)
        {
            failures.Add($"menu: all'apertura il focus non è su «Nuova partita» ({Focus(menu)?.Name})");
        }

        // Col controller o le frecce si scende saltando «Continua» disattivato, e si risale.
        Press(menu, "ui_down");
        if (Focus(menu) != menu.HostButton)
        {
            failures.Add($"menu: senza partite, giù da «Nuova partita» porta a {Focus(menu)?.Name}, atteso Host");
        }

        Press(menu, "ui_down");
        Press(menu, "ui_down");
        Press(menu, "ui_down");
        if (Focus(menu) != menu.QuitButton)
        {
            failures.Add($"menu: scendendo fino in fondo il focus è su {Focus(menu)?.Name}, atteso Quit");
        }

        // Ospita e Unisciti (T-009): si aprono con «accetta» e si chiudono con «annulla». Senza partite
        // «Ospita» lo dice e il focus è su «Indietro»; «Unisciti» ha il focus sul campo dell'indirizzo.
        menu.HostButton.GrabFocus();
        Press(menu, "ui_accept");
        var hostScreen = menu.HostScreen;
        var empty = string.Join(" | ", hostScreen.Picker.RowTexts.Select(row => hostScreen.Picker.Atr(row)));
        if (!hostScreen.Visible || menu.Home.Visible || !hostScreen.Picker.Visible || !empty.Contains("Nessuna partita salvata", StringComparison.Ordinal))
        {
            failures.Add($"menu: «Ospita» senza partite non apre la scelta col messaggio («{empty}»)");
        }

        if (Focus(menu) != hostScreen.Picker.BackButton)
        {
            failures.Add($"menu: in «Ospita» senza partite il focus non è su «Indietro» ({Focus(menu)?.Name})");
        }

        Press(menu, "ui_cancel");
        if (hostScreen.Visible || !menu.Home.Visible || Focus(menu) != menu.HostButton)
        {
            failures.Add("menu: «annulla» in «Ospita» non riporta al menu col focus su Host");
        }

        menu.JoinButton.GrabFocus();
        Press(menu, "ui_accept");
        var join = menu.JoinScreen;
        if (!join.Visible || menu.Home.Visible || Focus(menu) != join.Address)
        {
            failures.Add($"menu: «Unisciti» non si apre col focus sul campo dell'indirizzo ({Focus(menu)?.Name})");
        }

        join.BackButton.GrabFocus();
        Press(menu, "ui_cancel");
        if (join.Visible || !menu.Home.Visible || Focus(menu) != menu.JoinButton)
        {
            failures.Add("menu: «annulla» in «Unisciti» non riporta al menu col focus su Join");
        }

        // Col mouse: un clic su «Nuova partita» apre la creazione del personaggio (T-013), non ancora la partita.
        await Click(host, menu.NewGameButton);
        if (!menu.CharacterCreation.Visible || menu.Home.Visible || main.World.GetChildCount() != 0)
        {
            failures.Add($"menu: un clic su «Nuova partita» non apre la creazione del personaggio (scene sotto World: {main.World.GetChildCount()})");
        }

        Stop(host, main);
        return failures;
    }

    private static async Task<List<string>> WithACampaignAndABrokenFile(Node host, PackedScene mainScene)
    {
        var failures = new List<string>();

        // Una partita di prova al giorno 7 e un file rotto accanto, nella cartella di prova.
        var probe = await Start(host, mainScene);
        var store = new CampaignStore(SaveLocation.OpenStorage(), probe.Simulation!.Content);
        Stop(host, probe);
        var created = store.Create(Guid.NewGuid(), CampaignName, "test", DateTimeOffset.Now).Value;
        store.Save(created with { Time = new CampaignTime(CampaignDay, 0, (CampaignDay - 1) * 1440L) }, DateTimeOffset.Now);
        SaveLocation.OpenStorage().WriteAllText($"{CampaignStore.CampaignsDirectory}/{BrokenDirectory}/{CampaignStore.CampaignFile}", "{ non è json");

        var main = await Start(host, mainScene);
        if (main.Menu is not { } menu)
        {
            failures.Add("menu: con una partita salvata la scena principale non mostra il menu");
            Stop(host, main);
            return failures;
        }

        Localization.SetLanguage("it", persist: false);
        if (menu.ContinueButton.Disabled)
        {
            failures.Add("menu: con una partita salvata «Continua» è disattivato");
        }

        Press(menu, "ui_down");
        if (Focus(menu) != menu.ContinueButton)
        {
            failures.Add($"menu: con una partita, giù da «Nuova partita» porta a {Focus(menu)?.Name}, atteso Continue");
        }

        Press(menu, "ui_accept");
        var screen = menu.ContinueScreen;
        var rows = screen.RowTexts;
        if (!screen.Visible || rows.Count != 2)
        {
            failures.Add($"menu: «Continua» non mostra due righe (la partita e il file rotto): {string.Join(" | ", rows)}");
        }
        else
        {
            if (rows[0] != $"{CampaignName} · giorno {CampaignDay}")
            {
                failures.Add($"menu: la riga della partita è «{rows[0]}», attesa «{CampaignName} · giorno {CampaignDay}»");
            }

            if (!rows[1].Contains($"campaigns/{BrokenDirectory}/campaign.json (Salvataggio", StringComparison.Ordinal) || !rows[1].Contains("Salvataggio non leggibile", StringComparison.Ordinal))
            {
                failures.Add($"menu: la riga del file rotto non dice quale file e perché: «{rows[1]}»");
            }

            Localization.SetLanguage("en", persist: false);
            if (screen.RowTexts[0] != $"{CampaignName} · day {CampaignDay}" || !screen.RowTexts[1].Contains("Save file unreadable", StringComparison.Ordinal))
            {
                failures.Add($"menu: cambiando lingua le righe di «Continua» non cambiano: {string.Join(" | ", screen.RowTexts)}");
            }

            Localization.SetLanguage("it", persist: false);
        }

        if (screen.CampaignButtons.Count != 1 || Focus(menu) != screen.CampaignButtons[0])
        {
            failures.Add("menu: in «Continua» il focus non è sulla partita, o il file rotto si può scegliere");
        }

        Press(menu, "ui_accept");
        await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
        if (main.Menu is not null || main.World.GetChildCount() != 1 || main.World.GetChild(0).GetNodeOrNull<PlayerController>("Player") is null)
        {
            failures.Add("menu: scegliere la partita non lascia il menu (segnaposto: scena di prova col personaggio)");
        }
        else if (main.GetViewport().GetCamera3D() is null)
        {
            failures.Add("menu: dopo «Continua» non c'è una camera attiva");
        }

        Stop(host, main);
        return failures;
    }

    // Col controller vero (eventi del pulsante, non azioni): A conferma, B torna indietro, e la croce e la
    // levetta muovono il focus. Le azioni ui_accept e ui_cancel predefinite del motore non hanno pulsanti.
    private static async Task<List<string>> TheRealControllerConfirmsAndGoesBack(Node host, PackedScene mainScene)
    {
        var failures = new List<string>();
        foreach (var action in new[] { "ui_up", "ui_down", "ui_left", "ui_right" })
        {
            var events = InputMap.ActionGetEvents(action);
            if (!events.Any(e => e is InputEventJoypadButton) || !events.Any(e => e is InputEventJoypadMotion))
            {
                failures.Add($"menu: l'azione {action} non ha sia la croce sia la levetta del controller");
            }
        }

        var main = await Start(host, mainScene);
        if (main.Menu is not { } menu)
        {
            failures.Add("menu: col controller la scena principale non mostra il menu");
            Stop(host, main);
            return failures;
        }

        menu.OptionsButton.GrabFocus();
        await JoypadButton(host, JoyButton.A);
        if (!menu.OptionsScreen.Visible)
        {
            failures.Add("menu: il pulsante A del controller su «Opzioni» non le apre");
        }

        if (!menu.OptionsScreen.Visible)
        {
            // B si prova anche se A non funziona.
            menu.OptionsButton.EmitSignal(BaseButton.SignalName.Pressed);
        }

        await JoypadButton(host, JoyButton.B);
        if (menu.OptionsScreen.Visible || !menu.Home.Visible || Focus(menu) != menu.OptionsButton)
        {
            failures.Add("menu: il pulsante B del controller nelle Opzioni non torna al menu");
        }

        menu.NewGameButton.GrabFocus();
        await JoypadButton(host, JoyButton.A);
        if (!menu.CharacterCreation.Visible)
        {
            failures.Add("menu: il pulsante A del controller su «Nuova partita» non apre la creazione del personaggio");
        }

        menu.CharacterCreation.BackButton.GrabFocus();
        await JoypadButton(host, JoyButton.B);
        if (menu.CharacterCreation.Visible || !menu.Home.Visible || Focus(menu) != menu.NewGameButton)
        {
            failures.Add("menu: il pulsante B del controller nella creazione del personaggio non torna al menu");
        }

        Stop(host, main);
        return failures;
    }

    private static async Task JoypadButton(Node host, JoyButton button)
    {
        Input.ParseInputEvent(new InputEventJoypadButton { Device = 0, ButtonIndex = button, Pressed = true });
        await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
        Input.ParseInputEvent(new InputEventJoypadButton { Device = 0, ButtonIndex = button, Pressed = false });
        await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
    }

    private static async Task<List<string>> QuitIsRequested(Node host)
    {
        var failures = new List<string>();
        var menu = GD.Load<PackedScene>(MenuScene).Instantiate<MainMenu>();
        var quit = false;
        menu.QuitRequested += () => quit = true;
        host.AddChild(menu);
        await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);

        menu.QuitButton.GrabFocus();
        Press(menu, "ui_accept");
        if (!quit)
        {
            failures.Add("menu: «Esci» non chiede di chiudere il gioco");
        }

        host.RemoveChild(menu);
        menu.Free();
        return failures;
    }

    private static async Task<Main> Start(Node host, PackedScene mainScene)
    {
        var main = mainScene.Instantiate<Main>();
        host.AddChild(main);
        await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
        return main;
    }

    private static void Stop(Node host, Main main)
    {
        host.RemoveChild(main);
        main.Free();
    }

    private static Control? Focus(MainMenu menu) => menu.GetViewport().GuiGetFocusOwner();

    private static void Press(MainMenu menu, string action)
    {
        var viewport = menu.GetViewport();
        viewport.PushInput(new InputEventAction { Action = action, Pressed = true });
        viewport.PushInput(new InputEventAction { Action = action, Pressed = false });
    }

    private static async Task Click(Node host, Control control)
    {
        // Il motore headless ha una finestra di 64×64: per il clic serve la misura di una finestra vera.
        var window = host.GetTree().Root;
        var size = window.Size;
        window.Size = new Vector2I(1920, 1080);
        await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
        var center = control.GetGlobalRect().GetCenter();
        var viewport = control.GetViewport();
        viewport.PushInput(new InputEventMouseMotion { Position = center, GlobalPosition = center });
        viewport.PushInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = true, Position = center, GlobalPosition = center });
        viewport.PushInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = false, Position = center, GlobalPosition = center });
        window.Size = size;
    }

    private static void DeleteDirectory(string path)
    {
        if (Directory.Exists(path))
        {
            Directory.Delete(path, recursive: true);
        }
    }
}
