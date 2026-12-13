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
/// Livello 2 del Re dei Lumi da guardare (SNZ-5): il tasto lo fa comparire davanti al personaggio nei luoghi di prova, fa tutte le sue
/// mosse con la luce giusta, torna al suo posto senza uscire dalla stanza, e il tasto lo toglie senza lasciare nodi.
/// </summary>
public static class BossPreviewCheck
{
    private const string Dungeon = "dungeon_campione";
    private const double StepSeconds = 1 / 60.0;
    private const int MostSteps = 60 * 90;
    private const float SweepMetres = 3f;
    private const double StumbleAt = 2.467;
    private const float MostAway = 4.6f; // il passo e la Giravolta

    // Il Salto: quanto sale il bacino, quando è ancora su e quando batte.
    private const float VaultMetres = 3.9f;
    private const double VaultHangsTo = 1.7;
    private const double VaultLandsAt = 1.9;

    // Ogni mossa con la traccia del modello e quella della luce, nell'ordine del giro (ELENCO.md, «Il Re dei Lumi»).
    private static readonly string[] Round =
    [
        "walk walk walk", "sweep attack_sweep attack_sweep", "walk walk walk", "sweep attack_sweep attack_sweep", "stumble stumble stumble",
        "walk walk walk", "vault attack_vault attack_vault", "edict attack_edict attack_edict_summon", "blow_out blow_out blow_out",
        "relight relight relight", "hit hit hit", "death death death", "rise death death",
    ];

    public static async Task<List<string>> Run(Node host, PackedScene testPlayScene)
    {
        var failures = new List<string>();
        var levels = LevelLibrary.Load(LevelFiles.ReadAll(), ContentLoader.Load(new GodotContentSource("res://dati")).Value).Value;
        var closed = await Open(host, testPlayScene, levels, false);
        Push(host);
        if (closed.Boss is not null)
        {
            failures.Add("boss da guardare: coi comandi di prova spenti il tasto lo fa comparire");
        }

        Close(host, closed);
        var play = await Open(host, testPlayScene, levels, true);
        foreach (var place in new[] { "scena di prova", "piazza_campione", "citta", Dungeon })
        {
            if (levels.All.Any(level => level.Name == place))
            {
                play.GetNode<LevelTrial>("LevelTrial").Go(place);
                await Frames(host, 30);
            }

            failures.AddRange(await ItComesAndGoes(host, play, place));
        }

        Close(host, play);
        return failures;
    }

    private static async Task<List<string>> ItComesAndGoes(Node host, TestPlay play, string place)
    {
        var failures = new List<string>();
        var nodes = play.GetTree().GetNodeCount();
        Push(host);
        if (play.Boss is not { } boss)
        {
            return [$"boss da guardare: in {place} il tasto non lo fa comparire"];
        }

        // Da qui il tempo lo dà la prova.
        boss.SetPhysicsProcess(false);
        foreach (var player in new[] { boss.ModelPlayer, boss.LanternPlayer })
        {
            player.CallbackModeProcess = AnimationMixer.AnimationCallbackModeProcess.Manual;
        }

        var away = play.Player.GlobalPosition - boss.GlobalPosition;
        var ceiling = boss.GetWorld3D().DirectSpaceState.IntersectRay(PhysicsRayQueryParameters3D.Create(boss.GlobalPosition + Vector3.Up, boss.GlobalPosition + (Vector3.Up * 20f), ThirdPersonCamera.CameraLayer));
        GD.Print($"[boss] {place}: compare a {away.Length():0.00} m, soffitto {(ceiling.Count > 0 ? $"a {ceiling["position"].AsVector3().Y - boss.GlobalPosition.Y:0.00} m" : "nessuno")}");
        if ((away with { Y = 0f }).Normalized().Dot(-boss.GlobalBasis.Z) < 0.99f || away.Length() is < 2.9f or > 6.5f)
        {
            failures.Add($"boss da guardare: in {place} compare a {away.Length():0.00} m, o non guarda il personaggio");
        }

        await Frames(host, 1);
        failures.AddRange(ItGoesRound(boss, place));
        if (failures.Count == 0 && play.Player.TestMove(play.Player.GlobalTransform, boss.GlobalPosition - play.Player.GlobalPosition) is false)
        {
            failures.Add($"boss da guardare: in {place} il personaggio lo attraversa");
        }

        Push(host);
        await Frames(host, 2);
        if (play.Boss is not null || play.GetTree().GetNodeCount() != nodes)
        {
            failures.Add($"boss da guardare: in {place} premuto di nuovo resta, o lascia nodi ({nodes} prima, {play.GetTree().GetNodeCount()} dopo)");
        }

        return failures;
    }

    private static List<string> ItGoesRound(BossPreview boss, string place)
    {
        var failures = new List<string>();
        var seen = new List<string>();
        var sweeps = new List<(float Metres, double Seconds)>();
        var home = boss.GlobalPosition;
        var effects = boss.GetNodeOrNull<MultiMeshInstance3D>("Figure/Effects");
        var skeleton = boss.GetNode<Skeleton3D>("Figure/Model/Skeleton3D");
        var pelvis = skeleton.FindBone("pelvis");
        var (highest, hanging, landed) = (0f, 0f, float.MaxValue);
        var wrong = new SortedSet<string>();
        var (last, from, seconds, furthest) = (string.Empty, home, 0.0, 0f);
        for (var step = 0; step < MostSteps && boss.Rounds == 0; step++)
        {
            if (boss.Current != last)
            {
                if (last == "sweep")
                {
                    sweeps.Add((from.DistanceTo(boss.GlobalPosition), seconds));
                }

                (last, from, seconds) = (boss.Current, boss.GlobalPosition, 0);
                if (last != "idle")
                {
                    seen.Add($"{last} {boss.ModelPlayer.CurrentAnimation} {boss.LanternPlayer.CurrentAnimation}");
                }
                else if (boss.ModelPlayer.CurrentAnimation != "idle" || boss.LanternPlayer.CurrentAnimation != "idle")
                {
                    failures.Add($"boss da guardare: in {place} fra due mosse il modello fa {boss.ModelPlayer.CurrentAnimation} e la luce {boss.LanternPlayer.CurrentAnimation}");
                }

                if (boss.Tr(boss.Line.Text) == boss.Line.Text)
                {
                    failures.Add($"boss da guardare: la mossa {last} non ha il testo {boss.Line.Text}");
                }
            }

            boss.ModelPlayer.Advance(StepSeconds);
            boss.LanternPlayer.Advance(StepSeconds);

            // Gli effetti sono quelli della mossa in corso, al suo istante: così di una mossa interrotta non resta niente.
            var track = boss.LanternPlayer.IsPlaying() ? boss.LanternPlayer.CurrentAnimation : boss.LanternPlayer.AssignedAnimation;
            var now = boss.LanternPlayer.IsPlaying() ? boss.LanternPlayer.CurrentAnimationPosition : -1;
            if (effects?.Multimesh?.ResourcePath != $"res://asset/effetti/re_{track}.tres" || effects.Multimesh.InstanceCount == 0
                || (now >= 0 && Mathf.Abs(effects.GetInstanceShaderParameter("tempo").AsDouble() - now) > 0.002))
            {
                wrong.Add(track);
            }

            if (boss.Current == "vault")
            {
                var height = skeleton.GetBoneGlobalPose(pelvis).Origin.Y * skeleton.GlobalBasis.Scale.Y;
                highest = Mathf.Max(highest, height);
                hanging = boss.ModelPlayer.CurrentAnimationPosition < VaultHangsTo ? height : hanging;
                landed = Mathf.Abs(boss.ModelPlayer.CurrentAnimationPosition - VaultLandsAt) < StepSeconds ? height : landed;
            }

            boss.Step(StepSeconds);
            seconds += StepSeconds;
            furthest = Mathf.Max(furthest, home.DistanceTo(boss.GlobalPosition));
        }

        GD.Print($"[boss] {place}: giri {boss.Rounds}, più lontano {furthest:0.00} m, giravolte {string.Join(", ", sweeps.Select(sweep => $"{sweep.Metres:0.00} m in {sweep.Seconds:0.00} s"))}");
        if (boss.Rounds != 1 || !seen.SequenceEqual(Round))
        {
            failures.Add($"boss da guardare: in {place} il giro è {string.Join(", ", seen)}");
        }

        if (sweeps.Count != 2 || sweeps.Any(sweep => Mathf.Abs(sweep.Metres - SweepMetres) > 0.1f) || Mathf.Abs(sweeps[1].Seconds - StumbleAt) > 0.02)
        {
            failures.Add($"boss da guardare: in {place} le Giravolte non avanzano di {SweepMetres} m, o l'inciampo non comincia a {StumbleAt} s");
        }

        if (wrong.Count > 0)
        {
            failures.Add($"boss da guardare: in {place} gli effetti non sono quelli della mossa, al suo istante: {string.Join(", ", wrong)}");
        }

        GD.Print($"[boss] {place}: nel Salto il bacino sale a {highest:0.00} m, a {VaultHangsTo} s è a {hanging:0.00} e a {VaultLandsAt} s a {landed:0.00}");
        if (highest < VaultMetres || hanging < VaultMetres || landed > 1.1f)
        {
            failures.Add($"boss da guardare: in {place} il Salto non resta su a {VaultMetres} m fino a {VaultHangsTo} s, o a {VaultLandsAt} s non è a terra");
        }

        if (furthest > MostAway || home.DistanceTo(boss.GlobalPosition) > 0.05f)
        {
            failures.Add($"boss da guardare: in {place} si allontana di {furthest:0.00} m e finisce a {home.DistanceTo(boss.GlobalPosition):0.00} m dal suo posto");
        }

        return failures;
    }

    private static async Task<TestPlay> Open(Node host, PackedScene scene, LevelLibrary levels, bool debugCommands)
    {
        var play = scene.Instantiate<TestPlay>();
        play.DebugCommandsOverride = debugCommands;
        play.Levels = levels;
        host.AddChild(play);
        await Frames(host, 30);
        return play;
    }

    private static void Close(Node host, TestPlay play)
    {
        host.RemoveChild(play);
        play.Free();
    }

    private static void Push(Node host) =>
        host.GetViewport().PushInput(new InputEventKey { PhysicalKeycode = TestPlay.BossKey, Pressed = true });

    private static async Task Frames(Node host, int count)
    {
        for (var frame = 0; frame < count; frame++)
        {
            await host.ToSignal(host.GetTree(), SceneTree.SignalName.PhysicsFrame);
        }
    }
}
