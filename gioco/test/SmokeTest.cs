using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Save;

namespace Sanzen.Tests;

/// <summary>
/// Livello 2 dei test (ARCHITETTURA §9.5), runner nostro: carica la scena principale del progetto
/// coi dati veri, poi con dati sbagliati, controlla le scene d'aspetto citate dai dati, e chiude il
/// motore col codice d'uscita dell'esito (0 riuscito, 1 fallito). Si lancia solo con
/// strumenti/test-game, che forza --headless.
/// </summary>
public partial class SmokeTest : Node
{
    private const string DataDirectory = "res://dati";

    public override async void _Ready()
    {
        var mainScenePath = ProjectSettings.GetSetting("application/run/main_scene").AsString();
        var scene = GD.Load<PackedScene>(mainScenePath);
        if (scene is null)
        {
            GD.PrintErr($"[test-game] FALLITO: la scena principale non si carica ({mainScenePath})");
            GetTree().Quit(1);
            return;
        }

        var failures = new List<string>();
        failures.AddRange(await MainSceneLoads(scene, mainScenePath));
        failures.AddRange(await BrokenDataStopsTheGame(scene));
        failures.AddRange(ContentVisualsCheck.Run(DataDirectory));
        failures.AddRange(SaveCheck.Run());
        failures.AddRange(await TextsAreTranslated(scene));

        foreach (var failure in failures)
        {
            GD.PrintErr($"[test-game] FALLITO: {failure}");
        }

        GD.Print(failures.Count == 0
            ? "[test-game] RIUSCITO: la scena principale si carica, i dati sbagliati la fermano, le scene d'aspetto ci sono, i testi si traducono"
            : $"[test-game] {failures.Count} controlli falliti");
        GetTree().Quit(failures.Count == 0 ? 0 : 1);
    }

    private async Task<List<string>> MainSceneLoads(PackedScene scene, string mainScenePath)
    {
        var failures = new List<string>();
        var instance = scene.Instantiate();
        AddChild(instance);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

        if (instance is not Main main)
        {
            failures.Add($"la radice di {mainScenePath} non e' il nodo Main");
        }
        else if (main.Simulation is null)
        {
            failures.Add("coi dati del gioco la simulazione non si compone");
        }

        if (instance.GetViewport().GetCamera3D() is null)
        {
            failures.Add($"{mainScenePath} non ha una camera attiva");
        }

        RemoveChild(instance);
        instance.Free();
        return failures;
    }

    private async Task<List<string>> BrokenDataStopsTheGame(PackedScene scene)
    {
        var failures = new List<string>();
        var main = scene.Instantiate<Main>();
        main.ContentSource = MemoryContentSource.WithEmptyFiles(new Dictionary<string, string>
        {
            ["oggetti.json"] = """{ "entries": [ { "id": "sword", "sharpness": 3 } ] }""",
        });
        AddChild(main);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

        if (main.Simulation is not null)
        {
            failures.Add("con un file di dati sbagliato il gioco compone la simulazione");
        }

        var screen = main.GetChildren().OfType<ContentErrorsScreen>().FirstOrDefault();
        if (screen is null)
        {
            failures.Add("con un file di dati sbagliato non compare la schermata degli errori");
        }
        else if (!(screen.ListText.Contains("oggetti.json", StringComparison.Ordinal)
            && screen.ListText.Contains("sword", StringComparison.Ordinal)
            && screen.ListText.Contains("sharpness", StringComparison.Ordinal)))
        {
            failures.Add($"la schermata degli errori non nomina file, ID e campo: «{screen.ListText}»");
        }

        RemoveChild(main);
        main.Free();
        return failures;
    }

    // T-003: la schermata degli errori dei dati mostra testi tradotti, non chiavi; cambiando lingua
    // cambiano subito, e la scelta si salva (solo se lo user:// e' quello isolato dallo script).
    private async Task<List<string>> TextsAreTranslated(PackedScene scene)
    {
        var failures = new List<string>();
        var main = scene.Instantiate<Main>();
        main.ContentSource = MemoryContentSource.WithEmptyFiles(new Dictionary<string, string>
        {
            ["oggetti.json"] = """{ "entries": [ { "id": "sword", "sharpness": 3 } ] }""",
        });
        AddChild(main);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

        var screen = main.GetChildren().OfType<ContentErrorsScreen>().FirstOrDefault();
        if (screen is null)
        {
            failures.Add("testi: la schermata degli errori non compare");
        }
        else
        {
            foreach (var (language, title, reason) in new[]
            {
                ("it", "Errori nei dati di gioco", "Campo sconosciuto"),
                ("en", "Errors in the game data", "Unknown field"),
            })
            {
                Localization.SetLanguage(language, persist: false);
                var shownTitle = screen.GetNode<Label>("Margin/Rows/Title").Text;
                if (!shownTitle.Contains(title, StringComparison.Ordinal) || !screen.ListText.Contains(reason, StringComparison.Ordinal))
                {
                    failures.Add($"testi: in {language} la schermata mostra «{shownTitle}» / «{screen.ListText}»");
                }

                if (shownTitle.Contains("boot.content_errors", StringComparison.Ordinal) || screen.ListText.Contains("error.content.", StringComparison.Ordinal))
                {
                    failures.Add($"testi: in {language} la schermata mostra chiavi grezze");
                }
            }
        }

        RemoveChild(main);
        main.Free();

        if (Tr("chiave.che.non.esiste") != "chiave.che.non.esiste")
        {
            failures.Add("testi: un testo senza traduzione non mostra la sua chiave");
        }

        // Le impostazioni locali le scrive solo SettingsStore, nella cartella di SaveLocation: nelle
        // prove quella data con --saves-dir, mai la cartella utente della persona.
        if (SaveLocation.FromCommandLine() is not null)
        {
            var store = new SettingsStore(SaveLocation.OpenStorage());
            var before = store.LoadOrCreate(Guid.NewGuid);
            Localization.SetLanguage("en");
            Localization.SetLanguage("it");
            var after = store.LoadOrCreate(Guid.NewGuid);
            if (!before.IsSuccess || !after.IsSuccess || after.Value.Language != "it")
            {
                failures.Add("testi: la lingua scelta non si salva nelle impostazioni locali");
            }
            else if (after.Value.MemberId != before.Value.MemberId)
            {
                failures.Add("testi: salvando la lingua cambia il memberId delle impostazioni locali");
            }
        }
        else
        {
            GD.Print("[test-game] testi: nessuna cartella di prova (--saves-dir), salto la prova del salvataggio della lingua");
        }

        return failures;
    }
}
