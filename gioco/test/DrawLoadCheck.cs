using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Levels;
using Sanzen.World;

namespace Sanzen.Tests;

/// <summary>
/// Il carico di disegno dei luoghi del dungeon (SNZ-263), senza disegnare: il motore headless non ha chiamate di disegno da leggere, quindi si
/// stimano come le conterebbe la scheda video. Per ogni stanza (Roccia viva e Cera, con le varianti), per il piano 1 composto dal seme, per il campo
/// base e per la piazza, da molti punti e giri del personaggio si contano, per ciò che entra nel campo visivo della camera (come
/// <c>ThirdPersonCamera</c>, fino a <c>cameraFar</c> della distanza lunga di <c>grafica.json</c>): le superfici dei pezzi (una chiamata l'una,
/// per ogni blocco di <see cref="PieceBlock"/> e per ogni copia a scena) e, per ogni luce con ombra che la camera tocca, le superfici dei pezzi
/// che fanno ombra dentro la sua portata, per i passi dell'ombra. Il tetto del dungeon (<c>max</c>) e quello di campo base e piazza, che non è stato abbassato (<c>maxOpenAir</c>), e i numeri della stima stanno in <c>prestazioni.json</c>.
/// <para>SNZ-266: si misurano tutti i piani; i punti sono dove si sta in piedi (nel dungeon sotto il soffitto, non in cima ai muri); il riquadro di
/// un blocco viene dalle sue copie, perché senza finestra il motore non calcola quello di una <c>MultiMesh</c>; in un piano contano solo le zone
/// che si vedono dal personaggio e dalla camera (<see cref="FloorSight"/>), e una griglia di raggi controlla che nessuna zona nascosta entri
/// nel campo prima della nebbia. Il tetto dei triangoli visibili nel dungeon è <c>maxTriangles</c>.</para>
/// </summary>
public static class DrawLoadCheck
{
    private const string Tag = "carico";
    private const string SettingsFile = "res://dati/prestazioni.json";
    private const string GraphicsFile = "res://dati/grafica.json";

    public readonly record struct Result(string Place, int Calls, int Objects, int Lights, int ShadowLights, int MainCalls, int ShadowCalls, Vector3 At, int Pieces, int Blocks, long TrianglesSeen, long TrianglesLoaded, long Copies)
    {
        /// <summary>Il punto e il giro in cui si vedono più triangoli, che non è per forza quello con più chiamate.</summary>
        public (long Triangles, Vector3 At) MostTriangles { get; init; }

        /// <summary>Di un piano con le zone (SNZ-266): i raggi della camera che passano per una zona nascosta prima della nebbia, e il primo.</summary>
        public (int Rays, int Holes, string? First) Sight { get; init; }
    }

    // La vista di un luogo: fin dove disegna la camera, dove la nebbia copre tutto e, in un piano, quanti collegamenti oltre la zona si vedono.
    private readonly record struct View(float Far, float FogEnd, int Links);

    private readonly record struct Item(Aabb Box, int Surfaces, bool Shadow, float SeenTo, string Kind, long Triangles, int? Zone);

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
            var graphics = JsonNode.Parse(FileAccess.GetFileAsString(GraphicsFile))!;
            var (open, dungeon) = (graphics["viewDistances"]!["long"]!, graphics["dungeon"]!);
            var outside = new View(Number(open, "cameraFar"), Number(open, "fogEnd"), 0);
            var inside = new View(Math.Min(outside.Far, Number(dungeon["view"]!, "cameraFar")), Math.Min(outside.FogEnd, Number(dungeon["view"]!, "fogEnd")), dungeon["linksSeen"]!.GetValue<int>());
            var (maxDungeon, maxOpen, maxTriangles) = (settings["max"]!.GetValue<int>(), settings["maxOpenAir"]!.GetValue<int>(), settings["maxTriangles"]!.GetValue<long>());
            var results = new List<Result>();
            var levels = main.Levels!;
            var names = levels.All.Where(level => level.File.StartsWith("stanze/", StringComparison.Ordinal) || level.Name is "campo_base" or "piazza_campione" or "citta").Select(level => level.Name).ToList();
            var floors = new DungeonFloorPlaces(main.Simulation!, levels);
            // Ogni piano del dungeon, composto dal seme (SNZ-266; SNZ-263 misurava il primo).
            var floorPlaces = floors.Floors!.Numbers.Select(floors.Floors.PlaceOf).ToHashSet();
            foreach (var name in names.Concat(floorPlaces).Where(name => only is null || name == only))
            {
                var isFloor = floorPlaces.Contains(name);
                var plan = isFloor ? floors.PlanOf(name) : levels.PlanOf(name);
                var inDungeon = plan.Level.Kind.IsDungeonRoom();
                var view = inDungeon ? inside : outside;
                var sight = isFloor ? floors.SightOf(name) : null;
                if (sight is { HasSightLines: false })
                {
                    failures.Add($"{Tag}: {name} non ha le linee di vista fra le zone");
                }

                var result = await Measure(host, plan, sight, name, settings, view);
                results.Add(result);
                GD.Print($"[{Tag}] {name}: {result.MostTriangles.Triangles} triangoli visibili al più (in {result.MostTriangles.At}) su {result.TrianglesLoaded} caricati ({result.Copies} copie, vista {view.Far} m); {result.Calls} chiamate stimate (disegno {result.MainCalls}, ombre {result.ShadowCalls}, {result.TrianglesSeen} triangoli) in {result.Objects} oggetti, {result.Lights} luci di cui {result.ShadowLights} con ombra, {result.Pieces} pezzi in {result.Blocks} blocchi, punto peggiore {result.At}");
                var max = inDungeon ? maxDungeon : maxOpen;
                if (result.Calls > max)
                {
                    failures.Add($"{Tag}: {name} ha {result.Calls} chiamate di disegno stimate nel punto peggiore ({result.At}), sopra il tetto di {max} ({result.MainCalls} di disegno, {result.ShadowCalls} d'ombra)");
                }

                if (inDungeon && result.MostTriangles.Triangles > maxTriangles)
                {
                    failures.Add($"{Tag}: {name} ha {result.MostTriangles.Triangles} triangoli visibili in {result.MostTriangles.At}, sopra il tetto di {maxTriangles}");
                }

                if (result.Sight is { Rays: > 0 } rays)
                {
                    GD.Print($"[{Tag}] {name}: zone, {rays.Holes} raggi su {rays.Rays} passano per una zona nascosta prima della nebbia ({view.FogEnd} m), collegamenti visti {view.Links}{(rays.First is { } first ? $"; il primo: {first}" : string.Empty)}");
                    if (rays.Holes > 0)
                    {
                        failures.Add($"{Tag}: {name}: {rays.Holes} raggi della camera vedono una zona che non si disegna, come {rays.First}");
                    }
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

    private static float Number(JsonNode node, string name) => (float)node[name]!.GetValue<double>();

    private static async Task<Result> Measure(Node host, LevelPlan plan, FloorSight? sight, string name, JsonNode settings, View view)
    {
        var far = view.Far;
        var place = LevelPlace.Build(plan, sight);
        host.AddChild(place);
        await Frames(host, 2);
        await host.ToSignal(host.GetTree(), SceneTree.SignalName.PhysicsFrame);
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

            // Senza finestra il motore non calcola il riquadro di una MultiMesh: quello del blocco viene dalle sue copie (SNZ-266).
            var box = node.GlobalTransform * (node is PieceBlock block ? block.Bounds : node.GetAabb());
            items.Add(new Item(box, surfaces, node.CastShadow != GeometryInstance3D.ShadowCastingSetting.Off, node.VisibilityRangeEnd > 0f ? node.VisibilityRangeEnd : float.MaxValue, node.Name, Triangles(node), ZoneOf(place, node)));
        }

        foreach (var particles in place.FindChildren("*", "GpuParticles3D", true, false).OfType<GpuParticles3D>().Where(one => one.IsVisibleInTree()))
        {
            items.Add(new Item(particles.GlobalTransform * particles.GetAabb(), Math.Max(1, particles.DrawPasses), false, float.MaxValue, particles.Name, 0, ZoneOf(place, particles)));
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

        var indoor = plan.Level.Kind.IsDungeonRoom();
        for (var x = step / 2f; x < plan.Level.Width; x += step)
        {
            for (var z = step / 2f; z < plan.Level.Depth; z += step)
            {
                // Dove si sta in piedi: sopra un corpo (il pavimento del dungeon ferma solo la camera), con la testa libera.
                var column = plan.Boxes.Where(box => box.X0 <= x && x <= box.X1 && box.Z0 <= z && z <= box.Z1).ToList();
                // Dove c'è un tetto (il soffitto del dungeon) solo sotto il tetto, e nel dungeon sempre: in cima ai muri non si va.
                var stands = column.Where(box => (box.Walk || box.Camera) && !column.Any(other => other != box && other.Y0 < box.Y1 + Headroom && other.Y1 > box.Y1 + 0.01f)).ToList();
                var roofed = stands.Where(box => column.Any(other => other.Y0 >= box.Y1 + Headroom)).ToList();
                var floor = (roofed.Count > 0 || indoor ? roofed : stands).Select(box => box.Y1).DefaultIfEmpty(float.NaN).Max();
                if (!float.IsNaN(floor))
                {
                    points.Add(new Vector3(x, floor, z));
                }
            }
        }

        var best = new Result(name, 0, 0, 0, 0, 0, 0, Vector3.Zero, plan.Pieces.Count, place.Blocks().Count(), 0, items.Sum(item => item.Triangles), place.Blocks().Sum(block => (long)block.Copies));
        var camera = new Camera3D { Fov = fov, Far = far, Near = 0.05f };
        host.AddChild(camera);
        var space = place.GetWorld3D().DirectSpaceState;
        var (rays, holes, firstHole) = (0, 0, (string?)null);
        var mostTriangles = (0L, Vector3.Zero);
        foreach (var point in points)
        {
            for (var turn = 0; turn < yaws; turn++)
            {
                var yaw = Mathf.Tau * turn / yaws;
                var forward = new Vector3(Mathf.Sin(yaw), 0f, -Mathf.Cos(yaw));
                var head = origin + point + (Vector3.Up * height);
                var eye = head - (forward * back);
                if (sight is not null)
                {
                    // Come la camera del gioco, che i muri spingono avanti: dove sta lei si decide che cosa si vede.
                    eye = Hit(space, head, eye) is { } wall ? wall + (forward * 0.2f) : eye;
                }

                camera.GlobalTransform = new Transform3D(Basis.Identity, eye).LookingAt(eye + forward + (Vector3.Down * 0.15f), Vector3.Up);
                var planes = camera.GetFrustum();
                var shown = sight?.Seen([sight.ZoneAt(point.X, point.Z), sight.ZoneAt(eye.X - origin.X, eye.Z - origin.Z)], view.Links);
                var seen = new List<Item>();
                foreach (var item in items)
                {
                    if (Inside(item.Box, planes) && DistanceTo(item.Box, eye) <= item.SeenTo && (shown is null || item.Zone is not { } zone || shown.Contains(zone)))
                    {
                        seen.Add(item);
                    }
                }

                if (sight is not null && shown is not null)
                {
                    var (cast, through, example) = Holes(space, camera, sight, shown, origin, view.FogEnd, settings);
                    (rays, holes) = (rays + cast, holes + through);
                    firstHole ??= example is null ? null : $"da {point} verso {Mathf.RadToDeg(yaw):0}°: {example}";
                }

                var trianglesNow = seen.Sum(item => item.Triangles);
                if (trianglesNow > mostTriangles.Item1)
                {
                    mostTriangles = (trianglesNow, point);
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
        return best with { MostTriangles = mostTriangles, Sight = (rays, holes, firstHole) };
    }

    // La zona in cui il luogo mette un blocco o una copia a scena (o un loro figlio); null se si vede sempre.
    private static int? ZoneOf(LevelPlace place, Node node)
    {
        for (var at = node; at is not null && at != place; at = at.GetParent())
        {
            if (at is Node3D one && place.Zoned.TryGetValue(one, out var zone))
            {
                return zone;
            }
        }

        return null;
    }

    // Il primo punto in cui il segmento tocca un corpo che ferma il personaggio o la camera.
    private static Vector3? Hit(PhysicsDirectSpaceState3D space, Vector3 from, Vector3 to)
    {
        var hit = space.IntersectRay(PhysicsRayQueryParameters3D.Create(from, to, SolidMask));
        return hit.Count > 0 ? hit["position"].AsVector3() : null;
    }

    private const uint SolidMask = 3;

    // L'altezza libera che serve per starci in piedi, in metri.
    private const float Headroom = 1.8f;

    /// <summary>
    /// I buchi (SNZ-266): una griglia di raggi nel campo della camera, fino a dove la nebbia copre tutto o al primo corpo; un raggio che prima di
    /// fermarsi passa sopra una zona nascosta vedrebbe il vuoto dove c'è una stanza. Restituisce i raggi, quelli che lo fanno e il primo.
    /// </summary>
    private static (int Rays, int Holes, string? First) Holes(PhysicsDirectSpaceState3D space, Camera3D camera, FloorSight sight, IReadOnlySet<int> shown, Vector3 origin, float fogEnd, JsonNode settings)
    {
        var (columns, rows) = (settings["sightRays"]![0]!.GetValue<int>(), settings["sightRays"]![1]!.GetValue<int>());
        var basis = camera.GlobalTransform.Basis;
        var (ahead, right, up) = (-basis.Z, basis.X, basis.Y);
        var tall = Mathf.Tan(Mathf.DegToRad(camera.Fov) / 2f);
        var wide = tall * 16f / 9f;
        var eye = camera.GlobalPosition;
        var (holes, first) = (0, (string?)null);
        for (var column = 0; column < columns; column++)
        {
            for (var row = 0; row < rows; row++)
            {
                var across = ((column + 0.5f) / columns * 2f) - 1f;
                var down = ((row + 0.5f) / rows * 2f) - 1f;
                var direction = (ahead + (right * across * wide) - (up * down * tall)).Normalized();
                var end = eye + (direction * fogEnd);
                var stop = Hit(space, eye, end) is { } hit ? hit + (direction * 0.25f) : end;
                var length = (stop - eye).Length();
                for (var walked = 0f; walked <= length; walked += 0.5f)
                {
                    var at = eye + (direction * walked) - origin;
                    if (sight.ZoneAt(at.X, at.Z) is { } zone && !shown.Contains(zone))
                    {
                        holes++;
                        first ??= $"la zona {zone} a {walked:0.0} m, in {at}";
                        break;
                    }
                }
            }
        }

        return (columns * rows, holes, first);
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
