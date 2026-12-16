using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Levels;
using Sanzen.World;

namespace Sanzen.Tests;

/// <summary>
/// Gli edifici a quote diverse (SNZ-143), scritto per strumenti/test-quote: apre il luogo di prova <c>prova/quote_campione</c>
/// (<c>prova/genera_quote.py</c>) nella scena di prova e ci fa camminare il personaggio con l'input simulato, una volta al passo e
/// una di corsa. Da terra sale le tre rampe di strada fino al terrapieno a +3 ed entra nella casa che ci sta; ne esce, sale la
/// scalinata fino al terrapieno a +6 ed entra nell'altra casa; poi torna giù fino a terra. Per tutta la strada un ospite finto
/// (<see cref="LoftCheck.HostView"/>, il terreno della scena e <c>MoveAuthority</c>) guarda gli stati, e non ne deve rifiutare nessuno.
/// </summary>
public static class QuoteCheck
{
    public const string Trial = "quote_campione";

    // Le misure del luogo di prova, in metri dall'angolo: le scrive prova/genera_quote.py.
    private const float StairsX = 8.5f;
    private const float LowerQuota = 3f;
    private const float UpperQuota = 6f;
    private static readonly Vector3 Start = new(8.5f, 0f, 55.5f);

    // Davanti alla casa bassa e alla alta (la porta è a sud), e dentro: la riga in cui si gira, la colonna della porta, dove si arriva.
    private static readonly (float Row, float DoorX, float InsideZ) Lower = (30f, 41f, 22f);
    private static readonly (float Row, float DoorX, float InsideZ) Upper = (18.5f, 22f, 11f);

    // Da quanto prima della porta si va al passo, e quanto prima ci si ferma: fermarsi porta ancora un po' più in là.
    private const float Slow = 2f;
    private const float Aim = 0.1f;

    // Entro quanto dalla quota attesa si sta sul piano.
    private const float OnTheFloor = 0.1f;

    // I gradi della camera verso nord, est, sud e ovest (attorno a y, nord è −z).
    private const float North = 0f;
    private const float East = -90f;
    private const float South = 180f;
    private const float West = 90f;

    public static async Task<List<string>> Run(Node host, PackedScene testPlayScene)
    {
        var failures = new List<string>();
        var content = ContentLoader.Load(new GodotContentSource("res://dati")).Value;
        var loaded = LevelLibrary.Load(LevelFiles.ReadAll(), content);
        if (!loaded.IsSuccess)
        {
            return [.. loaded.Errors.Select(error => $"i luoghi non si leggono: {error}")];
        }

        var play = testPlayScene.Instantiate<TestPlay>();
        play.DebugCommandsOverride = true;
        play.Levels = loaded.Value;
        play.Interactions = GameComposition.Interactions(content);
        host.AddChild(play);
        await Frames(host, 3);
        try
        {
            var trial = play.GetNode<LevelTrial>("LevelTrial");
            if (trial.Go(Trial) is { } refused)
            {
                return [$"il luogo di prova non si apre: {refused}"];
            }

            await Frames(host, 3);
            var corner = trial.Shown!.Position;
            foreach (var run in new[] { false, true })
            {
                failures.AddRange(await UpAndDown(host, play, corner, run));
            }
        }
        finally
        {
            ReleaseAll();
            host.RemoveChild(play);
            play.Free();
        }

        return failures;
    }

    // Su, nelle due case, e giù, senza mai mettere il personaggio a mano: un solo ospite guarda tutta la strada.
    private static async Task<List<string>> UpAndDown(Node host, TestPlay play, Vector3 corner, bool run)
    {
        var how = run ? "correndo" : "camminando";
        var failures = new List<string>();
        await PutPlayer(host, play, corner + Start);
        var watch = new Watch(play, corner);
        // Davanti a una porta si arriva al passo: fra le ante aperte restano 1,37 m, e di corsa ci si fermerebbe più in là.
        var legs = new (string Name, float Heading, bool Fast, Func<Vector3, bool> Until, float Quota)[]
        {
            ("su per le tre rampe di strada", North, true, at => at.Z < Lower.Row, LowerQuota),
            ("sul terrapieno a +3, verso la casa bassa", East, true, at => at.X > Lower.DoorX - Slow, LowerQuota),
            ("davanti alla casa bassa", East, false, at => at.X > Lower.DoorX - Aim, LowerQuota),
            ("dentro la casa bassa", North, true, at => at.Z < Lower.InsideZ, LowerQuota),
            ("fuori dalla casa bassa", South, true, at => at.Z > Lower.Row, LowerQuota),
            ("verso la scalinata", West, true, at => at.X < StairsX, LowerQuota),
            ("su per la scalinata", North, true, at => at.Z < Upper.Row, UpperQuota),
            ("sul terrapieno a +6, verso la casa alta", East, true, at => at.X > Upper.DoorX - Slow, UpperQuota),
            ("davanti alla casa alta", East, false, at => at.X > Upper.DoorX - Aim, UpperQuota),
            ("dentro la casa alta", North, true, at => at.Z < Upper.InsideZ, UpperQuota),
            ("fuori dalla casa alta", South, true, at => at.Z > Upper.Row, UpperQuota),
            ("verso la scalinata, in cima", West, true, at => at.X < StairsX, UpperQuota),
            ("giù per la scalinata e le rampe, fino a terra", South, true, at => at.Z > Start.Z - 3f, 0f),
        };

        foreach (var (name, heading, fast, until, quota) in legs)
        {
            var (arrived, end) = await watch.Go(host, heading, run && fast, until);
            GD.Print($"[quote] {how}, {name}: {(arrived ? "arrivato" : "NON arrivato")} in {end}; l'ospite ha visto {watch.Host.Seen} stati e ne ha rifiutati {watch.Host.Rejected}");
            if (!arrived)
            {
                failures.Add($"{how}, {name}: non si arriva, ci si ferma in {end}");
                break;
            }

            if (Math.Abs(end.Y - quota) > OnTheFloor)
            {
                failures.Add($"{how}, {name}: si arriva a quota {end.Y:0.00}, non a {quota}");
            }
        }

        if (watch.Host.Rejected > 0)
        {
            failures.Add($"{how}: l'ospite rifiuta {watch.Host.Rejected} stati su {watch.Host.Seen}, l'ultimo {watch.Host.Last}");
        }

        GD.Print($"[quote] {how}: più in alto a {watch.Highest:0.000}; per l'ospite in piedi non ci si stava {watch.Host.Unfit} volte");
        return failures;
    }

    /// <summary>Il personaggio che va, e l'ospite che lo guarda a ogni passo, anche da fermo.</summary>
    private sealed class Watch(TestPlay play, Vector3 corner)
    {
        // Quanto si aspetta, da fermi, perché il corpo si giri verso la camera.
        private const int Settle = 20;

        // Il tetto di una tratta.
        private const float MaxSeconds = 20f;

        private int _step;

        public LoftCheck.HostView Host { get; } = new(play, play.Player.Parameters!, play.Player.GlobalPosition, play.Player.GlobalRotation.Y);

        public float Highest { get; private set; } = float.NegativeInfinity;

        public async Task<(bool Arrived, Vector3 End)> Go(Node host, float heading, bool run, Func<Vector3, bool> until)
        {
            var pitch = play.Camera.LookPitch;
            play.Camera.SetLook(Mathf.DegToRad(heading), pitch);
            await Frames(host, Settle);
            Input.ActionPress("move_up");
            if (run)
            {
                Input.ActionPress("run");
            }

            var arrived = false;
            for (var frame = 0; frame < MaxSeconds * Engine.PhysicsTicksPerSecond && !arrived; frame++)
            {
                play.Camera.SetLook(Mathf.DegToRad(heading), pitch);
                arrived = until(await Frame(host));
            }

            ReleaseAll();
            await Frames(host, Settle);
            return (arrived, play.Player.GlobalPosition - corner);
        }

        private async Task Frames(Node host, int count)
        {
            for (var frame = 0; frame < count; frame++)
            {
                await Frame(host);
            }
        }

        private async Task<Vector3> Frame(Node host)
        {
            await host.ToSignal(host.GetTree(), SceneTree.SignalName.PhysicsFrame);
            var player = play.Player;
            _step++;
            Host.See(player.GlobalPosition, _step, player.GlobalRotation.Y, player.IsLow, player.Impulse, player.IsAirborne, player.Jumps);
            var at = player.GlobalPosition - corner;
            Highest = Math.Max(Highest, at.Y);
            return at;
        }
    }

    private static void ReleaseAll()
    {
        foreach (var action in new[] { "move_left", "move_right", "move_up", "move_down", "run", "crouch", "jump", "dash" })
        {
            Input.ActionRelease(action);
        }
    }

    private static async Task PutPlayer(Node host, TestPlay play, Vector3 at)
    {
        play.Player.GlobalPosition = at;
        play.Player.Velocity = Vector3.Zero;
        await PhysicsFrames(host, 2);
        play.Player.GlobalPosition = at;
        play.Player.Velocity = Vector3.Zero;
        await PhysicsFrames(host, 10);
    }

    private static async Task Frames(Node host, int count)
    {
        for (var frame = 0; frame < count; frame++)
        {
            await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
        }
    }

    private static async Task PhysicsFrames(Node host, int count)
    {
        for (var frame = 0; frame < count; frame++)
        {
            await host.ToSignal(host.GetTree(), SceneTree.SignalName.PhysicsFrame);
        }
    }
}
