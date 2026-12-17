using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Graphics;
using Sanzen.Core.Levels;
using Sanzen.World;

namespace Sanzen.Tests;

/// <summary>
/// Il carico di disegno dei luoghi del dungeon (SNZ-263), senza disegnare: il motore headless non ha chiamate di disegno da leggere, quindi si
/// stimano come le conterebbe la scheda video. Per ogni stanza (Roccia viva e Cera, con le varianti), per il piano 1 composto dal seme, per il campo
/// base e per la piazza, da molti punti e giri del personaggio si contano, per ciò che entra nel campo visivo della camera (come
/// <c>ThirdPersonCamera</c>, fino a <c>cameraFar</c> della distanza lunga di <c>grafica.json</c>): le superfici dei pezzi (una chiamata l'una,
/// per ogni blocco di <see cref="PieceBlock"/> e per ogni copia a scena) e, per ogni luce con ombra che la camera tocca, le superfici dei pezzi
/// che fanno ombra dentro la sua portata, per i passi dell'ombra. All'aperto ci sono anche le nuvole a voxel (SNZ-271, <see cref="SkyClouds"/>), come nel gioco. Il tetto del dungeon (<c>max</c>) e quello di campo base e piazza, che non è stato abbassato (<c>maxOpenAir</c>), e i numeri della stima stanno in <c>prestazioni.json</c>.
/// </summary>
public static class DrawLoadCheck
{
    private const string Tag = "carico";
    private const string SettingsFile = "res://dati/prestazioni.json";
    private const string GraphicsFile = "res://dati/grafica.json";

    public readonly record struct Result(string Place, int Calls, int Objects, int Lights, int ShadowLights, int MainCalls, int ShadowCalls, Vector3 At, int Pieces, int Blocks, long TrianglesSeen, long TrianglesLoaded, long Copies);

    private readonly record struct Item(Aabb Box, int Surfaces, bool Shadow, float SeenTo, string Kind, long Triangles);

    private readonly record struct Lamp(Vector3 At, float Range, bool Shadow, float ShadowTo);

    public static async Task<List<string>> Run(Node host, PackedScene mainScene, string? only = null)
    {
        var failures = new List<string>();
        var main = mainScene.Instantiate<Main>();
        host.AddChild(main);
        await Frames(host, 1);
        try
        {
            var settings = JsonNode.Parse(FileAccess.GetFileAsString(SettingsFile))!["drawCalls"]!;
            var clouds = DaylightReader.Load(new GodotContentSource("res://dati")).Value.Clouds;
            var far = (float)JsonNode.Parse(FileAccess.GetFileAsString(GraphicsFile))!["viewDistances"]!["long"]!["cameraFar"]!.GetValue<double>();
            var (maxDungeon, maxOpen) = (settings["max"]!.GetValue<int>(), settings["maxOpenAir"]!.GetValue<int>());
            var results = new List<Result>();
            var levels = main.Levels!;
            var names = levels.All.Where(level => level.File.StartsWith("stanze/", StringComparison.Ordinal) || level.Name is "campo_base" or "piazza_campione").Select(level => level.Name).ToList();
            var floors = new DungeonFloorPlaces(main.Simulation!, levels);
            var floorPlace = floors.Floors!.PlaceOf(1);
            foreach (var name in names.Append(floorPlace).Where(name => only is null || name == only))
            {
                var plan = name == floorPlace ? floors.PlanOf(name) : levels.PlanOf(name);
                var result = await Measure(host, plan, name, settings, far, clouds);
                results.Add(result);
                GD.Print($"[{Tag}] {name}: {result.TrianglesSeen} triangoli visibili su {result.TrianglesLoaded} caricati ({result.Copies} copie, vista {far} m); {result.Calls} chiamate stimate (disegno {result.MainCalls}, ombre {result.ShadowCalls}) in {result.Objects} oggetti, {result.Lights} luci di cui {result.ShadowLights} con ombra, {result.Pieces} pezzi in {result.Blocks} blocchi, punto peggiore {result.At}");
                var max = plan.Level.Kind.IsDungeonRoom() ? maxDungeon : maxOpen;
                if (result.Calls > max)
                {
                    failures.Add($"{Tag}: {name} ha {result.Calls} chiamate di disegno stimate nel punto peggiore ({result.At}), sopra il tetto di {max} ({result.MainCalls} di disegno, {result.ShadowCalls} d'ombra)");
                }
            }

            GD.Print($"[{Tag}] peggiori: " + string.Join("; ", results.OrderByDescending(one => one.Calls).Take(6).Select(one => $"{one.Place} {one.Calls}")));
        }
        finally
        {
            host.RemoveChild(main);
            main.Free();
        }

        return failures;
    }

    private static async Task<Result> Measure(Node host, LevelPlan plan, string name, JsonNode settings, float far, CloudSettings clouds)
    {
        var place = LevelPlace.Build(plan);
        host.AddChild(place);
        if (!plan.Level.Indoor)
        {
            var sky = GameScenes.Instantiate<SkyClouds>(SkyClouds.ScenePath);
            place.AddChild(sky);
            sky.Shape(clouds);
            sky.Position = new Vector3(plan.Level.Width / 2f, 0f, plan.Level.Depth / 2f);
            GD.Print($"[{Tag}] {name}: nuvole a voxel {sky.Multimesh.InstanceCount} cubi in 1 MultiMesh, {sky.Multimesh.Mesh.GetSurfaceCount()} chiamata di disegno, ombra {sky.CastShadow}");
        }

        await Frames(host, 2);
        var shadowPasses = settings["shadowPasses"]!.GetValue<int>();
        var items = new List<Item>();
        foreach (var node in place.FindChildren("*", "GeometryInstance3D", true, false).OfType<GeometryInstance3D>())
        {
            if (!node.IsVisibleInTree())
            {
                continue;
            }

            var surfaces = node switch
            {
                MultiMeshInstance3D { Multimesh: { Mesh: { } mesh, VisibleInstanceCount: not 0 } } => mesh.GetSurfaceCount(),
                MeshInstance3D { Mesh: { } mesh } => mesh.GetSurfaceCount(),
                GpuParticles3D => 1,
                _ => 0,
            };
            if (surfaces == 0)
            {
                continue;
            }

            // Chi ha un riquadro suo (le nuvole a voxel) il motore lo scarta solo con quello.
            var box = node.GlobalTransform * (node.CustomAabb.Size != Vector3.Zero ? node.CustomAabb : node.GetAabb());
            items.Add(new Item(box, surfaces, node.CastShadow != GeometryInstance3D.ShadowCastingSetting.Off, node.VisibilityRangeEnd > 0f ? node.VisibilityRangeEnd : float.MaxValue, node.Name, Triangles(node)));
        }

        foreach (var particles in place.FindChildren("*", "GpuParticles3D", true, false).OfType<GpuParticles3D>().Where(one => one.IsVisibleInTree()))
        {
            items.Add(new Item(particles.GlobalTransform * particles.GetAabb(), Math.Max(1, particles.DrawPasses), false, float.MaxValue, particles.Name, 0));
        }

        var lamps = place.FindChildren("*", "OmniLight3D", true, false).OfType<OmniLight3D>().Where(light => light.IsVisibleInTree())
            .Select(light => new Lamp(light.GlobalPosition, light.OmniRange, light.ShadowEnabled, light.DistanceFadeEnabled && light.DistanceFadeShadow > 0f ? light.DistanceFadeShadow + light.DistanceFadeLength : float.MaxValue)).ToList();

        if (name.Contains("piano", StringComparison.Ordinal))
        {
            foreach (var piece in place.Blocks().GroupBy(block => block.Piece.Id.Value).OrderByDescending(group => group.Sum(block => block.Multimesh.Mesh.GetSurfaceCount())).Take(25))
            {
                GD.Print($"[{Tag}]   {piece.Key}: {piece.Count()} blocchi x {piece.First().Multimesh.Mesh.GetSurfaceCount()} superfici, {piece.Sum(block => block.Copies)} copie, {Triangles(piece.First()) / Math.Max(1, piece.First().Copies)} triangoli a copia, ombra {piece.First().CastShadow}, vista {piece.First().VisibilityRangeEnd}");
            }
        }

        var origin = place.GlobalPosition;
        var (fov, back, height) = (settings["fov"]!.GetValue<float>(), settings["cameraBack"]!.GetValue<float>(), settings["cameraHeight"]!.GetValue<float>());
        var (step, yaws) = (settings["step"]!.GetValue<int>(), settings["yaws"]!.GetValue<int>());
        var points = new List<Vector3>();
        if (plan.Start is { } start)
        {
            points.Add(new Vector3(start.X, start.Y, start.Z));
        }

        for (var x = step / 2f; x < plan.Level.Width; x += step)
        {
            for (var z = step / 2f; z < plan.Level.Depth; z += step)
            {
                var floor = plan.Boxes.Where(box => box.X0 <= x && x <= box.X1 && box.Z0 <= z && z <= box.Z1 && box.Walk).Select(box => box.Y1).DefaultIfEmpty(float.NaN).Max();
                if (!float.IsNaN(floor))
                {
                    points.Add(new Vector3(x, floor, z));
                }
            }
        }

        var best = new Result(name, 0, 0, 0, 0, 0, 0, Vector3.Zero, plan.Pieces.Count, place.Blocks().Count(), 0, items.Sum(item => item.Triangles), place.Blocks().Sum(block => (long)block.Copies));
        var camera = new Camera3D { Fov = fov, Far = far, Near = 0.05f };
        host.AddChild(camera);
        foreach (var point in points)
        {
            for (var turn = 0; turn < yaws; turn++)
            {
                var yaw = Mathf.Tau * turn / yaws;
                var forward = new Vector3(Mathf.Sin(yaw), 0f, -Mathf.Cos(yaw));
                var eye = origin + point + (Vector3.Up * height) - (forward * back);
                camera.GlobalTransform = new Transform3D(Basis.Identity, eye).LookingAt(eye + forward + (Vector3.Down * 0.15f), Vector3.Up);
                var planes = camera.GetFrustum();
                var seen = new List<Item>();
                foreach (var item in items)
                {
                    if (Inside(item.Box, planes) && DistanceTo(item.Box, eye) <= item.SeenTo)
                    {
                        seen.Add(item);
                    }
                }

                var drawn = seen.Sum(item => item.Surfaces);
                var seenTriangles = seen.Sum(item => item.Triangles);
                var shadowCalls = 0;
                var withShadow = 0;
                var lights = 0;
                foreach (var lamp in lamps)
                {
                    var around = new Aabb(lamp.At - (Vector3.One * lamp.Range), Vector3.One * lamp.Range * 2f);
                    if (!Inside(around, planes) || (eye - lamp.At).Length() > far)
                    {
                        continue;
                    }

                    lights++;
                    if (!lamp.Shadow || (eye - lamp.At).Length() > lamp.ShadowTo)
                    {
                        continue;
                    }

                    withShadow++;
                    shadowCalls += items.Where(item => item.Shadow && item.Box.Intersects(around)).Sum(item => item.Surfaces) * shadowPasses;
                }

                if (drawn + shadowCalls > best.Calls)
                {
                    best = best with { Calls = drawn + shadowCalls, MainCalls = drawn, ShadowCalls = shadowCalls, Objects = seen.Count, TrianglesSeen = seenTriangles, Lights = lights, ShadowLights = withShadow, At = point };
                }
            }
        }

        host.RemoveChild(camera);
        camera.Free();
        host.RemoveChild(place);
        place.Free();
        return best;
    }

    private static readonly Dictionary<Mesh, long> Known = [];

    // I triangoli di una copia della mesh, per le copie che si vedono.
    private static long Triangles(GeometryInstance3D node)
    {
        var (mesh, copies) = node switch
        {
            MultiMeshInstance3D { Multimesh: { } many } => (many.Mesh, (long)(many.VisibleInstanceCount < 0 ? many.InstanceCount : many.VisibleInstanceCount)),
            MeshInstance3D one => (one.Mesh, 1L),
            _ => (null, 0L),
        };
        if (mesh is null)
        {
            return 0;
        }

        if (!Known.TryGetValue(mesh, out var each))
        {
            for (var surface = 0; surface < mesh.GetSurfaceCount(); surface++)
            {
                var arrays = mesh.SurfaceGetArrays(surface);
                var indices = arrays[(int)Mesh.ArrayType.Index].AsInt32Array();
                each += indices.Length > 0 ? indices.Length / 3 : arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array().Length / 3;
            }

            Known[mesh] = each;
        }

        return each * copies;
    }

    private static bool Inside(Aabb box, Godot.Collections.Array<Plane> planes)
    {
        var center = box.GetCenter();
        var half = box.Size / 2f;
        foreach (var plane in planes)
        {
            var reach = (Mathf.Abs(plane.Normal.X) * half.X) + (Mathf.Abs(plane.Normal.Y) * half.Y) + (Mathf.Abs(plane.Normal.Z) * half.Z);
            if (plane.DistanceTo(center) - reach > 0f)
            {
                return false;
            }
        }

        return true;
    }

    private static float DistanceTo(Aabb box, Vector3 from)
    {
        // Come la VisibilityRange: dal mezzo del riquadro.
        return (box.GetCenter() - from).Length();
    }

    private static async Task Frames(Node host, int count)
    {
        for (var frame = 0; frame < count; frame++)
        {
            await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
        }
    }

    internal static string Format(double value) => value.ToString("0", CultureInfo.InvariantCulture);
}
