using Godot;
using Sanzen.Boot;

namespace Sanzen.Tests;

/// <summary>
/// Livello 2 dei test (ARCHITETTURA §9.5), runner nostro: carica la scena principale del
/// progetto, aspetta un frame e chiude il motore col codice d'uscita dell'esito
/// (0 riuscito, 1 fallito). Si lancia solo con strumenti/test-game, che forza --headless.
/// </summary>
public partial class SmokeTest : Node
{
    public override async void _Ready()
    {
        var failures = 0;
        var mainScenePath = ProjectSettings.GetSetting("application/run/main_scene").AsString();
        var scene = GD.Load<PackedScene>(mainScenePath);
        if (scene is null)
        {
            GD.PrintErr($"[test-game] FALLITO: la scena principale non si carica ({mainScenePath})");
            GetTree().Quit(1);
            return;
        }

        var instance = scene.Instantiate();
        AddChild(instance);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

        if (instance is not Main)
        {
            GD.PrintErr($"[test-game] FALLITO: la radice di {mainScenePath} non e' il nodo Main");
            failures++;
        }

        if (instance.GetViewport().GetCamera3D() is null)
        {
            GD.PrintErr($"[test-game] FALLITO: {mainScenePath} non ha una camera attiva");
            failures++;
        }

        GD.Print(failures == 0
            ? "[test-game] RIUSCITO: la scena principale si carica"
            : $"[test-game] {failures} controlli falliti");
        GetTree().Quit(failures == 0 ? 0 : 1);
    }
}
