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
/// Livello 2 del luogo da provare (SNZ-131): ogni <c>.livello</c> del gioco si apre da solo, col personaggio al suo inizio o in un
/// punto calpestabile, che resta in piedi, e con l'ambiente del luogo; un nome che non c'è dice quali ci sono e lascia la scena
/// com'è; senza i comandi di prova il parametro non fa niente, e chi è rimasto in un luogo da provare riprende dal punto d'inizio.
/// </summary>
public static class LevelTrialCheck
{
    private const float Tolerance = 0.1f;

    // Quanto può scendere chi arriva, in mezzo secondo: sul pavimento niente, ma il corpo si assesta.
    private const float Sink = 0.5f;
    private const int SettleFrames = 30;

    public static async Task<List<string>> Run(Node host, PackedScene testPlayScene, PackedScene mainScene)
    {
        var failures = new List<string>();
        failures.AddRange(TheArgumentIsRead());
        failures.AddRange(ASavedPointThereIsNotReal(mainScene));
        var levels = LevelLibrary.Load(LevelFiles.ReadAll(), ContentLoader.Load(new GodotContentSource("res://dati")).Value).Value;
        var first = levels.All.Select(level => level.Name).Order(StringComparer.Ordinal).First();

        // Senza i comandi di prova il parametro non fa niente.
        var closed = await Open(host, testPlayScene, levels, false, first);
        if (Trial(closed).Shown is not null || LevelTrial.Covers(closed.Player.GlobalPosition.X))
        {
            failures.Add("luogo da provare: coi comandi di prova spenti il parametro apre il luogo");
        }

        Close(host, closed);

        // Un nome che non c'è: si resta nella scena di prova, e il registro dice quali ci sono.
        var unknown = await Open(host, testPlayScene, levels, true, "luogo_che_non_c_e");
        var message = Trial(unknown).Go("luogo_che_non_c_e");
        if (Trial(unknown).Shown is not null || !unknown.IsInsideTree() || message is null || levels.All.Any(level => !message.Contains(level.Name, StringComparison.Ordinal)))
        {
            failures.Add($"luogo da provare: un nome che non c'è non dice quali ci sono o apre qualcosa: «{message}»");
        }

        Close(host, unknown);

        // Dalla riga di comando: il luogo si apre da sé quando si apre la scena.
        var play = await Open(host, testPlayScene, levels, true, first);
        if (Trial(play).Level?.Plan.Level.Name != first || Trial(play).Arrival is not { } arrival || play.Player.GlobalPosition.DistanceTo(arrival) > Sink)
        {
            failures.Add($"luogo da provare: col parametro --luogo={first} la scena non apre {first} col personaggio dentro (luogo {Trial(play).Level?.Plan.Level.Name ?? "nessuno"}, personaggio in {play.Player.GlobalPosition})");
        }

        foreach (var level in levels.All.OrderBy(level => level.File, StringComparer.Ordinal))
        {
            failures.AddRange(await EveryLevelOpens(host, play, level));
        }

        Close(host, play);
        return failures;
    }

    private static async Task<List<string>> EveryLevelOpens(Node host, TestPlay play, Level level)
    {
        var trial = Trial(play);
        try
        {
            if (trial.Go(level.Name) is { } refused)
            {
                return [$"luogo da provare: {level.File} non si apre: {refused}"];
            }
        }
        catch (Exception problem)
        {
            return [$"luogo da provare: {level.File} non si costruisce: {problem.Message}"];
        }

        if (trial.Level?.Plan.Level.Name != level.Name || trial.Arrival is not { } arrival || play.Player.GlobalPosition.DistanceTo(arrival) > Tolerance)
        {
            return [$"luogo da provare: {level.File} non porta il personaggio nel luogo (luogo {trial.Level?.Plan.Level.Name ?? "nessuno"}, personaggio in {play.Player.GlobalPosition})"];
        }

        var failures = new List<string>();
        var sun = play.GetNode<DirectionalLight3D>("Sun");
        if (level.Kind != LevelKind.Building && sun.Visible == level.Indoor)
        {
            failures.Add($"luogo da provare: {level.File} è {(level.Indoor ? "al chiuso" : "all'aperto")} ma il sole {(sun.Visible ? "c'è" : "non c'è")}");
        }

        for (var frame = 0; frame < SettleFrames; frame++)
        {
            await host.ToSignal(host.GetTree(), SceneTree.SignalName.PhysicsFrame);
        }

        if (play.Player.GlobalPosition.Y < arrival.Y - Sink)
        {
            failures.Add($"luogo da provare: in {level.File} il personaggio arriva in {arrival} e cade fino a {play.Player.GlobalPosition}");
        }

        GD.Print($"[luogo] {level.File}: aperto, personaggio in {play.Player.GlobalPosition}");
        if (trial.Level!.Plan.Pieces.Any(placed => placed.Piece.Descent))
        {
            failures.AddRange(TheDescentIsWalked(play, trial, arrival, level));
        }

        return failures;
    }

    // SNZ-38: dal marcatore portale, in cima al pozzo della discesa, chi cammina verso sud scende la rampa fino in fondo e non si incastra.
    private static List<string> TheDescentIsWalked(TestPlay play, LevelTrial trial, Vector3 arrival, Level level)
    {
        const double Frame = 1.0 / 60;
        var plan = trial.Level!.Plan;
        var portal = plan.Markers.First(marker => marker.Kind == LevelMarkerKind.Portal);
        var start = plan.Start!.Value;
        var top = arrival - new Vector3(start.X, start.Y, start.Z) + new Vector3(portal.X + 0.5f, portal.Layer - 1f, portal.Z + 0.5f);
        play.Player.GlobalPosition = top;
        play.Player.Velocity = Vector3.Zero;
        play.Player.ResetPhysicsInterpolation();
        play.Camera.SetLook(Mathf.Pi, 0f);
        float bottom = (float)plan.Pieces.First(placed => placed.Piece.Descent).Piece.Ramp![1] + 0.3f;
        for (var step = 0; step < 600 && play.Player.GlobalPosition.Y > bottom; step++)
        {
            Input.ActionPress("move_up");
            play.Player._PhysicsProcess(Frame);
            play.Camera._PhysicsProcess(Frame);
            Input.ActionRelease("move_up");
        }

        play.Player._PhysicsProcess(Frame);
        var end = play.Player.GlobalPosition;
        GD.Print($"[luogo] {level.File}: dalla cima in {top} la discesa porta in {end}");
        return end.Y > bottom
            ? [$"luogo da provare: in {level.File} chi cammina giù per la discesa da {top} si ferma in {end} e non arriva in fondo (sotto {bottom})"]
            : [];
    }

    private static List<string> TheArgumentIsRead()
    {
        var failures = new List<string>();
        if (LevelTrial.Requested(["--debug-commands", "--luogo=casa"]) != "casa")
        {
            failures.Add("luogo da provare: --luogo=casa non chiede la casa");
        }

        if (LevelTrial.Requested(["--debug-commands", "--luogo="]) is not null || LevelTrial.Requested(["--debug-commands"]) is not null)
        {
            failures.Add("luogo da provare: senza un nome si chiede un luogo");
        }

        return failures;
    }

    // Chi esce da un luogo da provare e riprende senza il parametro non resta nel vuoto, nemmeno coi comandi di prova.
    private static List<string> ASavedPointThereIsNotReal(PackedScene mainScene)
    {
        var main = mainScene.Instantiate<Main>();
        main.DebugCommandsOverride = true;
        var real = main.Places.Exists(Main.BaseCampStart with { X = -1990f, Z = 5f });
        main.Free();
        return real ? ["luogo da provare: un punto salvato in un luogo da provare vale come un luogo vero"] : [];
    }

    private static LevelTrial Trial(TestPlay play) => play.GetNode<LevelTrial>("LevelTrial");

    private static async Task<TestPlay> Open(Node host, PackedScene scene, LevelLibrary levels, bool debugCommands, string requested)
    {
        var play = scene.Instantiate<TestPlay>();
        play.DebugCommandsOverride = debugCommands;
        play.Levels = levels;
        play.GetNode<LevelTrial>("LevelTrial").RequestedOverride = requested;
        host.AddChild(play);
        for (var frame = 0; frame < 3; frame++)
        {
            await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
        }

        return play;
    }

    private static void Close(Node host, TestPlay play)
    {
        host.RemoveChild(play);
        play.Free();
    }
}
