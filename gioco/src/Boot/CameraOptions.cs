using System;
using Godot;
using Sanzen.Core.Save;

namespace Sanzen.Boot;

/// <summary>
/// Le scelte della camera in uso su questo PC (T-067, RF-102): la scena principale le prende dalle impostazioni
/// locali, le Opzioni le cambiano con <see cref="Use"/> (valgono subito, la camera le legge a ogni giro) e le
/// scrivono con <see cref="Save"/>. I limiti stanno in <see cref="CameraSettings"/>.
/// </summary>
public static class CameraOptions
{
    public static CameraSettings Current { get; private set; } = CameraSettings.Default;

    public static void Use(CameraSettings camera)
    {
        ArgumentNullException.ThrowIfNull(camera);
        Current = camera.WithinLimits();
    }

    /// <summary>Scrive le scelte in uso; un file delle impostazioni che non si legge non si sovrascrive, e allora valgono fino all'uscita.</summary>
    public static void Save()
    {
        var store = new SettingsStore(SaveLocation.OpenStorage());
        var settings = store.LoadOrCreate(Guid.NewGuid);
        var saved = settings.IsSuccess ? store.Save(settings.Value with { Camera = Current }) : settings;
        if (!saved.IsSuccess)
        {
            GD.PrintErr($"[Sanzen] scelte della camera non salvate: {saved.Errors[0]}");
        }
    }
}
