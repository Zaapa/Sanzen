using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Levels;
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
    private const float LightReach = 20f; // entro quanto si contano le luci accese (ARCHITETTURA §7.6)
    private const float LightStep = 0.5f; // ogni quanti metri si contano
    private const string Greenhouse = "dell'erborista"; // la bottega con la serra
    private const float GreenhouseSeenFrom = 30f; // fin dove le piante della serra si vedono da fuori

    // Gli occhi di chi sta a terra, e di chi sta su un soppalco a 4,5 m.
    private static readonly float[] EyeHeights = [1.7f, 6.2f];

    private static LevelLibrary Levels => LevelLibrary.Load(LevelFiles.ReadAll(), ContentLoader.Load(new GodotContentSource("res://dati")).Value).Value;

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
        resumed.Levels = Levels;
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
        failures.AddRange(NothingIsMissing(play));
        failures.AddRange(TheShopsAreClosedAndLitOnlyFromNear(play, camp));
        var level = play.GetNode<StyleSamples>("StyleSamples").Level!;
        var grass = Blocks(level, "erba_alta");
        if (grass.Any(block => block.MaterialOverride is not ShaderMaterial { Shader: { } wind } || !wind.Code.Contains("TIME")))
        {
            failures.Add("campioni: l'erba alta non ha lo shader del vento");
        }

        if (Blocks(level, "albero_ocra").Any(block => block.Multimesh.Mesh.SurfaceGetMaterial(1) is not ShaderMaterial))
        {
            failures.Add("campioni: le chiome del campo non hanno lo shader del vento");
        }

        failures.AddRange(FlamesFollowTheirLights(camp, 6, 5));
        var leaves = Blocks(level, "foglia");

        var chosen = GraphicsOptions.Settings;
        GraphicsOptions.Use(GraphicsSettings.Default with { Level = Core.Data.Graphics.GraphicsLevel.High });
        var high = grass.Sum(block => block.Multimesh.VisibleInstanceCount);
        var falling = leaves.All(block => block.Multimesh.VisibleInstanceCount == block.Copies);
        GraphicsOptions.Use(GraphicsSettings.Default with { Level = Core.Data.Graphics.GraphicsLevel.Low });
        var low = grass.Sum(block => block.Multimesh.VisibleInstanceCount);
        falling &= leaves.All(block => block.Multimesh.VisibleInstanceCount == 0);
        GraphicsOptions.Use(chosen);
        if (!falling)
        {
            failures.Add("campioni: le foglie non cadono in Alta, o cadono anche in Bassa");
        }

        var all = grass.Sum(block => block.Copies);
        if (all != level.Plan.Pieces.Count(placed => placed.Piece.Id.Value == "erba_alta") || high != all || low > (high / 2) + grass.Count)
        {
            failures.Add($"campioni: i ciuffi sono {high} in Alta (attesi {all}) e {low} in Bassa");
        }

        return failures;
    }

    // SNZ-109: in una bottega si è al chiuso e non si vede fuori se non dalla porta, e da lontano le sue luci non costano.
    private static List<string> TheShopsAreClosedAndLitOnlyFromNear(TestPlay play, Node3D camp)
    {
        var failures = new List<string>();
        var space = play.GetWorld3D().DirectSpaceState;
        var square = camp.GetChildren().OfType<LevelPlace>().Single(place => place.Plan.Level.Name == StyleSamples.SquareLevel);

        // Dodici metri per dodici, un punto per metro, più in alto della porta e, dove c'è un soppalco, anche sopra.
        foreach (var (shop, x0, z0, heights) in new[] { ("del fabbro", 4, 5, new[] { 3.5f, 6.5f }), (Greenhouse, 40, 5, new[] { 3.5f }), ("della Fucina", 4, 23, new[] { 3.5f }), ("del Laboratorio", 40, 23, new[] { 3.5f, 6.5f }), ("della casa", 22, 43, new[] { 3.5f }) })
        {
            var corner = new Vector3(x0, 0f, z0);
            var points = from y in heights from x in Enumerable.Range(0, 12) from z in Enumerable.Range(0, 12) select corner + new Vector3(x + 0.5f, y, z + 0.5f);
            foreach (var point in points.Where(point => !square.Plan.Boxes.Any(box => box.Contains(point.X, point.Y, point.Z))))
            {
                foreach (var towards in Directions().Where(towards => Hit(space, square.GlobalPosition + point, towards).Count == 0))
                {
                    failures.Add($"campioni: dall'interno {shop} si vede fuori, da {point} verso {towards}");
                    return failures;
                }
            }

            var lights = camp.FindChildren("*", nameof(OmniLight3D), true, false).Cast<OmniLight3D>()
                .Where(light => (light.GlobalPosition - square.GlobalPosition - corner) is { X: > 0f and < 12f, Z: > 0f and < 12f }).ToList();
            var far = lights.Count(light => !light.DistanceFadeEnabled || light.DistanceFadeBegin + light.DistanceFadeLength > LightReach);
            if (lights.Count < 3 || lights.Count(light => light.ShadowEnabled) != 1 || far > (shop == Greenhouse ? 1 : 0))
            {
                failures.Add($"campioni: l'interno {shop} ha {lights.Count} luci, {lights.Count(light => light.ShadowEnabled)} con l'ombra, o ne restano accese {far} da lontano");
            }
        }

        // Due soppalchi, dal fabbro e nel Laboratorio: ogni scala è una rampa sola, da terra a 4,5 m.
        if (square.Plan.Ramps is not [{ Y0: 0f, Y1: 4.5f }, { Y0: 0f, Y1: 4.5f }])
        {
            failures.Add($"campioni: le scale fino ai soppalchi sono {square.Plan.Ramps.Count}, attese 2");
        }

        // Le finestre: chi sta in piedi ha gli occhi a 1,5 m, e il vetro va da mezzo metro sotto a mezzo metro sopra. Non quelle sotto il colmo
        // dell'erborista, sopra la serra: danno solo luce.
        var panes = square.Blocks().Where(block => block.Piece.Id.Value == "finestra_vetro").ToList();
        if (panes.Count == 0 || panes.Any(block => block.MaterialOverride is not ShaderMaterial { Shader: { } glass } || !glass.Code.Contains("discard")))
        {
            failures.Add("campioni: il vetro delle finestre non ha il suo shader");
        }

        // La serra: da fuori le piante si vedono anche da lontano, quindi né loro né la loro luce spariscono prima, e il vetro non si chiude mai.
        var greenhouse = square.Blocks().Where(block => block.Piece.Id.Value is "serra_volta_vetro" or "serra_testa_vetro").ToList();
        if (greenhouse.Count == 0 || greenhouse.Any(block => block.MaterialOverride is not ShaderMaterial { Shader: { } clear } || !clear.Code.Contains("blend_add") || clear.Code.Contains("discard") || clear.Code.Contains("smoothstep")))
        {
            failures.Add("campioni: il vetro della serra non c'è, da lontano si chiude o si vede a puntini");
        }

        var plants = square.Plan.Pieces.Where(placed => placed.Piece.Id.Value is "semenzaio" or "pianta_alta" or "pianta_vaso" or "luce_serra").Select(placed => placed.Piece).Distinct().ToList();
        if (plants.Count < 4 || plants.Any(piece => piece.VisibleTo < GreenhouseSeenFrom))
        {
            failures.Add("campioni: da lontano le piante della serra spariscono o restano al buio");
        }

        var pane = panes.Count == 0 ? default : panes[0].Multimesh.Mesh.GetAabb();
        if (square.Plan.Pieces.Where(placed => placed.Piece.Id.Value == "finestra_vetro").Select(placed => placed.Y).Where(sill => sill < 6f).Select(sill => sill > 4f ? sill - 4.5f : sill).Any(sill => sill + pane.Position.Y > 1.1f || sill + pane.End.Y < 2f))
        {
            failures.Add("campioni: da una finestra non si guarda attraverso stando in piedi");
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
        failures.AddRange(FlamesFollowTheirLights(dungeon, 3, 0));
        failures.AddRange(NothingIsMissing(play));
        if (play.GetNode<DirectionalLight3D>("Sun").Visible || play.GetNode<WorldEnvironment>("WorldEnvironment").Environment.BackgroundMode != Environment.BGMode.Color)
        {
            failures.Add("campioni: nel dungeon ci sono il sole o il cielo");
        }

        // Da metà di ogni cella calpestabile, in 26 direzioni, si incontra sempre un muro, il pavimento o il soffitto.
        var space = play.GetWorld3D().DirectSpaceState;
        var level = play.GetNode<StyleSamples>("StyleSamples").Level!;
        foreach (var floor in level.Plan.Pieces.Where(placed => placed.Piece.Id.Value == "pavimento_pietra_scura"))
        {
            var from = level.GlobalPosition + new Vector3(floor.X, 1.6f, floor.Z);
            foreach (var towards in Directions().Where(towards => Hit(space, from, towards).Count == 0))
            {
                failures.Add($"campioni: dal dungeon si vede fuori, da {from} verso {towards}");
                return failures;
            }
        }

        return failures;
    }

    private static List<PieceBlock> Blocks(LevelPlace level, string piece) => [.. level.Blocks().Where(block => block.Piece.Id.Value == piece)];

    // La luce dà il vigore alla fiamma accanto: di una torcia è un FlickeringLight, della Fucina e dei camini un'animazione, che deve trovarla.
    private static List<string> FlamesFollowTheirLights(Node3D sample, int expected, int animated)
    {
        // Il passo del fuoco sta in fiamma.tres: le chiavi della luce devono averlo uguale.
        var pace = Regex.Match(GD.Load<Shader>("res://asset/materiali/fiamma.tres").Code, @"const float SCATTI = ([\d.]+);").Groups[1].Value.ToFloat();
        var burning = sample.FindChildren("*", nameof(OmniLight3D), true, false).OfType<FlickeringLight>()
            .Count(light => Mathf.IsEqualApprox(FlickeringLight.Pace, pace) && light.Flame?.GetInstanceShaderParameter(FlickeringLight.Strength).VariantType == Variant.Type.Float);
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

        return burning == expected && following >= animated ? [] : [$"campioni: in {sample.Name} {burning} fiamme seguono la loro luce, attese {expected}, e {following} la loro animazione, attese {animated}"];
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
        var failures = made.Count == 1 && File.ReadAllText(made[0]).Contains("muro_pietra_scura: 232 copie")
            ? new List<string>()
            : [$"campioni: il tasto della foto lascia {made.Count} resoconti, o senza i muri"];
        made.ForEach(File.Delete);
        return failures;
    }

    private static string[] Reports() =>
        Directory.Exists(SaveLocation.ResolveRoot()) ? Directory.GetFiles(SaveLocation.ResolveRoot(), "foto-*.txt") : [];

    // Nell'eseguibile esportato lo stesso controllo lo fa strumenti/build, con StyleSamples.CheckArgument.
    private static List<string> NothingIsMissing(TestPlay play) =>
        [.. play.GetNode<StyleSamples>("StyleSamples").Missing().Concat(play.GetNode<StyleSamples>("StyleSamples").StillParts()).Select(missing => $"campioni: {missing}")];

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

        // Il limite vale per le luci accese entro 20 m da chi guarda, dovunque sia: si contano ogni mezzo metro, agli occhi di chi
        // sta a terra e di chi sta su un soppalco, fin dove la prima luce è lontana.
        var reaches = lights.Select(light => (light.GlobalPosition, Reach: Reach(light), light.ShadowEnabled)).ToList();
        var (near, shadows, worst) = (0, 0, Vector3.Zero);
        foreach (var eyes in EyeHeights)
        {
            for (var x = lights.Min(light => light.GlobalPosition.X) - LightReach; x <= lights.Max(light => light.GlobalPosition.X) + LightReach; x += LightStep)
            {
                for (var z = lights.Min(light => light.GlobalPosition.Z) - LightReach; z <= lights.Max(light => light.GlobalPosition.Z) + LightReach; z += LightStep)
                {
                    var at = new Vector3(x, sample.GlobalPosition.Y + eyes, z);
                    var on = reaches.Where(light => light.GlobalPosition.DistanceSquaredTo(at) < light.Reach * light.Reach).ToList();
                    shadows = Mathf.Max(shadows, on.Count(light => light.ShadowEnabled));
                    if (on.Count > near)
                    {
                        (near, worst) = (on.Count, at - sample.GlobalPosition);
                    }
                }
            }
        }

        GD.Print($"[campioni] {sample.Name}: {lights.Count} luci, al più {near} accese entro {LightReach} m, in {worst}, e {shadows} con l'ombra");
        var still = lights.Count(light => light.GetNodeOrNull<AnimationPlayer>("Flicker") is { } flicker && !flicker.IsPlaying());
        return lights.Count < 2 || near > 8 || shadows > 2 || still > 0
            ? [$"campioni: {sample.Name} ha {lights.Count} luci, {near} accese entro 20 m in {worst}, {shadows} con l'ombra, {still} che non tremano"]
            : [];

        static float Reach(OmniLight3D light) => light.DistanceFadeEnabled ? Mathf.Min(LightReach, light.DistanceFadeBegin + light.DistanceFadeLength) : LightReach;
    }

    private static Node3D? Arrived(TestPlay play, string name) =>
        play.GetNode<StyleSamples>("StyleSamples").Shown is { } shown && shown.Name == name
            && play.Player.GlobalPosition.DistanceTo(shown.GetNode<Node3D>("Start").GlobalPosition) < 0.1f ? shown : null;

    private static async Task<TestPlay> Open(Node host, PackedScene scene, bool debugCommands)
    {
        var play = scene.Instantiate<TestPlay>();
        play.DebugCommandsOverride = debugCommands;
        play.Levels = Levels;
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
