using System;
using System.Collections.Generic;
using Godot;
using Sanzen.Core.Data.Localization;
using Sanzen.Core.Rules.Characters;
using Sanzen.Gameplay;

namespace Sanzen.UI;

/// <summary>
/// Il tasto di un comando delle abilità come si scrive a schermo (SNZ-302, SNZ-351): sulla tastiera il tasto («R»), col controller il dorsale
/// tenuto e il pulsante («LB+X», <see cref="CombatHud.ChordKey"/>), dal dispositivo <paramref name="device"/>. Lo usano l'HUD e la configurazione
/// della classe alla gilda.
/// </summary>
public static class AbilityKeys
{
    /// <summary>Il tasto del posto <paramref name="slot"/> (da 0); vuoto se il posto non ha un comando.</summary>
    public static string OfSlot(int slot, ControlDevice device, Func<string, string> tr) =>
        slot >= 0 && slot < PlayerCombat.AbilityActions.Length ? Of(PlayerCombat.AbilityActions[slot], device, tr) : string.Empty;

    /// <summary>Il tasto del comando <paramref name="action"/>, con <paramref name="tr"/> per i nomi dei tasti che si traducono.</summary>
    public static string Of(StringName action, ControlDevice device, Func<string, string> tr)
    {
        ArgumentNullException.ThrowIfNull(tr);
        var button = Glyph(action, device, tr);
        if (device == ControlDevice.KeyboardMouse || button.Length == 0)
        {
            return button;
        }

        return TextTemplate.Fill(tr(CombatHud.ChordKey), new Dictionary<string, string>
        {
            ["shoulder"] = Glyph(PlayerCombat.ShoulderAction, device, tr),
            ["button"] = button,
        });
    }

    private static string Glyph(StringName action, ControlDevice device, Func<string, string> tr) => ControlScheme.Glyph(InputMapBindings.Of(action), device) switch
    {
        { IsTextKey: true } key => tr(key.Value),
        { } literal => literal.Value,
        null => string.Empty,
    };
}
