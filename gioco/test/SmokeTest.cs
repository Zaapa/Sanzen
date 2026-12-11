using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;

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
        failures.AddRange(await MovementCheck.Run(this, scene));

        foreach (var failure in failures)
        {
            GD.PrintErr($"[test-game] FALLITO: {failure}");
        }

        GD.Print(failures.Count == 0
            ? "[test-game] RIUSCITO: la scena principale si carica, i dati sbagliati la fermano, le scene d'aspetto ci sono"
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
}
