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
/// coi comandi di tastiera e controller; con <c>settings.json</c> illeggibile il menu lo dice, tradotto.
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
