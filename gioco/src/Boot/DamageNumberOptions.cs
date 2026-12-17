using System;
using Godot;
using Sanzen.Core.Save;

namespace Sanzen.Boot;

/// <summary>
/// Se si vedono i numeri del danno sopra nemici e alleati (SNZ-225): la voce delle Opzioni, nelle impostazioni locali (<c>damageNumbers</c>,
/// versione 6). Vale subito; accesi finché non si spengono.
/// </summary>
public static class DamageNumberOptions
{
    public static bool Shown { get; private set; } = true;

    public static void Use(bool shown) => Shown = shown;

    /// <summary>Scrive la scelta in uso; un file delle impostazioni che non si legge non si sovrascrive, e allora vale fino all'uscita.</summary>
    public static void Save()
    {
        var store = new SettingsStore(SaveLocation.OpenStorage());
        var settings = store.LoadOrCreate(Guid.NewGuid);
        var saved = settings.IsSuccess ? store.Save(settings.Value with { DamageNumbers = Shown }) : settings;
        if (!saved.IsSuccess)
        {
            GD.PrintErr($"[Sanzen] numeri del danno non salvati: {saved.Errors[0]}");
        }
    }
}
