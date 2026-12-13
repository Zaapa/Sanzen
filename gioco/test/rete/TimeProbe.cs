using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Net.Protocol;
using Sanzen.Core.Rules.Time;
using Sanzen.Core.Save;
using Sanzen.Core.Sim;
using Sanzen.Gameplay;
using Sanzen.Net;
using Sanzen.Net.Transport;
using Sanzen.UI;
using Sanzen.World;

namespace Sanzen.Tests.Net;

/// <summary>
/// La prova a più processi dell'ora uguale per tutti (SNZ-23, livello 3), lanciata solo da strumenti/test-tempo: ogni processo è una
/// copia del gioco con la scena principale vera. Ognuno segna a che ora di gioco è, e che luce ha, con l'orologio di sistema, che è lo
/// stesso; alla fine l'ospite confronta ogni segno dei client con la sua ora di quel momento. Il client <c>lento</c> sta dietro una rete
/// con ritardo e perdite; <c>tardi</c> entra a partita iniziata, di notte, e aspetta un po' prima di creare il personaggio.
/// <para>Il giro <c>vero</c> ha la durata del giorno di <c>parametri.json</c>: F5 sull'ospite e sul client, messaggi impossibili, la
/// pausa dell'ospite e il mattino dopo. Il giro <c>giorno</c> ha un giorno di pochi minuti, e lo si guarda passare tutto.</para>
/// </summary>
public partial class TimeProbe : Node
{
    private const string Tag = "[test-tempo]";
    private const string Slow = "lento";
    private const string Late = "tardi";
    private const double StepTimeoutSec = 60;

    // Quanto può essere diversa l'ora di un client, in secondi reali: un minuto di gioco, col giorno di 20 minuti, ne dura 0,83.
    private const double ToleranceSec = 1;

    // Il primo messaggio aspetta che il client abbia aperto la scena, e il seguente arriva dopo 2 s.
    private const double EntryToleranceSec = 2;

    // Un salto arriva coi messaggi: entro questo tempo è arrivato a tutti, anche se il primo pacchetto si è perso.
    private const long JumpGraceMsec = 1500;

    // Fermarsi e ripartire vuole un messaggio anche lui, e poi il client recupera a metà velocità.
    private const long PauseGraceMsec = 3500;
    private const long SampleMsec = 50;

    private readonly List<Sample> _samples = [];
    private readonly List<(long From, long To)> _changes = [];
    private ProbeOptions _options = null!;
    private Main _main = null!;
    private DelayedLoopback? _slow;
    private string _role = "?";
    private string _steps = string.Empty;
    private ulong _deadlineMsec;
    private long _nextSample;
    private int _failures;
    private bool _finished;

    private TestPlay? Play => _main is { } main && main.World.GetChildCount() > 0 ? main.World.GetChild(0) as TestPlay : null;

    private MatchSync Match => Play!.GetNode<MatchSync>("Match");

    private GameCalendar Calendar => _main.Simulation!.State.Calendar;

    private double Elapsed => Calendar.TotalGameMinutes + (Calendar.HourOfDay * GameCalendar.MinutesPerHour) - Calendar.MinuteOfDay;

    private double MinutesPerSecond => GameCalendar.MinutesPerDay / (_main.Simulation!.Content.Parameters.Time.DayLengthRealMinutes * 60.0);

    public override async void _Ready()
    {
        try
        {
            // Anche col gioco in pausa la prova va avanti.
            ProcessMode = ProcessModeEnum.Always;
            _options = new ProbeOptions(OS.GetCmdlineUserArgs());
            _deadlineMsec = Time.GetTicksMsec() + (ulong)(_options.GetInt("timeout", 200) * 1000);
            _role = _options.Require("name");
            _steps = _options.Require("steps-dir");
            Localization.SetLanguage("it", persist: false);
            IContentSource content = new DiskContentSource(_options.Require("data-dir"));
            if (_role == "ospite")
            {
                CreateCampaign(content);
            }

            _main = GD.Load<PackedScene>("res://scenes/main.tscn").Instantiate<Main>();
            _main.StartsInTestScene = true;
            _main.ContentSource = content;
            _main.ProcessMode = ProcessModeEnum.Pausable;
            _main.DebugCommandsOverride = true;
            AddChild(_main);
            await NextFrame();
            _main.Session.Settings = NetworkSettings.Loopback(_options.RequireInt("port"), _options.GetInt("local-port", 0));
            _main.Session.Transport = new EnetUpnpTransport(() => new FakePortOpener(false, string.Empty));
            await (_role == "ospite" ? RunHost() : RunClient());
            Finish(_failures == 0 ? 0 : 1);
        }
        catch (Exception e)
        {
            Log($"ERRORE: {e.Message}");
            GD.PrintErr(e.ToString());
            Finish(2);
        }
    }

    public override void _Process(double delta)
    {
        if (!_finished && Time.GetTicksMsec() > _deadlineMsec)
        {
            Log("tempo scaduto");
            Finish(2);
        }

        var now = UnixMsec();
        if (now >= _nextSample && Play is { } play && Calendar.IsRunning)
        {
            _nextSample = now + SampleMsec;
            var sky = (ProceduralSkyMaterial)play.GetNode<WorldEnvironment>("WorldEnvironment").Environment.Sky.SkyMaterial;
            _samples.Add(new Sample(now, Elapsed, play.GetNode<DirectionalLight3D>("Sun").LightEnergy, sky.SkyTopColor.Luminance));
        }
    }

    public override void _ExitTree() => _slow?.Dispose();

    // ---------------------------------------------------------------- ospite

    private async Task RunHost()
    {
        var menu = _main.Menu!;
        menu.HostButton.EmitSignal(BaseButton.SignalName.Pressed);
        menu.HostScreen.Picker.CampaignButtons.FirstOrDefault()?.EmitSignal(BaseButton.SignalName.Pressed);
        menu.HostScreen.PlayButton.EmitSignal(BaseButton.SignalName.Pressed);
        await NextFrame();
        Step("aperta");
        await WaitStep($"{Slow}-dentro");
        if (_options.Get("round", "vero") == "vero")
        {
            await RunTrueDay();
        }
        else
        {
            await WaitUntil(() => _samples[^1].Elapsed - _samples[0].Elapsed > GameCalendar.MinutesPerDay + 60, 400);
            Log($"un giorno intero in {(_samples[^1].At - _samples[0].At) / 1000.0:0} s: {_samples[0].Elapsed:0} -> {_samples[^1].Elapsed:0}");
            Step("notte");
            await WaitStep($"{Late}-dentro");

            // Con 3 s i suoi segni, uno ogni 60 ms quando il PC è carico, erano appena meno dei 100 che servono.
            await Delay(5);
        }

        Step("fine");
        foreach (var name in new[] { Slow, Late })
        {
            Compare(name, [.. (await WaitStep($"{name}-segni")).Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(Sample.Parse)]);
        }
    }

    private async Task RunTrueDay()
    {
        // Senza salti: l'ora scorre da sé sul client, corretta ogni tanto.
        await Delay(7);

        // F5 sull'ospite, fino a notte.
        for (var hour = 0; hour < 5; hour++)
        {
            Push(TestPlay.HourKey);
            await Delay(0.2);
        }

        Log($"cinque ore dopo: {Calendar.Now}");
        await Delay(2);
        Step("notte");
        await WaitStep($"{Late}-dentro");

        // Messaggi che non si leggono o che dicono un'ora che non esiste.
        foreach (var message in new[]
        {
            new byte[] { 14 }, Message("{}"), Message("""{"day":0,"minuteOfDay":0,"partOfMinute":0,"totalGameMinutes":0,"isPassing":true}"""),
            Message("""{"day":1,"minuteOfDay":1440,"partOfMinute":0,"totalGameMinutes":0,"isPassing":true}"""), Message("""{"day":1,"minuteOfDay":0,"partOfMinute":1e999,"totalGameMinutes":0,"isPassing":true}"""),
            Message("""{"day":2147483647,"minuteOfDay":1439,"partOfMinute":0,"totalGameMinutes":9223372036854775807,"isPassing":true}"""),
        })
        {
            foreach (var peer in _main.Session.PeersInWorld)
            {
                Match.RpcId(peer, "ShowTime", message);
            }
        }

        await Delay(1);

        // L'ospite si ferma: i client non vanno avanti senza di lui.
        GetTree().Paused = true;
        _changes.Add((UnixMsec(), UnixMsec() + PauseGraceMsec));
        var still = Elapsed;
        await Delay(8);
        Check(Elapsed == still, "in pausa l'ora dell'ospite è ferma");
        GetTree().Paused = false;
        _changes.Add((UnixMsec(), UnixMsec() + PauseGraceMsec));
        await Delay(6);

        // Il mattino dopo, come fra poco farà il sonno.
        var day = Calendar.Day;
        Calendar.PassToMorning(_main.Simulation!.Content.Parameters.Time, _main.Simulation.Events.Publish, _main.SaveCampaign);
        Check(Calendar.Now == new GameTime(day + 1, _main.Simulation.Content.Parameters.Time.MorningHour, 0), $"si passa al mattino dopo: {Calendar.Now}");
        await Delay(4);
    }

    // Ogni segno del client contro l'ora e la luce dell'ospite in quel momento.
    private void Compare(string name, List<Sample> seen)
    {
        if (seen.Count == 0)
        {
            Check(false, $"{name} non ha mai saputo l'ora");
            return;
        }

        for (var index = 1; index < _samples.Count; index++)
        {
            if (_samples[index].Elapsed - _samples[index - 1].Elapsed > 30)
            {
                _changes.Add((_samples[index - 1].At - SampleMsec, _samples[index].At + JumpGraceMsec));
            }
        }

        // La luce si aggiorna ogni decimo di secondo da tutte e due le parti, e il giorno breve corre di più.
        var lightTolerance = 0.03f + (0.25f * (float)MinutesPerSecond * 0.025f);
        var (worst, settled, worstLight, count, steps, back) = (default((double Error, double After)), 0.0, 0f, 0, 0.0, 0.0);
        for (var index = 0; index < seen.Count; index++)
        {
            var sample = seen[index];
            if (_changes.Any(change => sample.At >= change.From && sample.At <= change.To) || HostAt(sample.At, at => at.At) is not { } host)
            {
                continue;
            }

            count++;
            var error = (sample.Elapsed - host.Elapsed) / MinutesPerSecond;
            settled = sample.At - seen[0].At > PauseGraceMsec ? Math.Max(settled, Math.Abs(error)) : settled;
            worst = Math.Abs(error) > Math.Abs(worst.Error) ? (error, (sample.At - seen[0].At) / 1000.0) : worst;
            if (sample.At - seen[0].At > 300 && HostAt(sample.Elapsed, at => at.Elapsed) is { } same)
            {
                worstLight = Math.Max(worstLight, Math.Max(Math.Abs(sample.Sun - same.Sun), Math.Abs(sample.Sky - same.Sky)));
            }

            if (index > 0)
            {
                // Quanto è andata più in là (o indietro) del tempo passato davvero fra due segni.
                var (passed, real) = ((sample.Elapsed - seen[index - 1].Elapsed) / MinutesPerSecond, (sample.At - seen[index - 1].At) / 1000.0);
                steps = _changes.Any(change => seen[index - 1].At <= change.To && sample.At >= change.From) ? steps : Math.Max(steps, passed - real);
                back = Math.Min(back, passed);
            }
        }

        Log(string.Create(CultureInfo.InvariantCulture,
            $"{name}: {count} segni confrontati su {seen.Count}; scarto al più {worst.Error:0.000} s = {worst.Error * MinutesPerSecond:0.00} minuti di gioco (dopo {worst.After:0.0} s), passato l'ingresso {settled:0.000} s; luce diversa al più di {worstLight:0.000} alla stessa ora, scatto in avanti al più {steps:0.000} s, all'indietro {back:0.000} s; il primo segno è di {(seen[0].Elapsed - HostAt(seen[0].At, at => at.At)?.Elapsed) / MinutesPerSecond:0.000} s"));
        Check(count > 100 && Math.Abs(worst.Error) <= EntryToleranceSec && settled <= ToleranceSec, $"{name} ha l'ora dell'ospite, entro {ToleranceSec} s reali ({EntryToleranceSec} appena entrato)");
        Check(worstLight <= lightTolerance, $"{name} ha la luce dell'ospite a quell'ora, entro {lightTolerance:0.000}");
        Check(back >= 0 && steps <= 0.35, $"l'ora di {name} non torna indietro e non fa scatti");
    }

    private Sample? HostAt(double at, Func<Sample, double> measure)
    {
        var next = _samples.FindIndex(sample => measure(sample) >= at);
        if (next <= 0)
        {
            return null;
        }

        var (before, after) = (_samples[next - 1], _samples[next]);
        var part = (at - measure(before)) / (measure(after) - measure(before));
        return new Sample((long)(before.At + ((after.At - before.At) * part)), before.Elapsed + ((after.Elapsed - before.Elapsed) * part), Mathf.Lerp(before.Sun, after.Sun, (float)part), Mathf.Lerp(before.Sky, after.Sky, (float)part));
    }

    // ---------------------------------------------------------------- client

    private async Task RunClient()
    {
        var target = _options.RequireInt("port");
        if (_options.GetInt("delay-msec", 0) is > 0 and var delay)
        {
            var proxy = _options.RequireInt("delay-port");
            _slow = new DelayedLoopback(proxy, proxy + 1, target, delay, _options.GetInt("loss-percent", 0));
            _slow.Start();
            target = proxy;
        }

        var menu = _main.Menu!;
        menu.JoinButton.EmitSignal(BaseButton.SignalName.Pressed);
        menu.JoinScreen.Address.Text = $"127.0.0.1:{target}";
        menu.JoinScreen.JoinButton.EmitSignal(BaseButton.SignalName.Pressed);
        await WaitUntil(() => Play is not null && Match.HostInWorld, StepTimeoutSec);
        var entered = Time.GetTicksMsec();
        var known = await WaitUntil(() => Calendar.IsRunning, 3);
        Check(known && !Calendar.IsDeciding, $"entrando sa l'ora dell'ospite dopo {Time.GetTicksMsec() - entered} ms: {Calendar.Now}");
        await WaitUntil(() => _main.JoinCreation is not null, StepTimeoutSec);

        // Dietro la schermata di creazione si vede già la luce giusta, e il tempo passa.
        await Delay(_role == Late ? 3 : 0.1);
        var screen = _main.JoinCreation ?? throw new InvalidOperationException("l'ospite non chiede di creare il personaggio");
        screen.CharacterNameEdit.Text = _role;
        screen.CharacterNameEdit.EmitSignal(LineEdit.SignalName.TextChanged, _role);
        screen.CreateButton.EmitSignal(BaseButton.SignalName.Pressed);
        await WaitUntil(() => Play?.Play is not null, StepTimeoutSec);
        Step($"{_role}-dentro");
        await WaitStep("notte");

        // F5 su un client non fa niente.
        var (before, now) = (Elapsed, Time.GetTicksMsec());
        Push(TestPlay.HourKey);
        await Delay(0.2);
        var moved = (Elapsed - before) / MinutesPerSecond;
        Check(Play!.DebugCommandsEnabled && known && moved < ((Time.GetTicksMsec() - now) / 1000.0) + 1, $"F5 sul client non sposta l'ora: in {(Time.GetTicksMsec() - now) / 1000.0:0.00} s ne passano {moved:0.00}");
        await WaitStep("fine");
        Step($"{_role}-segni", string.Join('\n', _samples));
        await Delay(1);
    }

    // ---------------------------------------------------------------- comuni

    private void CreateCampaign(IContentSource source)
    {
        var content = GameComposition.Compose(source).Value.Content;
        var storage = SaveLocation.OpenStorage();
        var member = new CampaignMember(new SettingsStore(storage).LoadOrCreate(Guid.NewGuid).Value.MemberId, "Ospite");
        var request = new NewGameRequest("Prova tempo", "Ospite", new("human"), new("warrior"), new("blacksmith"));
        var store = new CampaignStore(storage, content);
        var created = NewGame.Create(store, content, Guid.NewGuid(), "Prova tempo", request.ToCharacter(Guid.NewGuid(), member, Main.BaseCampStart), "test", DateTimeOffset.Now);

        // Il giorno 2 alle 16:30: con una luce che non è quella disegnata.
        store.Save(created.Value with { Time = new CampaignTime(2, 990, 1440 + 990) }, DateTimeOffset.Now);
    }

    private static byte[] Message(string json) => [14, .. json.ToUtf8Buffer()];

    private static long UnixMsec() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

    private void Push(Key key)
    {
        GetViewport().PushInput(new InputEventKey { PhysicalKeycode = key, Keycode = key, Pressed = true });
        GetViewport().PushInput(new InputEventKey { PhysicalKeycode = key, Keycode = key, Pressed = false });
    }

    private void Step(string name, string content = "ok") => StepFiles.WriteAtomically(Path.Combine(_steps, name + ".txt"), content);

    private async Task<string> WaitStep(string name)
    {
        var path = Path.Combine(_steps, name + ".txt");
        if (!await WaitUntil(() => File.Exists(path), _options.GetInt("timeout", 200)))
        {
            throw new TimeoutException($"il passo «{name}» non è arrivato");
        }

        return StepFiles.ReadAllText(path);
    }

    private void Finish(int code)
    {
        if (_finished)
        {
            return;
        }

        _finished = true;
        Callable.From(() =>
        {
            GetTree().Paused = false;
            _main?.Session.Leave();
            Log($"uscita col codice {code}");
            GameExit.Quit(GetTree(), code);
        }).CallDeferred();
    }

    private void Check(bool ok, string message)
    {
        Log((ok ? "OK " : "FALLITO ") + message);
        if (!ok)
        {
            _failures++;
        }
    }

    private void Log(string message) => GD.Print($"{Tag} {_role}: {message}");

    private async Task<bool> WaitUntil(Func<bool> condition, double timeoutSec)
    {
        var deadline = Time.GetTicksMsec() + (ulong)(timeoutSec * 1000);
        while (!condition())
        {
            if (_finished || Time.GetTicksMsec() > deadline)
            {
                return false;
            }

            await NextFrame();
        }

        return true;
    }

    private async Task NextFrame() => await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

    private async Task Delay(double seconds) => await ToSignal(GetTree().CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);

    /// <summary>A che ora di gioco era un processo, e che luce aveva, in un istante dell'orologio di sistema.</summary>
    private sealed record Sample(long At, double Elapsed, float Sun, float Sky)
    {
        public override string ToString() => string.Create(CultureInfo.InvariantCulture, $"{At} {Elapsed:R} {Sun:R} {Sky:R}");

        public static Sample Parse(string line)
        {
            var parts = line.Split(' ');
            return new Sample(long.Parse(parts[0], CultureInfo.InvariantCulture), double.Parse(parts[1], CultureInfo.InvariantCulture), float.Parse(parts[2], CultureInfo.InvariantCulture), float.Parse(parts[3], CultureInfo.InvariantCulture));
        }
    }
}
