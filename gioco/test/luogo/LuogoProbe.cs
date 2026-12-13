using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Levels;
using Sanzen.Core.Save;
using Sanzen.Tests.Net;
using Sanzen.World;

namespace Sanzen.Tests;

/// <summary>
/// La prova dalla riga di comando del luogo da provare (SNZ-131): ogni processo è una copia del gioco con la scena principale
/// vera, la sua cartella dei salvataggi e i parametri veri dopo <c>--</c>, compresi uno o più <c>--luogo=…</c> così come li
/// scriverebbe la persona. Con <c>--passo=prima</c> crea una partita col personaggio al campo base e scrive il suo id in
/// <c>--campagna=&lt;file&gt;</c>; con <c>--passo=riprendi</c> riprende quella. Poi fa «Continua» e controlla che il personaggio
/// sia nel luogo <c>--atteso=&lt;nome&gt;</c> (in piedi, con la luce del luogo, la riga di misura con F11 e che si cammini) o,
/// con <c>--atteso=nessuno</c>, al campo base senza nessun luogo aperto. <c>--comandi=si|no</c> accende o spegne i comandi di
/// prova al posto della build. Chiude la scena (che salva dov'è il personaggio) e il motore col codice dell'esito.
/// Si lancia solo con strumenti/test-luogo.
/// </summary>
public partial class LuogoProbe : Node
{
    private const string Tag = "[test-luogo]";
    private const string MainScene = "res://scenes/main.tscn";
    private const string Nobody = "nessuno";
    private const float Sink = 0.5f;
    private const float Tolerance = 0.05f;

    private int _failures;

    public override async void _Ready()
    {
        var code = 2;
        try
        {
            code = await Run(new ProbeOptions(OS.GetCmdlineUserArgs())) ? 0 : 1;
        }
        catch (Exception e)
        {
            GD.PrintErr($"{Tag} ERRORE: {e}");
        }

        GD.Print($"{Tag} esito {code}");
        GameExit.Quit(GetTree(), code);
    }

    private async Task<bool> Run(ProbeOptions options)
    {
        var step = options.Require("passo");
        var idFile = options.Require("campagna");
        var expected = options.Require("atteso");
        bool? commands = options.Get("comandi", string.Empty) switch { "si" => true, "no" => false, _ => null };
        Log($"passo {step}, atteso {expected}, comandi {commands?.ToString() ?? "della build"}, argomenti: {string.Join(' ', OS.GetCmdlineUserArgs().Where(a => a.StartsWith(LevelTrial.Argument, StringComparison.Ordinal)).Select(a => $"«{a}»"))}");

        var main = GD.Load<PackedScene>(MainScene).Instantiate<Main>();
        main.DebugCommandsOverride = commands;
        AddChild(main);
        await Frames(1);
        var content = main.Simulation!.Content;
        var store = new CampaignStore(SaveLocation.OpenStorage(), content);
        Guid campaignId;
        if (step == "prima")
        {
            campaignId = Guid.NewGuid();
            var character = new NewCharacter(Guid.NewGuid(), new CampaignMember(main.Session.MemberId, "Prova"), "Prova",
                content.Races.All[0].Id, content.Classes.All[0].Id, content.Jobs.All[0].Id, main.Places.BaseCamp);
            var created = CharacterCreation.Add(store.Create(campaignId, "Prova luogo", "test", DateTimeOffset.Now).Value, content, character);
            store.Save(created.Value, DateTimeOffset.Now);
            File.WriteAllText(idFile, campaignId.ToString("D"));
        }
        else
        {
            campaignId = Guid.Parse(File.ReadAllText(idFile).Trim());
            var saved = store.Load(campaignId).Value.Characters[0].Location;
            Log($"punto salvato prima di riprendere: {saved}");
            if (options.Get("salvato-nel-luogo", string.Empty) == "si")
            {
                Check(LevelTrial.Covers(saved.X), $"il punto salvato ({saved}) non è nel luogo da provare: la prova di ripresa non dice niente");
            }
        }

        main.ContinueCampaign(campaignId);
        await Physics(40);
        var play = (TestPlay)main.World.GetChild(0);
        var trial = play.GetNode<LevelTrial>("LevelTrial");
        var player = play.Player;
        Log($"luogo aperto {trial.Level?.Plan.Level.Name ?? Nobody}, arrivo {trial.Arrival?.ToString() ?? "-"}, personaggio in {player.GlobalPosition}");

        if (expected == Nobody)
        {
            Check(trial.Shown is null && trial.Level is null, $"nessun luogo atteso, ma è aperto {trial.Level?.Plan.Level.Name}");
            Check(!LevelTrial.Covers(player.GlobalPosition.X), $"il personaggio è nella zona dei luoghi da provare ({player.GlobalPosition})");
            var start = main.PointOf(main.Places.BaseCamp);
            Check(play.Places?.Current?.Name == "campo_base", $"il campo base non si vede: {play.Places?.Current?.Name}");
            Check(player.GlobalPosition.DistanceTo(start) <= Sink, $"il personaggio è in {player.GlobalPosition}, non al campo base {start}");
        }
        else
        {
            await InThePlace(play, trial, expected);
        }

        RemoveChild(main);
        main.Free();
        var after = store.Load(campaignId).Value.Characters[0].Location;
        Log($"punto salvato chiudendo: {after}");
        return _failures == 0;
    }

    private async Task InThePlace(TestPlay play, LevelTrial trial, string expected)
    {
        var player = play.Player;
        if (trial.Level is not { } level || trial.Arrival is not { } arrival)
        {
            Check(false, $"atteso il luogo {expected}, non è aperto niente");
            return;
        }

        var kind = level.Plan.Level;
        Check(kind.Name == expected, $"aperto {kind.Name}, atteso {expected}");
        Check(LevelTrial.Covers(player.GlobalPosition.X), $"il personaggio non è nel luogo ({player.GlobalPosition})");
        Check(player.GlobalPosition.DistanceTo(arrival) <= Sink && player.GlobalPosition.Y >= arrival.Y - Sink, $"il personaggio arriva in {arrival} ma dopo 40 fotogrammi è in {player.GlobalPosition}");

        // La luce e l'ambiente del luogo, che all'aperto seguono l'ora (SNZ-23); un edificio tiene quelli della scena di prova.
        var sun = play.GetNode<DirectionalLight3D>("Sun");
        var environment = play.GetNode<WorldEnvironment>("WorldEnvironment").Environment;
        if (kind.Kind != LevelKind.Building)
        {
            Check(sun.Visible != kind.Indoor, $"{kind.Name} è {(kind.Indoor ? "al chiuso" : "all'aperto")} e il sole {(sun.Visible ? "c'è" : "non c'è")}");
            var surroundings = GameScenes.Instantiate<Node3D>(LevelPlace.SurroundingsScene(kind.Surroundings));
            var own = surroundings.GetNode<WorldEnvironment>("WorldEnvironment").Environment;
            Check(own.BackgroundMode == environment.BackgroundMode && own.BackgroundColor == environment.BackgroundColor && own.AmbientLightColor == environment.AmbientLightColor
                && (!kind.Indoor || own.AmbientLightEnergy == environment.AmbientLightEnergy) && own.FogEnabled == environment.FogEnabled,
                $"l'ambiente della scena non è quello di {kind.Surroundings}");
            surroundings.Free();
            Log($"ambiente {kind.Surroundings}, sole {(sun.Visible ? "acceso" : "spento")}");
        }
        else
        {
            var fresh = GD.Load<PackedScene>("res://scenes/world/test_play.tscn").Instantiate<Node3D>();
            Check(sun.Visible == fresh.GetNode<DirectionalLight3D>("Sun").Visible, "un edificio ha cambiato il sole della scena di prova");
            fresh.Free();
            Log("edificio: ambiente e sole della scena di prova");
        }

        // F11: la riga di misura.
        var line = play.Performance;
        Check(line is not null && !line.Visible, "la riga di misura manca o è già a schermo prima di F11");
        Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = Key.F11, Keycode = Key.F11, Pressed = true });
        await Frames(3);
        Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = Key.F11, Keycode = Key.F11, Pressed = false });
        await Frames(3);
        Check(line is { Visible: true } && line.Line.Text.Length > 0, $"con F11 la riga di misura non si vede («{line?.Line.Text}»)");
        Log($"F11: «{line?.Line.Text}»");

        // Si cammina: in avanti per un secondo, senza cadere sotto il pavimento.
        var before = player.GlobalPosition;
        Input.ActionPress("move_up");
        await Physics(60);
        Input.ActionRelease("move_up");
        await Physics(10);
        var walked = new Vector2(player.GlobalPosition.X - before.X, player.GlobalPosition.Z - before.Z).Length();
        Log($"camminata: da {before} a {player.GlobalPosition}, {walked.ToString("0.00", CultureInfo.InvariantCulture)} m");
        Check(walked > 0.5f, $"in un secondo di cammino il personaggio si è mosso di {walked} m");
        Check(player.GlobalPosition.Y >= before.Y - Sink, $"camminando il personaggio cade da {before.Y} a {player.GlobalPosition.Y}");
    }

    private void Check(bool ok, string failure)
    {
        if (!ok)
        {
            _failures++;
            GD.PrintErr($"{Tag} FALLITO: {failure}");
        }
    }

    private static void Log(string line) => GD.Print($"{Tag} {line}");

    private async Task Frames(int count)
    {
        for (var i = 0; i < count; i++)
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
    }

    private async Task Physics(int count)
    {
        for (var i = 0; i < count; i++)
        {
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        }
    }
}
