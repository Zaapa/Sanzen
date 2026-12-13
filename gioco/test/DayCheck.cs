using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Graphics;
using Sanzen.Core.Levels;
using Sanzen.Core.Rules.Time;
using Sanzen.Core.Save;
using Sanzen.World;
using Environment = Godot.Environment;

namespace Sanzen.Tests;

/// <summary>
/// Livello 2 del tempo di gioco (SNZ-23): chiusa al giorno 3 alle 14:00 la partita riparte da lì; il tempo scorre solo a partita
/// aperta e in pausa è fermo; l'ora non si legge mai a schermo, salvo nella riga di misura coi comandi di prova; la luce cambia
/// all'aperto, a ogni livello di grafica, partendo da quella del luogo, e al chiuso no.
/// </summary>
public sealed class DayCheck
{
    private const int Afternoon = 14 * 60;
    private const float Tolerance = 0.002f;

    private readonly List<string> _failures = [];
    private readonly Node _host;
    private readonly PackedScene _mainScene;
    private Main _main = null!;

    private DayCheck(Node host, PackedScene mainScene) => (_host, _mainScene) = (host, mainScene);

    private TestPlay Play => (TestPlay)_main.World.GetChild(0);

    private GameCalendar Calendar => _main.Simulation!.State.Calendar;

    private DirectionalLight3D Sun => Play.GetNode<DirectionalLight3D>("Sun");

    private Environment Surroundings => Play.GetNode<WorldEnvironment>("WorldEnvironment").Environment;

    public static async Task<List<string>> Run(Node host, PackedScene mainScene)
    {
        var root = SaveLocation.FromCommandLine();
        if (root is null)
        {
            return [$"tempo: la prova non ha la cartella di prova ({SaveLocation.SavesDirArgument}<cartella> dopo --)"];
        }

        var campaigns = Path.Combine(root, CampaignStore.CampaignsDirectory);
        var check = new DayCheck(host, mainScene);
        DeleteDirectory(campaigns);
        try
        {
            await check.TheDayGoesOnWhereItStopped();
            await check.WithoutTestCommands_TheTimeCannotBeMoved();
            await check.TheLightFollowsTheHour();
        }
        finally
        {
            DeleteDirectory(campaigns);
        }

        return check._failures;
    }

    private async Task TheDayGoesOnWhereItStopped()
    {
        var campaignId = await Open(null, new CampaignTime(3, Afternoon, (2 * 1440) + Afternoon));
        var start = Calendar.TotalGameMinutes;
        Expect(Calendar.Now is { Day: 3, Hour: 14, Minute: < 2 } && Calendar.IsDeciding, $"salvata al giorno 3 alle 14:00, la partita riparte da {Calendar.Now}");

        // Il tempo passa a partita aperta, e in pausa è fermo.
        await Seconds(2);
        var expected = 2 * 1440 / (_main.Simulation!.Content.Parameters.Time.DayLengthRealMinutes * 60.0);
        var passed = Calendar.TotalGameMinutes - start;
        Expect(passed >= expected - 1.5 && passed <= expected + 3, $"in 2 secondi passano {passed} minuti di gioco, attesi circa {expected:0.0}");
        _host.GetTree().Paused = true;
        var still = Calendar.HourOfDay;
        await Seconds(0.5);
        Expect(Calendar.HourOfDay == still, "col gioco in pausa il tempo passa");
        _host.GetTree().Paused = false;

        // L'ora e il giorno non si leggono: la persona non li vuole a schermo.
        var now = Calendar.Now.GetValueOrDefault();
        var read = TextsOnScreen(_main).Where(text => text.Contains("Giorno", StringComparison.OrdinalIgnoreCase) || text.Contains("14:", StringComparison.Ordinal)).ToList();
        Expect(read.Count == 0, $"a schermo si legge il tempo: «{string.Join("», «", read)}»");

        // Coi comandi di prova sì, nella riga di misura.
        Push(TestPlay.PerformanceKey);
        await Frames(3);
        var line = Play.Performance!.Line.Text;
        Expect(line.Contains("giorno 3", StringComparison.Ordinal) && line.Contains("14:", StringComparison.Ordinal), $"la riga di misura non dice il giorno e l'ora: «{line}»");

        // Un'ora in più col comando di prova, fin oltre mezzanotte.
        for (var press = 0; press < 10; press++)
        {
            Push(TestPlay.HourKey);
        }

        await Frames(1);
        Expect(Calendar.Now is { Day: 4, Hour: 0 } after && after.Minute >= now.Minute, $"dieci ore dopo le 14 del giorno 3 sono {Calendar.Now}");

        // Si chiude il gioco, e si riprende.
        var closed = Calendar.TotalGameMinutes;
        Close();
        Expect(!IsOpen(_main), "chiuso il gioco il tempo non si ferma");
        var saved = new CampaignStore(SaveLocation.OpenStorage(), _main.Simulation!.Content).Load(campaignId).Value.Time;
        Expect(saved.TotalGameMinutes == closed && saved.GameDay == 4, $"chiuso al minuto {closed}, nel salvataggio c'è {saved}");
        _main.Free();
        await Seconds(0.5);
        await Open(campaignId, null);
        Expect(Calendar.TotalGameMinutes - closed is 0 or 1 && Calendar.Now is { Day: 4 }, $"chiuso al minuto {closed}, si riparte da {Calendar.TotalGameMinutes} ({Calendar.Now})");
        Close();
        _main.Free();
    }

    private async Task WithoutTestCommands_TheTimeCannotBeMoved()
    {
        await Open(null, new CampaignTime(1, 600, 600), debugCommands: false);
        Push(TestPlay.HourKey);
        await Frames(1);
        Expect(Calendar.Now is { Hour: 10 }, $"senza i comandi di prova {TestPlay.HourKey} sposta l'ora: {Calendar.Now}");
        Close();
        _main.Free();
    }

    private async Task TheLightFollowsTheHour()
    {
        await Open(null, new CampaignTime(1, 750, 750));
        var own = GD.Load<PackedScene>("res://scenes/world/test_play.tscn").Instantiate<Node3D>();
        await SameLightAs(own, "la scena di prova alle 12:30");
        await At(0);
        await ItIsNight("la scena di prova");

        // La notte non passa alla scena da cui nasce il luogo.
        var fresh = GD.Load<PackedScene>("res://scenes/world/test_play.tscn").Instantiate<Node3D>();
        Expect(SkyOf(EnvironmentOf(fresh)).SkyTopColor != SkyOf(Surroundings).SkyTopColor, "di notte cambia anche la scena salvata del luogo");
        fresh.Free();
        own.Free();

        // Ogni livello di grafica ha la stessa notte, e tiene le sue ombre.
        var before = GraphicsOptions.Settings;
        foreach (var level in Enum.GetValues<GraphicsLevel>())
        {
            GraphicsOptions.Use(before.Choose(level));
            await At(0);
            await ItIsNight($"la scena di prova a {level}");
            var shadows = GraphicsOptions.Data!.DetailOf(GraphicsOptions.Values!.Shadows);
            Expect(Sun.ShadowEnabled == shadows is not null, $"di notte a {level} le ombre sono {Sun.ShadowEnabled}");
        }

        GraphicsOptions.Use(before);

        // Passaggi dolci: in un giorno intero, di minuto in minuto, la luce non salta.
        var last = (Energy: Sun.LightEnergy, Sky: SkyOf(Surroundings).SkyTopColor, Towards: Sun.GlobalBasis.Z);
        for (var minute = 2; minute < 1440; minute += 2)
        {
            Calendar.Decide(1, minute, minute);
            Light(Play);
            var now = (Energy: Sun.LightEnergy, Sky: SkyOf(Surroundings).SkyTopColor, Towards: Sun.GlobalBasis.Z);
            var turned = Mathf.RadToDeg(last.Towards.AngleTo(now.Towards));
            Expect(Math.Abs(now.Energy - last.Energy) < 0.05f && Math.Abs(now.Sky.Luminance - last.Sky.Luminance) < 0.05f && (turned < 2f || Math.Min(now.Energy, last.Energy) < 0.001f), $"al minuto {minute} la luce salta: forza da {last.Energy} a {now.Energy}, sole girato di {turned}°");
            Expect(now.Towards.Y > 0.05f, $"al minuto {minute} il sole è sotto l'orizzonte ({now.Towards})");
            last = now;
        }

        await EveryPlaceKeepsItsOwn();
        await AnOrdinaryFrameAllocatesLittle();
        Close();
        Expect(!IsOpen(_main), "fuori dalla partita il tempo è ancora in corso");
        _main.Free();
    }

    private async Task EveryPlaceKeepsItsOwn()
    {
        var levels = _main.Levels!.All.Where(level => level.Kind != LevelKind.Building).ToList();
        var trial = Play.GetNode<LevelTrial>("LevelTrial");
        foreach (var level in new[] { levels.First(level => level.Indoor), levels.First(level => !level.Indoor), levels.First(level => level.Indoor) })
        {
            trial.Go(level.Name);
            var own = GameScenes.Instantiate<Node3D>(LevelPlace.SurroundingsScene(level.Surroundings));
            await SameLightAs(own, level.File);
            await At(0);
            if (level.Indoor)
            {
                await SameLightAs(own, $"{level.File}, al chiuso", 0);
            }
            else
            {
                await ItIsNight(level.File);
            }

            own.Free();
        }
    }

    private async Task AnOrdinaryFrameAllocatesLittle()
    {
        Play.GetNode<LevelTrial>("LevelTrial").Go(_main.Levels!.All.First(level => level is { Indoor: false, Kind: not LevelKind.Building }).Name);
        await Seconds(0.5);
        var probe = new AllocationProbe();
        Play.AddChild(probe);
        await probe.Finished;
        GD.Print($"[test-game] tempo: con la luce che cambia {probe.Frames} fotogrammi e {probe.Steps} passi allocano {probe.Bytes} byte");
        Expect(probe.Bytes < CameraCheck.MaxFrameBytes * (probe.Frames + probe.Steps), $"{probe.Frames} fotogrammi allocano {probe.Bytes} byte");
    }

    private async Task SameLightAs(Node3D own, string what, double hour = 12.5)
    {
        await At(hour);
        var environment = EnvironmentOf(own);
        Expect(Math.Abs(Surroundings.AmbientLightEnergy - environment.AmbientLightEnergy) < Tolerance && Surroundings.BackgroundMode == environment.BackgroundMode && Surroundings.AmbientLightColor == environment.AmbientLightColor,
            $"{what}: la luce d'ambiente è {Surroundings.AmbientLightEnergy}, del luogo {environment.AmbientLightEnergy}");
        if (own.GetNodeOrNull<DirectionalLight3D>("Sun") is not { } sun)
        {
            return;
        }

        Expect(Near(Sun.LightColor, sun.LightColor) && Math.Abs(Sun.LightEnergy - sun.LightEnergy) < Tolerance && Sun.Basis.Z.DistanceTo(sun.Basis.Z) < 0.01f,
            $"{what}: il sole è {Sun.LightColor} {Sun.LightEnergy} verso {Sun.Basis.Z}, quello del luogo {sun.LightColor} {sun.LightEnergy} verso {sun.Basis.Z}");
        var (mine, its) = (SkyOf(Surroundings), SkyOf(environment));
        Expect(Near(mine.SkyTopColor, its.SkyTopColor) && Near(mine.SkyHorizonColor, its.SkyHorizonColor) && Near(mine.GroundHorizonColor, its.GroundHorizonColor) && Math.Abs(mine.SunAngleMax - its.SunAngleMax) < 0.1f,
            $"{what}: il cielo è {mine.SkyTopColor}, quello del luogo {its.SkyTopColor}");
    }

    private async Task ItIsNight(string what)
    {
        var day = (Sun.LightEnergy, Sky: SkyOf(Surroundings).SkyTopColor.Luminance);
        await At(12.5);
        var noon = (Sun.LightEnergy, Sky: SkyOf(Surroundings).SkyTopColor.Luminance, Surroundings.AmbientLightEnergy);
        await At(0);
        Expect(day.LightEnergy > 0 && day.LightEnergy < noon.LightEnergy * 0.6f && day.Sky < noon.Sky * 0.5f && Surroundings.AmbientLightEnergy > noon.AmbientLightEnergy && Sun.LightColor.B > Sun.LightColor.R,
            $"{what}: a mezzanotte il sole ha forza {day.LightEnergy} e colore {Sun.LightColor}, il cielo {day.Sky}; a mezzogiorno {noon.LightEnergy} e {noon.Sky}");
    }

    // L'ora cambia e la luce si aggiorna da sé, in gioco.
    private async Task At(double hour)
    {
        var minute = (int)(hour * 60);
        Calendar.Decide(1, minute, minute);
        await Seconds(0.2);
        Calendar.Decide(1, minute, minute);
        Light(Play);
    }

    private static void Light(TestPlay play) => play.GetNode<DayLight>("DayLight")._Process(10);

    private static bool IsOpen(Main main) => main.Simulation!.State.Calendar.IsRunning;

    private static Environment EnvironmentOf(Node3D place) => place.GetNode<WorldEnvironment>("WorldEnvironment").Environment;

    private static ProceduralSkyMaterial SkyOf(Environment environment) => (ProceduralSkyMaterial)environment.Sky.SkyMaterial;

    private static bool Near(Color a, Color b) => Math.Abs(a.R - b.R) + Math.Abs(a.G - b.G) + Math.Abs(a.B - b.B) < Tolerance;

    private static IEnumerable<string> TextsOnScreen(Node node) =>
        node.FindChildren("*", "Label", true, false).Cast<Label>().Where(label => label.IsVisibleInTree()).Select(label => label.Text)
            .Concat(node.FindChildren("*", "Button", true, false).Cast<Button>().Where(button => button.IsVisibleInTree()).Select(button => button.Text));

    private async Task<Guid> Open(Guid? existing, CampaignTime? time, bool debugCommands = true)
    {
        _main = _mainScene.Instantiate<Main>();
        _main.DebugCommandsOverride = debugCommands;
        _host.AddChild(_main);
        await Frames(1);
        var campaignId = existing ?? Guid.NewGuid();
        if (time is not null)
        {
            var content = _main.Simulation!.Content;
            var store = new CampaignStore(SaveLocation.OpenStorage(), content);
            var character = new NewCharacter(Guid.NewGuid(), new CampaignMember(_main.Session.MemberId, "Prova"), "Prova",
                content.Races.All[0].Id, content.Classes.All[0].Id, content.Jobs.All[0].Id, Main.BaseCampStart);
            var created = CharacterCreation.Add(store.Create(campaignId, "Prova tempo", "test", DateTimeOffset.Now).Value, content, character);
            store.Save(created.Value with { Time = time }, DateTimeOffset.Now);
        }

        Expect(Calendar.Now is null, $"nel menu il tempo è già {Calendar.Now}");
        _main.ContinueCampaign(campaignId);
        await _host.ToSignal(_host.GetTree(), SceneTree.SignalName.PhysicsFrame);
        return campaignId;
    }

    private void Close() => _host.RemoveChild(_main);

    private void Push(Key key)
    {
        _host.GetViewport().PushInput(new InputEventKey { PhysicalKeycode = key, Keycode = key, Pressed = true });
        _host.GetViewport().PushInput(new InputEventKey { PhysicalKeycode = key, Keycode = key, Pressed = false });
    }

    private async Task Frames(int count)
    {
        for (var frame = 0; frame < count; frame++)
        {
            await _host.ToSignal(_host.GetTree(), SceneTree.SignalName.ProcessFrame);
        }
    }

    private async Task Seconds(double seconds) =>
        await _host.ToSignal(_host.GetTree().CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);

    private void Expect(bool condition, string failure)
    {
        if (!condition)
        {
            _failures.Add(string.Create(CultureInfo.InvariantCulture, $"tempo: {failure}"));
        }
    }

    private static void DeleteDirectory(string path)
    {
        if (Directory.Exists(path))
        {
            Directory.Delete(path, recursive: true);
        }
    }
}
