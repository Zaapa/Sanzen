using System;
using Godot;
using Sanzen.Core.Data.Graphics;
using Sanzen.Core.Save;

namespace Sanzen.Boot;

/// <summary>
/// La grafica in uso su questo PC (SNZ-96, RF-105): la scena principale la prende dai dati e dalle impostazioni locali
/// (<see cref="Load"/>), le Opzioni la cambiano con <see cref="Use"/>, che vale subito, e la scrivono con
/// <see cref="Save"/>. Qui si applica ciò che è della finestra; ciò che è di un luogo (camera, nebbia, sole) lo applica
/// <see cref="World.LocationGraphics"/>. Il passo della fisica, la rete e le regole non ne sanno niente.
/// </summary>
public static class GraphicsOptions
{
    /// <summary>I livelli di <c>grafica.json</c>; <c>null</c> finché la scena principale non li ha letti.</summary>
    public static GraphicsData? Data { get; private set; }

    public static GraphicsSettings Settings { get; private set; } = GraphicsSettings.Default;

    /// <summary>I valori di <see cref="Settings"/>; <c>null</c> come <see cref="Data"/>.</summary>
    public static GraphicsValues? Values => Data is { } data ? Settings.ValuesIn(data) : null;

    /// <summary>Scatta dopo ogni cambio, coi valori nuovi già in uso.</summary>
    public static event Action? Changed;

    /// <summary>
    /// Applica la modalità dello schermo e la sincronia verticale; le prove la sostituiscono (il motore headless non
    /// ha una finestra).
    /// </summary>
    public static Action<ScreenMode, bool> ApplyToScreen { get; set; } = ApplyToWindow;

    /// <summary>
    /// Le scelte salvate in <paramref name="saved"/>; senza un livello, quello di partenza dalla scheda video.
    /// </summary>
    public static void Load(GraphicsData data, GraphicsSettings saved)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(saved);
        Data = data;
        var card = CurrentCard();
        Use(saved.StartingFrom(card));
        GD.Print($"[Sanzen] grafica: livello {Settings.Level}{(Settings.Custom ? ", personalizzata" : string.Empty)}{(saved.Level is null ? $", di partenza (scheda video: {card})" : string.Empty)}");
    }

    public static void Use(GraphicsSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        Settings = settings;
        if (Data is { } data)
        {
            ApplyToEngine(data, settings.ValuesIn(data));
        }

        Changed?.Invoke();
    }

    /// <summary>Scrive le scelte in uso; un file delle impostazioni che non si legge non si sovrascrive, e allora valgono fino all'uscita.</summary>
    public static void Save()
    {
        var store = new SettingsStore(SaveLocation.OpenStorage());
        var settings = store.LoadOrCreate(Guid.NewGuid);
        var saved = settings.IsSuccess ? store.Save(settings.Value with { Graphics = Settings }) : settings;
        if (!saved.IsSuccess)
        {
            GD.PrintErr($"[Sanzen] scelte di grafica non salvate: {saved.Errors[0]}");
        }
    }

    private static VideoCard CurrentCard() => RenderingServer.GetVideoAdapterType() switch
    {
        RenderingDevice.DeviceType.DiscreteGpu => VideoCard.Dedicated,
        RenderingDevice.DeviceType.IntegratedGpu => VideoCard.Integrated,
        _ => VideoCard.Unknown,
    };

    private static void ApplyToEngine(GraphicsData data, GraphicsValues values)
    {
        Engine.MaxFps = values.MaxFps;
        var window = ((SceneTree)Engine.GetMainLoop()).Root;

        // Solo la scena 3D: l'interfaccia si disegna sempre alla risoluzione dello schermo.
        window.Scaling3DScale = values.RenderScale / 100f;
        window.Msaa3D = values.Antialiasing switch
        {
            Antialiasing.X2 => Viewport.Msaa.Msaa2X,
            Antialiasing.X4 => Viewport.Msaa.Msaa4X,
            _ => Viewport.Msaa.Disabled,
        };

        // Senza la loro texture nessuna lampada fa ombra; il sole si spegne in LocationGraphics.
        var shadows = data.DetailOf(values.Shadows);
        window.PositionalShadowAtlasSize = shadows?.AtlasSize ?? 0;
        if (shadows is not null)
        {
            RenderingServer.DirectionalShadowAtlasSetSize(shadows.AtlasSize, true);
        }

        ApplyToScreen(Settings.ScreenMode, values.VSync);
    }

    private static void ApplyToWindow(ScreenMode mode, bool vSync)
    {
        if (DisplayServer.GetName() == "headless")
        {
            return;
        }

        // Solo ciò che cambia: una finestra ingrandita dalla persona resta com'è.
        var window = ((SceneTree)Engine.GetMainLoop()).Root;
        var fullscreen = window.Mode is Window.ModeEnum.Fullscreen or Window.ModeEnum.ExclusiveFullscreen;
        if (fullscreen != (mode == ScreenMode.Fullscreen))
        {
            window.Mode = mode == ScreenMode.Fullscreen ? Window.ModeEnum.Fullscreen : Window.ModeEnum.Windowed;
        }

        var wanted = vSync ? DisplayServer.VSyncMode.Enabled : DisplayServer.VSyncMode.Disabled;
        if (DisplayServer.WindowGetVsyncMode() != wanted)
        {
            DisplayServer.WindowSetVsyncMode(wanted);
        }
    }
}
