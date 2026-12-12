using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Save;
using Sanzen.World;

namespace Sanzen.Tests;

/// <summary>
/// Livello 2 dei due luoghi campione (SNZ-6): i tasti ci portano il personaggio, ognuno ha la sua luce entro i limiti di
/// ARCHITETTURA §7.6, dal dungeon non si esce e non si vede fuori, l'erba ha lo shader del vento, non ferma niente e si
/// dirada con la grafica; senza i comandi di prova i tasti non fanno niente.
/// </summary>
public static class StyleSamplesCheck
{
    private const uint Walls = 2; // lo strato della camera: muri, soffitto e pavimento

    public static async Task<List<string>> Run(Node host, PackedScene testPlayScene)
    {
        var failures = new List<string>();
        var closed = await Open(host, testPlayScene, false);
        Push(host, StyleSamples.CampKey);
        if (closed.GetNode<StyleSamples>("StyleSamples").Shown is not null)
        {
            failures.Add("campioni: coi comandi di prova spenti il tasto del campo base funziona");
        }

        Close(host, closed);

        var play = await Open(host, testPlayScene, true);
        Push(host, StyleSamples.CampKey);
        await Frames(host);
        failures.AddRange(TheCampIsOpenAndItsGrassMoves(play));
        Push(host, StyleSamples.DungeonKey);
        await Frames(host);
        failures.AddRange(TheDungeonIsClosedAndDark(play));

        failures.AddRange(ThePhotoLeavesItsReport(host));

        // Chi riprende la partita lì ci ritrova il luogo.
        var resumed = testPlayScene.Instantiate<TestPlay>();
        resumed.DebugCommandsOverride = true;
        var last = play.Player.GlobalPosition;
        Close(host, play);
        host.AddChild(resumed);
        resumed.Player.GlobalPosition = last;
        await Frames(host);
        if (resumed.GetNode<StyleSamples>("StyleSamples").Shown?.Name != "SampleDungeon")
        {
            failures.Add("campioni: chi riprende la partita nel dungeon campione non lo ritrova");
        }

        Close(host, resumed);
        return failures;
    }

    private static List<string> TheCampIsOpenAndItsGrassMoves(TestPlay play)
    {
        var failures = new List<string>();
        if (Arrived(play, "SampleCamp") is not { } camp)
        {
            return ["campioni: il tasto del campo base non porta nel campo base"];
        }

        failures.AddRange(LightsAreWithinLimits(camp));
        failures.AddRange(EveryFieldHasItsCopies(play, 7));
        var grass = camp.GetNode<PieceField>("TallGrass");
        if (grass.MaterialOverride is not ShaderMaterial { Shader: { } wind } || !wind.Code.Contains("TIME") || wind.GetShaderUniformList().Count == 0)
        {
            failures.Add("campioni: l'erba alta non ha lo shader del vento, o non si legge");
        }

        if (grass.FindChildren("*", nameof(CollisionObject3D), true, false).Count > 0)
        {
            failures.Add("campioni: l'erba alta ha una collisione");
        }

        var chosen = GraphicsOptions.Settings;
        GraphicsOptions.Use(GraphicsSettings.Default with { Level = Core.Data.Graphics.GraphicsLevel.High });
        var high = grass.Multimesh.VisibleInstanceCount;
        GraphicsOptions.Use(GraphicsSettings.Default with { Level = Core.Data.Graphics.GraphicsLevel.Low });
        var low = grass.Multimesh.VisibleInstanceCount;
        GraphicsOptions.Use(chosen);
        if (high != grass.Places.Length || low > (high / 2) + 1)
        {
            failures.Add($"campioni: i ciuffi sono {high} in Alta (attesi {grass.Places.Length}) e {low} in Bassa");
        }

        return failures;
    }

    private static List<string> TheDungeonIsClosedAndDark(TestPlay play)
    {
        if (Arrived(play, "SampleDungeon") is not { } dungeon)
        {
            return ["campioni: il tasto del dungeon non porta nel dungeon"];
        }

        var failures = LightsAreWithinLimits(dungeon);
        failures.AddRange(EveryFieldHasItsCopies(play, 3));
        if (play.GetNode<DirectionalLight3D>("Sun").Visible || play.GetNode<WorldEnvironment>("WorldEnvironment").Environment.BackgroundMode != Environment.BGMode.Color)
        {
            failures.Add("campioni: nel dungeon ci sono il sole o il cielo");
        }

        // Da metà di ogni cella calpestabile, in 26 direzioni, si incontra sempre un muro, il pavimento o il soffitto.
        var space = play.GetWorld3D().DirectSpaceState;
        foreach (var place in dungeon.GetNode<PieceField>("Floor").Places)
        {
            var from = dungeon.GlobalPosition + new Vector3(place.X, 1.6f, place.Z);
            foreach (var towards in Directions().Where(towards => Hit(space, from, towards).Count == 0))
            {
                failures.Add($"campioni: dal dungeon si vede fuori, da {from} verso {towards}");
                return failures;
            }
        }

        return failures;
    }

    private static List<string> ThePhotoLeavesItsReport(Node host)
    {
        var before = Reports();
        Push(host, StyleSamples.PhotoKey);
        var made = Reports().Except(before).ToList();
        var failures = made.Count == 1 && File.ReadAllText(made[0]).Contains("Walls: 232 posti")
            ? new List<string>()
            : [$"campioni: il tasto della foto lascia {made.Count} resoconti, o senza i muri"];
        made.ForEach(File.Delete);
        return failures;
    }

    private static string[] Reports() =>
        Directory.Exists(SaveLocation.ResolveRoot()) ? Directory.GetFiles(SaveLocation.ResolveRoot(), "foto-*.txt") : [];

    // Nell'eseguibile esportato lo stesso controllo lo fa strumenti/build, con StyleSamples.CheckArgument.
    private static List<string> EveryFieldHasItsCopies(TestPlay play, int expected)
    {
        var fields = play.GetNode<StyleSamples>("StyleSamples").Fields();
        var failures = fields.Where(field => field.Missing() is not null).Select(field => $"campioni: {field.Name} non si vede: {field.Missing()}").ToList();
        if (fields.Count != expected)
        {
            failures.Add($"campioni: {fields.Count} gruppi di copie, attesi {expected}");
        }

        return failures;
    }

    private static Godot.Collections.Dictionary Hit(PhysicsDirectSpaceState3D space, Vector3 from, Vector3 towards)
    {
        using var ray = PhysicsRayQueryParameters3D.Create(from, from + (towards.Normalized() * 40f), Walls);
        return space.IntersectRay(ray);
    }

    private static IEnumerable<Vector3> Directions() =>
        from x in new[] { -1, 0, 1 }
        from y in new[] { -1, 0, 1 }
        from z in new[] { -1, 0, 1 }
        where x != 0 || y != 0 || z != 0
        select new Vector3(x, y, z);

    private static List<string> LightsAreWithinLimits(Node3D sample)
    {
        var lights = sample.FindChildren("*", nameof(OmniLight3D), true, false).Cast<OmniLight3D>().ToList();
        var shadows = lights.Count(light => light.ShadowEnabled);
        var still = lights.Count(light => light.GetNodeOrNull<AnimationPlayer>("Flicker")?.IsPlaying() != true);
        return lights.Count is < 2 or > 8 || shadows > 2 || still > 0
            ? [$"campioni: {sample.Name} ha {lights.Count} luci, {shadows} con l'ombra, {still} che non tremano"]
            : [];
    }

    private static Node3D? Arrived(TestPlay play, string name) =>
        play.GetNode<StyleSamples>("StyleSamples").Shown is { } shown && shown.Name == name
            && play.Player.GlobalPosition.DistanceTo(shown.GetNode<Node3D>("Start").GlobalPosition) < 0.1f ? shown : null;

    private static async Task<TestPlay> Open(Node host, PackedScene scene, bool debugCommands)
    {
        var play = scene.Instantiate<TestPlay>();
        play.DebugCommandsOverride = debugCommands;
        host.AddChild(play);
        await Frames(host);
        return play;
    }

    private static void Close(Node host, TestPlay play)
    {
        host.RemoveChild(play);
        play.Free();
    }

    private static void Push(Node host, Key key) =>
        host.GetViewport().PushInput(new InputEventKey { PhysicalKeycode = key, Pressed = true });

    private static async Task Frames(Node host)
    {
        for (var frame = 0; frame < 3; frame++)
        {
            await host.ToSignal(host.GetTree(), SceneTree.SignalName.PhysicsFrame);
        }
    }
}
