using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Rules.Characters;
using Sanzen.Core.Save;
using Sanzen.UI;

namespace Sanzen.Tests;

/// <summary>
/// Livello 2 di T-007 sulle Opzioni e sull'avviso delle impostazioni: la lingua si sceglie e cambia
/// subito i testi del menu; lo schema dei comandi ha una riga per ogni azione di <c>[input]</c>, tradotta,
/// coi comandi di tastiera e controller; le voci della camera (T-067) valgono subito e restano alla riapertura, e
/// la schermata sta nella finestra di partenza; con <c>settings.json</c> illeggibile il menu lo dice, tradotto.
/// </summary>
public static class OptionsCheck
{
    public static async Task<List<string>> Run(Node host, PackedScene mainScene)
    {
        var failures = new List<string>();
        var root = SaveLocation.FromCommandLine();
        if (root is null)
        {
            failures.Add($"opzioni: la prova non ha la cartella di prova ({SaveLocation.SavesDirArgument}<cartella> dopo --)");
            return failures;
        }

        try
        {
            failures.AddRange(await LanguageAndControls(host, mainScene));
            failures.AddRange(await TheCameraChoicesLast(host, mainScene));
            failures.AddRange(await UnreadableSettingsAreShown(host, mainScene, Path.Combine(root, SettingsStore.SettingsFile)));
        }
        finally
        {
            Localization.SetLanguage("it", persist: false);
        }

        return failures;
    }

    private static async Task<List<string>> LanguageAndControls(Node host, PackedScene mainScene)
    {
        var failures = new List<string>();
        var main = mainScene.Instantiate<Main>();
        host.AddChild(main);
        await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
        if (main.Menu is not { } menu)
        {
            failures.Add("opzioni: la scena principale non mostra il menu");
            host.RemoveChild(main);
            main.Free();
            return failures;
        }

        var options = menu.OptionsScreen;

        Localization.SetLanguage("it", persist: false);
        menu.OptionsButton.EmitSignal(BaseButton.SignalName.Pressed);
        if (!options.Visible || menu.GetViewport().GuiGetFocusOwner() != options.LanguageButtons.GetValueOrDefault("it"))
        {
            failures.Add("opzioni: non si aprono col focus sulla lingua in uso");
        }

        if (!options.LanguageButtons.Keys.Order().SequenceEqual(new[] { "en", "it" }))
        {
            failures.Add($"opzioni: le lingue offerte sono {string.Join(", ", options.LanguageButtons.Keys)}, attese it ed en");
        }

        // Scegliere l'inglese cambia subito i testi del menu, e si salva nelle impostazioni di prova.
        options.LanguageButtons["en"].EmitSignal(BaseButton.SignalName.Pressed);
        var saved = new SettingsStore(SaveLocation.OpenStorage()).LoadOrCreate(Guid.NewGuid);
        if (Localization.Language != "en" || menu.NewGameButton.Atr(menu.NewGameButton.Text) != "New game")
        {
            failures.Add($"opzioni: scegliendo English il menu dice «{menu.NewGameButton.Atr(menu.NewGameButton.Text)}»");
        }

        if (!saved.IsSuccess || saved.Value.Language != "en")
        {
            failures.Add("opzioni: la lingua scelta non si salva nelle impostazioni locali");
        }

        if (!options.LanguageButtons["en"].ButtonPressed || options.LanguageButtons["it"].ButtonPressed)
        {
            failures.Add("opzioni: il pulsante della lingua in uso non è quello segnato");
        }

        failures.AddRange(ControlsMatchTheInputMap(options, "en"));
        options.LanguageButtons["it"].EmitSignal(BaseButton.SignalName.Pressed);
        failures.AddRange(ControlsMatchTheInputMap(options, "it"));

        host.RemoveChild(main);
        main.Free();
        return failures;
    }

    // T-067: si cambiano come le cambia una persona, col focus e i tasti; si scrivono e tornano alla riapertura.
    private static async Task<List<string>> TheCameraChoicesLast(Node host, PackedScene mainScene)
    {
        var failures = new List<string>();
        var start = CameraOptions.Current;
        var chosen = new CameraSettings(1.1, 0.25, true, CameraShoulder.Left);
        for (var opening = 0; opening < 2; opening++)
        {
            var main = mainScene.Instantiate<Main>();
            host.AddChild(main);
            await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
            main.Menu!.OptionsButton.EmitSignal(BaseButton.SignalName.Pressed);
            await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
            var options = main.Menu.OptionsScreen;
            if (opening == 0)
            {
                if (start != CameraSettings.Default || options.MouseSensitivity.Value != 1 || options.InvertY.ButtonPressed || !options.RightShoulder.ButtonPressed
                    || (options.MouseSensitivity.MinValue, options.MouseSensitivity.MaxValue) != (0.25, 3) || (options.StickSensitivity.MinValue, options.StickSensitivity.MaxValue) != (0.25, 3))
                {
                    failures.Add($"opzioni: la camera non comincia dalle scelte di partenza ({start}, mouse {options.MouseSensitivity.Value}) o i limiti non sono da 0,25 a 3");
                }

                var window = new Vector2(ProjectSettings.GetSetting("display/window/size/viewport_width").AsInt32(), ProjectSettings.GetSetting("display/window/size/viewport_height").AsInt32());
                foreach (var language in new[] { "en", "it" })
                {
                    Localization.SetLanguage(language, persist: false);
                    await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
                    await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
                    var size = options.GetCombinedMinimumSize();
                    if (size.X > window.X || size.Y > window.Y)
                    {
                        failures.Add($"opzioni: in {language} la schermata è grande {size}, più della finestra {window}");
                    }
                }

                options.MouseSensitivity.GrabFocus();
                Tap(host, Key.Right, 2);
                options.StickSensitivity.GrabFocus();
                Tap(host, Key.Left, 20);
                options.InvertY.GrabFocus();
                Tap(host, Key.Enter, 1);
                options.LeftShoulder.GrabFocus();
                Tap(host, Key.Enter, 1);
                var saved = new SettingsStore(SaveLocation.OpenStorage()).LoadOrCreate(Guid.NewGuid);
                if (!IsChosen(CameraOptions.Current) || !saved.IsSuccess || !IsChosen(saved.Value.Camera))
                {
                    failures.Add($"opzioni: scelte {chosen}, ma valgono {CameraOptions.Current} e sul disco c'è {(saved.IsSuccess ? saved.Value.Camera : null)}");
                }
            }
            else
            {
                if (!IsChosen(CameraOptions.Current) || !Mathf.IsEqualApprox(options.MouseSensitivity.Value, 1.1) || options.StickSensitivity.Value != 0.25 || !options.InvertY.ButtonPressed || !options.LeftShoulder.ButtonPressed)
                {
                    failures.Add($"opzioni: alla riapertura la camera è {CameraOptions.Current} e la schermata mostra {options.MouseSensitivity.Value} e {options.StickSensitivity.Value}");
                }
            }

            host.RemoveChild(main);
            main.Free();
            CameraOptions.Use(CameraSettings.Default);
        }

        CameraOptions.Save();
        return failures;

        bool IsChosen(CameraSettings camera) =>
            Mathf.IsEqualApprox(camera.MouseSensitivity, chosen.MouseSensitivity) && camera with { MouseSensitivity = chosen.MouseSensitivity } == chosen;
    }

    private static void Tap(Node host, Key key, int times)
    {
        for (var time = 0; time < times; time++)
        {
            host.GetViewport().PushInput(new InputEventKey { Keycode = key, PhysicalKeycode = key, Pressed = true });
            host.GetViewport().PushInput(new InputEventKey { Keycode = key, PhysicalKeycode = key, Pressed = false });
        }
    }

    private static IEnumerable<string> ControlsMatchTheInputMap(OptionsScreen options, string language)
    {
        var gameActions = InputMap.GetActions().Select(action => action.ToString())
            .Where(ControlScheme.IsShown).ToList();
        var shown = options.ShownControls;
        if (!shown.Select(row => row.Action).SequenceEqual(gameActions))
        {
            yield return $"opzioni: lo schema ha le azioni {string.Join(", ", shown.Select(row => row.Action))}, la InputMap {string.Join(", ", gameActions)}";
        }

        foreach (var row in shown)
        {
            if (row.Name.StartsWith(ControlScheme.ActionTextKeyPrefix, StringComparison.Ordinal)
                || row.KeyboardMouse.Contains("controls.", StringComparison.Ordinal)
                || row.Gamepad.Contains("controls.", StringComparison.Ordinal))
            {
                yield return $"opzioni: in {language} la riga di {row.Action} mostra chiavi grezze: {row.Name} | {row.KeyboardMouse} | {row.Gamepad}";
            }
        }

        // Conferma e Indietro, coi pulsanti A e B del controller (T-007, collaudo col controller vero).
        foreach (var (action, button) in new[] { ("ui_accept", "A / "), ("ui_cancel", "B / ") })
        {
            var row = shown.FirstOrDefault(row => row.Action == action);
            if (row.Action is null || !row.Gamepad.Contains(button, StringComparison.Ordinal) || row.KeyboardMouse.Length < 3)
            {
                yield return $"opzioni: in {language} manca la riga di {action} con tastiera e pulsante {button.Trim(' ', '/')} del controller: «{row.Name} | {row.KeyboardMouse} | {row.Gamepad}»";
            }
        }

        // T-067 e SNZ-93: le azioni della camera e il menu in partita, coi loro comandi.
        foreach (var (action, key, button) in new[]
                 {
                     ("camera_swap_shoulder", "Tab", language == "it" ? "Dorsale sinistro" : "Left shoulder"),
                     ("camera_front_view", "V", language == "it" ? "Croce direzionale giù" : "D-pad down"),
                     ("crouch", "Ctrl", language == "it" ? "Pressione della levetta destra" : "Right stick press"),
                     ("jump", "Space", language == "it" ? "Pulsante in basso (A / Croce)" : "Bottom button (A / Cross)"),
                     ("menu_toggle", "Escape", "Start / Options"),
                 })
        {
            var row = shown.FirstOrDefault(row => row.Action == action);
            if (row.KeyboardMouse != key || row.Gamepad != button)
            {
                yield return $"opzioni: in {language} {action} è «{row.Name} | {row.KeyboardMouse} | {row.Gamepad}», atteso {key} e {button}";
            }
        }

        var moveLeft = shown.FirstOrDefault(row => row.Action == "move_left");
        var (name, gamepad) = language == "it" ? ("Muoviti a sinistra", "Levetta sinistra a sinistra") : ("Move left", "Left stick left");
        if (moveLeft.Name != name || moveLeft.KeyboardMouse != "A" || moveLeft.Gamepad != gamepad)
        {
            yield return $"opzioni: in {language} move_left è «{moveLeft.Name} | {moveLeft.KeyboardMouse} | {moveLeft.Gamepad}», atteso «{name} | A | {gamepad}»";
        }
    }

    // Il file delle impostazioni rotto: il menu lo dice tradotto; poi si rimette com'era.
    private static async Task<List<string>> UnreadableSettingsAreShown(Node host, PackedScene mainScene, string settingsPath)
    {
        var failures = new List<string>();
        var backup = File.Exists(settingsPath) ? File.ReadAllText(settingsPath) : null;
        File.WriteAllText(settingsPath, "{ non è json");
        try
        {
            Localization.ReloadSettings();
            var main = mainScene.Instantiate<Main>();
            host.AddChild(main);
            await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
            var warning = main.Menu?.SettingsWarning;
            foreach (var (language, text) in new[] { ("it", "Impostazioni non leggibili"), ("en", "Settings unreadable") })
            {
                Localization.SetLanguage(language, persist: false);
                if (warning is null || !warning.Visible || !warning.Text.Contains(text, StringComparison.Ordinal) || warning.Text.Contains("error.", StringComparison.Ordinal))
                {
                    failures.Add($"opzioni: con settings.json illeggibile il menu in {language} non lo dice («{warning?.Text}», visibile: {warning?.Visible})");
                }
            }

            host.RemoveChild(main);
            main.Free();
        }
        finally
        {
            if (backup is null)
            {
                File.Delete(settingsPath);
            }
            else
            {
                File.WriteAllText(settingsPath, backup);
            }

            Localization.ReloadSettings();
        }

        if (Localization.SettingsError is not null)
        {
            failures.Add($"opzioni: rimesso a posto settings.json, l'avviso resta ({Localization.SettingsError})");
        }

        return failures;
    }
}
