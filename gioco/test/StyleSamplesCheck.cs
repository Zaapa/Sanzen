using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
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
    private const float LightReach = 20f;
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
        failures.AddRange(await AnOrdinaryFrameAllocatesLittle(play, "SampleCamp"));
        Push(host, StyleSamples.DungeonKey);
        await Frames(host);
        failures.AddRange(TheDungeonIsClosedAndDark(play));
        failures.AddRange(await AnOrdinaryFrameAllocatesLittle(play, "SampleDungeon"));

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
        failures.AddRange(EveryFieldHasItsCopies(play, 155));
        var grass = camp.GetNode<PieceField>("TallGrass");
        if (grass.MaterialOverride is not ShaderMaterial { Shader: { } wind } || !wind.Code.Contains("TIME") || wind.GetShaderUniformList().Count == 0)
        {
            failures.Add("campioni: l'erba alta non ha lo shader del vento, o non si legge");
        }

        if (grass.FindChildren("*", nameof(CollisionObject3D), true, false).Count > 0)
        {
            failures.Add("campioni: l'erba alta ha una collisione");
        }

        failures.AddRange(FlamesFollowTheirLights(camp, 8));
        failures.AddRange(TheSmithIsClosedAndLitOnlyFromNear(play, camp));
        var leaves = camp.GetNode<PieceField>("FallingLeaves");

        var chosen = GraphicsOptions.Settings;
        GraphicsOptions.Use(GraphicsSettings.Default with { Level = Core.Data.Graphics.GraphicsLevel.High });
        var high = grass.Multimesh.VisibleInstanceCount;
        var falling = leaves.Multimesh.VisibleInstanceCount == leaves.Places.Length;
        GraphicsOptions.Use(GraphicsSettings.Default with { Level = Core.Data.Graphics.GraphicsLevel.Low });
        var low = grass.Multimesh.VisibleInstanceCount;
        falling &= leaves.Multimesh.VisibleInstanceCount == 0;
        GraphicsOptions.Use(chosen);
        if (!falling)
        {
            failures.Add("campioni: le foglie non cadono in Alta, o cadono anche in Bassa");
        }

        if (high != grass.Places.Length || low > (high / 2) + 1)
        {
            failures.Add($"campioni: i ciuffi sono {high} in Alta (attesi {grass.Places.Length}) e {low} in Bassa");
        }

        return failures;
    }

    // SNZ-109: nella bottega si è al chiuso e non si vede fuori se non dalla porta, e da lontano le sue luci non costano.
    private static List<string> TheSmithIsClosedAndLitOnlyFromNear(TestPlay play, Node3D camp)
    {
        var failures = new List<string>();
        var space = play.GetWorld3D().DirectSpaceState;

        // Dodici metri per dodici, un punto per metro, sotto il soppalco e all'altezza di chi ci sta sopra; la porta è verso +X.
        foreach (var from in from y in new[] { 3.5f, 6f } from x in Enumerable.Range(0, 12) from z in Enumerable.Range(0, 12) select camp.GlobalPosition + new Vector3(-25.7f + x, y, 18.3f + z))
        {
            var place = from - camp.GlobalPosition;
            var onTheStairs = place is { X: < -17f and > -23f, Z: < 20f };
            foreach (var towards in Directions())
            {
                if (Hit(space, from, towards) is not { Count: > 0 } hit)
                {
                    return [$"campioni: dalla bottega del fabbro si vede fuori, da {from} verso {towards}"];
                }

                if (towards == Vector3.Up && !onTheStairs && place.Y < 4f && ((Vector3)hit["position"]).Y < 4f)
                {
                    failures.Add($"campioni: nella bottega del fabbro il soffitto è più basso di 4 m in {from}");
                }
            }
        }

        // La scala è una rampa sola fino al soppalco, a 4,5 m: al più 40°, senza gradini da urtare.
        var before = 0f;
        for (var step = 0; step < 23; step++)
        {
            var from = camp.GlobalPosition + new Vector3(-22.4f + (step * 0.25f), 6f, 19f);
            var height = Hit(space, from, Vector3.Down) is { Count: > 0 } ground ? ((Vector3)ground["position"]).Y : -1f;
            if (height < before - 0.01f || height - before > 0.25f * Mathf.Tan(Mathf.DegToRad(40f)) || (step == 22 && !Mathf.IsEqualApprox(height, 4.5f, 0.01f)))
            {
                failures.Add($"campioni: la scala del fabbro a {from} è a {height} m, e 25 cm prima a {before}");
            }

            before = height;
        }

        // Il soppalco sta sopra l'ingresso: si entra sotto di lui, poi la stanza si apre fino al tetto.
        if (Hit(space, camp.GlobalPosition + new Vector3(-15f, 1f, 24f), Vector3.Up) is not { Count: > 0 } low || ((Vector3)low["position"]).Y > 4.5f
            || Hit(space, camp.GlobalPosition + new Vector3(-21f, 1f, 24f), Vector3.Up) is not { Count: > 0 } high || ((Vector3)high["position"]).Y < 8f)
        {
            failures.Add("campioni: il soppalco del fabbro non sta sopra l'ingresso, o copre anche il resto della stanza");
        }

        // Le finestre, anche della casa: chi sta in piedi ha gli occhi a 1,5 m, e il vetro va da mezzo metro sotto a mezzo metro sopra.
        var panes = play.GetNode<StyleSamples>("StyleSamples").Fields().Where(field => field.Name.ToString().EndsWith("FinestraVetro", System.StringComparison.Ordinal)).ToList();
        var mesh = panes.Select(field => field.Multimesh.Mesh.GetAabb()).ToList();
        if (panes.Count != 2 || panes.Any(field => field.MaterialOverride is not ShaderMaterial { Shader: { } glass } || !glass.Code.Contains("discard"))
            || panes.Any(field => field.Places.Any(pane => (pane.Y > 4f ? pane.Y - 4.5f : pane.Y) is var sill && (sill + mesh[0].Position.Y > 1.1f || sill + mesh[0].End.Y < 2f))))
        {
            failures.Add("campioni: da una finestra non si guarda attraverso stando in piedi");
        }

        // Le ante aperte fermano la camera ma non chi passa, qui e nella casa.
        if (camp.GetNode<StaticBody3D>("DoorLeaves") is not { CollisionLayer: Walls } leaves || leaves.GetChildCount() != 4)
        {
            failures.Add("campioni: la camera entra nelle ante aperte, o le ante fermano chi passa");
        }

        var inside = camp.FindChildren("*", nameof(OmniLight3D), true, false).Cast<OmniLight3D>()
            .Where(light => (light.GlobalPosition - camp.GlobalPosition) is { X: > -27f and < -13f, Z: > 17f and < 31f }).ToList();
        if (inside.Count < 3 || inside.Count(light => light.ShadowEnabled) != 1 || inside.Any(light => !light.DistanceFadeEnabled || light.DistanceFadeBegin + light.DistanceFadeLength > LightReach))
        {
            failures.Add($"campioni: la bottega del fabbro ha {inside.Count} luci, {inside.Count(light => light.ShadowEnabled)} con l'ombra, o ne resta accesa una da lontano");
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
        failures.AddRange(FlamesFollowTheirLights(dungeon, 3));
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

    // L'animazione della luce dà il vigore alla fiamma accanto: la sua traccia deve trovarla.
    private static List<string> FlamesFollowTheirLights(Node3D sample, int expected)
    {
        // Il passo del fuoco sta in fiamma.tres: le chiavi della luce devono averlo uguale.
        var pace = Regex.Match(GD.Load<Shader>("res://asset/materiali/fiamma.tres").Code, @"const float SCATTI = ([\d.]+);").Groups[1].Value.ToFloat();
        var following = 0;
        foreach (var light in sample.FindChildren("*", nameof(OmniLight3D), true, false).Cast<OmniLight3D>())
        {
            // La luce del portale non è un fuoco, e sta ferma.
            if (light.GetNodeOrNull<AnimationPlayer>("Flicker")?.GetAnimation("flicker") is not { } flicker)
            {
                continue;
            }

            var path = flicker.TrackGetPath(1);
            var flame = light.GetNodeOrNull<MeshInstance3D>(path.GetConcatenatedNames().ToString());
            following += Mathf.IsEqualApprox((float)flicker.TrackGetKeyTime(0, 1) * pace, 1f) && path.GetConcatenatedSubNames() == "instance_shader_parameters/vigore" && flame?.GetInstanceShaderParameter("vigore").VariantType == Variant.Type.Float ? 1 : 0;
        }

        return following == expected ? [] : [$"campioni: in {sample.Name} {following} fiamme seguono la loro luce, attese {expected}"];
    }

    // Lo stesso limite della scena di prova (CameraCheck): ciò che si muove nei luoghi lo fanno shader e animazioni.
    private static async Task<List<string>> AnOrdinaryFrameAllocatesLittle(TestPlay play, string name)
    {
        var probe = new AllocationProbe();
        play.AddChild(probe);
        await probe.Finished;
        var bytes = probe.Bytes / probe.Frames;
        probe.QueueFree();
        GD.Print($"[campioni] {name}: {bytes} byte per fotogramma");
        return bytes <= CameraCheck.MaxFrameBytes ? [] : [$"campioni: in {name} un fotogramma alloca {bytes} byte, al massimo {CameraCheck.MaxFrameBytes}"];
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
        failures.AddRange(play.GetNode<StyleSamples>("StyleSamples").StillParts().Select(still => $"campioni: {still}"));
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
        // Il limite vale per le luci accese entro 20 m da chi guarda (ARCHITETTURA §7.6), dovunque sia: lo si prova sopra ogni luce.
        var near = lights.Max(seen => lights.Count(light => light.GlobalPosition.DistanceTo(seen.GlobalPosition) < (light.DistanceFadeEnabled ? Mathf.Min(LightReach, light.DistanceFadeBegin + light.DistanceFadeLength) : LightReach)));
        var shadows = lights.Max(seen => lights.Count(light => light.ShadowEnabled && light.GlobalPosition.DistanceTo(seen.GlobalPosition) < LightReach));
        var still = lights.Count(light => light.GetNodeOrNull<AnimationPlayer>("Flicker") is { } flicker && !flicker.IsPlaying());
        return lights.Count < 2 || near > 8 || shadows > 2 || still > 0
            ? [$"campioni: {sample.Name} ha {lights.Count} luci, {near} accese entro 20 m, {shadows} con l'ombra, {still} che non tremano"]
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
