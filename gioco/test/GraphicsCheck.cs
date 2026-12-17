using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Graphics;
using Sanzen.Core.Data.Localization;
using Sanzen.Core.Save;
using Sanzen.UI;
using Sanzen.World;

namespace Sanzen.Tests;

/// <summary>
/// Livello 2 della grafica (SNZ-96, RF-105), col solo controller: dal menu principale e dal menu in partita, col gioco in
/// pausa, ogni livello e ogni voce cambiano davvero ciò che dichiarano, subito, e restano alla riapertura. Senza finestra
/// il motore non disegna: qui si guarda che cosa gli si chiede, non quanto va veloce.
/// </summary>
public sealed class GraphicsCheck
{
    private readonly List<string> _failures = [];
    private readonly Node _host;

    // Che cosa si è chiesto allo schermo, l'ultima volta.
    private (ScreenMode Mode, bool VSync)? _screen;
    private Main _main = null!;

    private GraphicsCheck(Node host) => _host = host;

    private Window Root => _host.GetTree().Root;

    private Control? Focus => _host.GetViewport().GuiGetFocusOwner();

    private GraphicsData Data => GraphicsOptions.Data!;

    private static GraphicsSettings? Saved => new SettingsStore(SaveLocation.OpenStorage()).LoadOrCreate(Guid.NewGuid) is { IsSuccess: true } read ? read.Value.Graphics : null;

    public static async Task<List<string>> Run(Node host, PackedScene mainScene)
    {
        if (SaveLocation.FromCommandLine() is not { } root)
        {
            return ["grafica: la prova non ha la cartella di prova dopo --"];
        }

        Localization.SetLanguage("it", persist: false);
        var check = new GraphicsCheck(host);
        var applyToScreen = GraphicsOptions.ApplyToScreen;
        GraphicsOptions.ApplyToScreen = (mode, vSync) => check._screen = (mode, vSync);
        try
        {
            Save(GraphicsSettings.Default);
            await check.With(mainScene, check.FromTheMainMenu);
            await check.With(mainScene, check.ItLastsAndWorksWhilePlaying);
        }
        finally
        {
            GraphicsOptions.ApplyToScreen = applyToScreen;
            host.GetTree().Paused = false;
            Engine.MaxFps = 0;
            Save(GraphicsSettings.Default);
            GraphicsOptions.Use(GraphicsSettings.Default);
            var campaigns = Path.Combine(root, CampaignStore.CampaignsDirectory);
            if (Directory.Exists(campaigns))
            {
                Directory.Delete(campaigns, recursive: true);
            }
        }

        return check._failures;
    }

    private async Task With(PackedScene mainScene, Func<Task> checks)
    {
        _main = mainScene.Instantiate<Main>();
        _main.StartsInTestScene = true;
        _host.AddChild(_main);
        try
        {
            await Frames(1);
            await checks();
        }
        finally
        {
            _host.RemoveChild(_main);
            _main.Free();
        }
    }

    private async Task FromTheMainMenu()
    {
        Expect(GraphicsOptions.Settings == new GraphicsSettings(GraphicsLevel.Low) && Saved == GraphicsSettings.Default,
            $"senza una scheda video non si parte da Bassa, o la scelta si scrive: {GraphicsOptions.Settings}, sul disco {Saved}");
        var options = _main.Menu!.OptionsScreen;
        _main.Menu.OptionsButton.GrabFocus();
        Tap(JoyButton.A);
        var page = await OpenThePage(options);

        // Nessuna voce resta fuori dalla finestra, in nessuna lingua, e nessuna mostra la chiave del testo.
        GraphicsOptions.Use(GraphicsOptions.Settings with { Custom = true });
        foreach (var language in new[] { "en", "it" })
        {
            Localization.SetLanguage(language, persist: false);
            await Frames(2);
            var size = options.GetCombinedMinimumSize();
            Expect(size.X <= 1920f && size.Y <= 1040f, $"in {language} la pagina chiede {size} pixel");
            foreach (var raw in page.FindChildren("*", nameof(Label), true, false).Cast<Label>().Select(label => label.Atr(label.Text))
                         .Concat(page.FindChildren("*", nameof(Button), true, false).Cast<Button>().Select(button => button.Atr(button.Text)))
                         .Where(text => text.Contains("menu.", StringComparison.Ordinal)))
            {
                _failures.Add($"grafica: in {language} si legge la chiave {raw}");
            }
        }

        foreach (var level in Enum.GetValues<GraphicsLevel>())
        {
            Press(page, $"level.{Name(level)}");
            Expect(GraphicsOptions.Settings == new GraphicsSettings(level) && Saved == GraphicsOptions.Settings, $"scelta {level}, vale {GraphicsOptions.Settings} e sul disco c'è {Saved}");
            ItIsInUse(page, Data.ValuesOf(level), $"al livello {level}");
        }

        // Dalla croce si arriva a ogni riga e a «Indietro».
        page.Choices["level.high"].GrabFocus();
        var rows = new HashSet<Node>();
        for (var step = 0; step < 12 && Focus != page.BackButton; step++)
        {
            rows.Add(RowOf(Focus!));
            Tap(JoyButton.DpadDown);
        }

        Expect(rows.Count == 9 && Focus == page.BackButton, $"con la croce in giù si passa per {rows.Count} righe e si finisce su {Focus?.Name}");

        // Ogni voce, da sola, cambia sé stessa e il livello diventa «Personalizzata».
        var high = Data.Levels.High;
        foreach (var (voice, change, expected) in new (string, Action, GraphicsValues)[]
                 {
                     ("sincronia", () => Press(page.VSync), high with { VSync = false }),
                     ("limite", () => Press(page, "max_fps.120"), high with { MaxFps = 120 }),
                     ("scala", () => { page.RenderScale.GrabFocus(); Tap(JoyButton.DpadLeft); }, high with { RenderScale = 95 }),
                     ("ombre", () => Press(page, "shadows.off"), high with { Shadows = ShadowQuality.Off }),
                     ("antialiasing", () => Press(page, "antialiasing.x2"), high with { Antialiasing = Antialiasing.X2 }),
                     ("distanza", () => Press(page, "view_distance.short"), high with { ViewDistance = ViewDistance.Short }),
                     ("schermo", () => Press(page, "screen_mode.fullscreen"), high),
                 })
        {
            Press(page, "level.high");
            Expect(!page.CustomLabel.Visible, $"scelta Alta prima di cambiare {voice}, si legge ancora «Personalizzata»");
            change();
            Expect(GraphicsOptions.Settings.Custom && page.CustomLabel.Visible && !page.Choices.Where(choice => choice.Key.StartsWith("level.", StringComparison.Ordinal)).Any(choice => choice.Value.ButtonPressed),
                $"cambiando {voice} il livello non diventa «Personalizzata»");
            ItIsInUse(page, expected, $"cambiando {voice}");
        }

        Expect(_screen?.Mode == ScreenMode.Fullscreen, "scegliendo lo schermo intero la finestra non cambia");
        Press(page, "level.medium");
        Expect(_screen?.Mode == ScreenMode.Fullscreen, "scegliendo un livello si perde lo schermo intero");
        Press(page, "level.medium");
        Expect(page.Choices["level.medium"].ButtonPressed, "ripremendo il livello scelto il suo pulsante si alza");

        // «Mostra prestazioni» non è una voce del livello.
        var counter = _main.GetNode<FpsCounter>("FpsCounter");
        Expect(!counter.Visible, "i fotogrammi si vedono senza averli chiesti");
        Press(page.ShowPerformance);
        await Frames(2);
        Expect(counter.Visible && counter.Line.Text.Contains("fotogrammi", StringComparison.Ordinal) && counter.Layer > _main.Menu.Layer && !GraphicsOptions.Settings.Custom,
            $"«Mostra prestazioni»: visibile {counter.Visible}, «{counter.Line.Text}», {GraphicsOptions.Settings}");
        Press(page, "max_fps.30");
        await TheFrameLimitDoesNotTouchThePhysics();

        Tap(JoyButton.B);
        Expect(options.Visible && !page.Visible && Focus == options.GraphicsButton, "da «Grafica» con B non si torna alle Opzioni");
        Tap(JoyButton.B);
        Expect(_main.Menu.Home.Visible && Focus == _main.Menu.OptionsButton, "dalle Opzioni con B non si torna al menu");
    }

    private async Task ItLastsAndWorksWhilePlaying()
    {
        var kept = new GraphicsSettings(GraphicsLevel.Medium, true, ScreenMode.Fullscreen, MaxFps: 30, ShowPerformance: true);
        Expect(GraphicsOptions.Settings == kept && Engine.MaxFps == 30 && _screen?.Mode == ScreenMode.Fullscreen, $"alla riapertura la grafica è {GraphicsOptions.Settings}");

        _main.StartTestPlay();
        await Frames(2);
        var place = (TestPlay)_main.World.GetChild(0);
        var graphics = place.GetNode<LocationGraphics>("Graphics");
        ThePlaceUses(graphics, Data.Levels.Medium, "entrando in partita");

        Tap(JoyButton.Start);
        await Frames(2);
        var menu = _main.GameMenu!;
        menu.OptionsButton.GrabFocus();
        Tap(JoyButton.A);
        var page = await OpenThePage(menu.OptionsScreen!);
        var size = menu.Panel.GetCombinedMinimumSize();
        Expect(_host.GetTree().Paused && size.X <= 1920f && size.Y <= 1080f, $"in partita il gioco non è in pausa o la pagina chiede {size} pixel");
        foreach (var level in Enum.GetValues<GraphicsLevel>().Reverse())
        {
            Press(page, $"level.{Name(level)}");
            ItIsInUse(page, Data.ValuesOf(level), $"in partita, al livello {level}");
            ThePlaceUses(graphics, Data.ValuesOf(level), $"in partita, al livello {level}");
        }

        Tap(JoyButton.Start);
        Expect(menu.Home.Visible && Focus == menu.OptionsButton, "dalla pagina con Start non si torna al menu in partita");
        Tap(JoyButton.A);
        Expect(menu.OptionsScreen!.Visible && !page.Visible && Focus?.IsVisibleInTree() == true, "riaprendo le Opzioni non si riparte dalla prima pagina");
        Tap(JoyButton.Start);
        Tap(JoyButton.Start);
        await Frames(2);
        Expect(!menu.Visible && !_host.GetTree().Paused, "non si torna a giocare");
        AnEnemyInRangeIsClear(place, graphics);
    }

    // Con Bassa in uso (distanza corta): un nemico in fondo alla portata più lunga, quella della mira o di un'arma, sta
    // dentro l'inquadratura e prima della nebbia, anche dalla parte opposta alla spalla e con la camera più indietro.
    private void AnEnemyInRangeIsClear(TestPlay place, LocationGraphics graphics)
    {
        var camera = place.GetNode<ThirdPersonCamera>("ThirdPersonCamera");
        var reach = Math.Max(camera.AimRange, _main.Simulation!.Content.Abilities.All.Max(ability => (float)ability.Targeting.Range));
        Expect(GraphicsOptions.Values!.ViewDistance == ViewDistance.Short, "la distanza non è quella corta");
        place.Player.GlobalPosition = new Vector3(0f, 0f, 3f);
        for (var degrees = 0; degrees < 360; degrees += 45)
        {
            camera.SetLook(Mathf.DegToRad(degrees), 0f);
            camera._Process(5);
            var enemy = place.Player.GlobalPosition + (Vector3.Forward.Rotated(Vector3.Up, Mathf.DegToRad(degrees)) * reach);
            place.Dummy!.GlobalPosition = enemy;
            foreach (var height in new[] { 0f, 1.6f })
            {
                var point = enemy + (Vector3.Up * height);
                var distance = camera.GlobalPosition.DistanceTo(point);
                Expect(camera.IsPositionInFrustum(point) && graphics.Environment.FogEnabled && distance < graphics.Environment.FogDepthBegin,
                    $"a {degrees}° un nemico a {reach} m è a {distance:0.0} m dalla camera, la nebbia comincia a {graphics.Environment.FogDepthBegin} e si disegna fino a {camera.Far}");
            }
        }
    }

    private async Task TheFrameLimitDoesNotTouchThePhysics()
    {
        var (frames, steps, ticks) = (Engine.GetProcessFrames(), Engine.GetPhysicsFrames(), Time.GetTicksUsec());
        await _host.ToSignal(_host.GetTree().CreateTimer(2), SceneTreeTimer.SignalName.Timeout);
        var seconds = (Time.GetTicksUsec() - ticks) / 1e6;
        var (perSecond, stepsPerSecond) = ((Engine.GetProcessFrames() - frames) / seconds, (Engine.GetPhysicsFrames() - steps) / seconds);
        Expect(Engine.PhysicsTicksPerSecond == 60 && stepsPerSecond is > 54 and < 66 && perSecond < 33,
            $"col limite a 30 i fotogrammi sono {perSecond:0.0} al secondo e i passi di fisica {stepsPerSecond:0.0}, attesi 30 e 60");
    }

    private void ItIsInUse(GraphicsScreen page, GraphicsValues values, string when)
    {
        var samples = values.Antialiasing switch { Antialiasing.X2 => Viewport.Msaa.Msaa2X, Antialiasing.X4 => Viewport.Msaa.Msaa4X, _ => Viewport.Msaa.Disabled };
        var atlas = Data.DetailOf(values.Shadows)?.AtlasSize ?? 0;
        Expect(GraphicsOptions.Values == values && Root.Msaa3D == samples && Mathf.IsEqualApprox(Root.Scaling3DScale, values.RenderScale / 100f)
            && Root.PositionalShadowAtlasSize == atlas && Engine.MaxFps == values.MaxFps && _screen?.VSync == values.VSync,
            $"{when} il motore ha {Root.Msaa3D}, scala {Root.Scaling3DScale}, ombre {Root.PositionalShadowAtlasSize}, limite {Engine.MaxFps}, sincronia {_screen?.VSync}; attesi {values}");
        var pressed = page.Choices.Where(choice => choice.Value.ButtonPressed).Select(choice => choice.Key).Where(name => !name.StartsWith("level.", StringComparison.Ordinal)).ToList();
        var shown = new[] { $"screen_mode.{Name(GraphicsOptions.Settings.ScreenMode)}", $"max_fps.{values.MaxFps}", $"shadows.{Name(values.Shadows)}", $"antialiasing.{Name(values.Antialiasing)}", $"view_distance.{Name(values.ViewDistance)}" };
        Expect(pressed.SequenceEqual(shown) && page.VSync.ButtonPressed == values.VSync && page.RenderScale.Value == values.RenderScale && page.RenderScaleValue.Text == $"{values.RenderScale} %",
            $"{when} la pagina mostra {string.Join(", ", pressed)}, {page.RenderScaleValue.Text}; attesi {values}");
    }

    private void ThePlaceUses(LocationGraphics place, GraphicsValues values, string when)
    {
        var (range, shadows, environment) = (Data.RangeOf(values.ViewDistance, place.InDungeon), Data.DetailOf(values.Shadows), place.Environment);
        Expect(Near(place.Camera.Far, range.CameraFar) && environment.FogEnabled && environment.FogMode == Godot.Environment.FogModeEnum.Depth && environment.FogDensity == 1f
            && Near(environment.FogDepthBegin, range.FogBegin) && Near(environment.FogDepthEnd, range.FogEnd),
            $"{when} la camera arriva a {place.Camera.Far} m e la nebbia va da {environment.FogDepthBegin} a {environment.FogDepthEnd}; attesi {range}");
        Expect(place.Sun.ShadowEnabled == shadows is not null && (shadows is null || Near(place.Sun.DirectionalShadowMaxDistance, shadows.SunDistance)),
            $"{when} il sole fa ombra: {place.Sun.ShadowEnabled}, fino a {place.Sun.DirectionalShadowMaxDistance} m; attese {shadows}");
    }

    private async Task<GraphicsScreen> OpenThePage(OptionsScreen options)
    {
        await Frames(2);
        options.GraphicsButton.GrabFocus();
        Tap(JoyButton.A);
        await Frames(2);
        var page = options.GraphicsScreen;
        Expect(page.IsVisibleInTree() && !options.BackButton.IsVisibleInTree() && Focus is not null && page.IsAncestorOf(Focus), $"«Grafica» non apre la sua pagina (focus su {Focus?.Name})");
        return page;
    }

    private void Press(GraphicsScreen page, string choice) => Press(page.Choices[choice]);

    private void Press(BaseButton button)
    {
        button.GrabFocus();
        Tap(JoyButton.A);
    }

    private static Node RowOf(Control focus) => focus is Button and not CheckButton or HSlider ? focus.GetParent() : focus;

    private static void Save(GraphicsSettings graphics)
    {
        var store = new SettingsStore(SaveLocation.OpenStorage());
        store.Save(store.LoadOrCreate(Guid.NewGuid).Value with { Graphics = graphics });
    }

    private static string Name<T>(T value)
        where T : struct, Enum => value.ToString().ToLowerInvariant();

    private static bool Near(float used, double expected) => Math.Abs(used - expected) < 0.01;

    private void Expect(bool condition, string failure)
    {
        if (!condition)
        {
            _failures.Add($"grafica: {failure}");
        }
    }

    private static void Tap(JoyButton button)
    {
        foreach (var pressed in new[] { true, false })
        {
            Input.ParseInputEvent(new InputEventJoypadButton { ButtonIndex = button, Pressed = pressed });
            Input.FlushBufferedEvents();
        }
    }

    private async Task Frames(int count)
    {
        for (var i = 0; i < count; i++)
        {
            await _host.ToSignal(_host.GetTree(), SceneTree.SignalName.ProcessFrame);
        }
    }
}
