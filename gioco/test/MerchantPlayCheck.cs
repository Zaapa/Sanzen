using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Levels;
using Sanzen.Gameplay.Interactions;
using Sanzen.World;

namespace Sanzen.Tests;

/// <summary>
/// Il collaudo dei mercanti coi modelli (seguito di SNZ-30, SNZ-5), scritto dal tester e lanciato da strumenti/test-citta dopo
/// <see cref="TownCheck"/>. Nella città vera, per ogni mercante:
/// <list type="bullet">
/// <item>l'idle intero, a passi di 1/15 s, coi vertici mossi dallo scheletro: nessuno entra nei muri, nel bancone o negli oggetti della bottega
/// più di 3 cm, e si dice quanto la figura sporge fuori dalla capsula che ferma;</item>
/// <item>da ogni posto a cui si arriva a piedi a meno di 1,4 m dal mercante, dopo averlo spinto contro di lui e contro la bottega
/// (in diagonale compresa), il personaggio se ne va camminando: non resta incastrato fra mercante e bottega.</item>
/// </list>
/// </summary>
public static class MerchantPlayCheck
{
    private const string Town = "citta";
    private const int PhysicsFramesPerSecond = 60;
    private const float IdleStep = 1f / 15f;
    private const float Tolerance = 0.03f;

    private static Rid _ignored;

    public static async Task<List<string>> Run(Node host, PackedScene testPlayScene)
    {
        var failures = new List<string>();
        var content = ContentLoader.Load(new GodotContentSource("res://dati")).Value;
        var levels = LevelLibrary.Load(LevelFiles.ReadAll(), content).Value;
        var play = testPlayScene.Instantiate<TestPlay>();
        play.DebugCommandsOverride = true;
        play.Levels = levels;
        play.Interactions = GameComposition.Interactions(content);
        host.AddChild(play);
        _ignored = play.Player.GetRid();
        await Frames(host, 3);
        try
        {
            var trial = play.GetNode<LevelTrial>("LevelTrial");
            trial.Go(Town);
            await Frames(host, 3);
            var merchants = trial.Level?.GetChildren().OfType<InteractionSpot>().Where(spot => spot.Marker?.Kind == LevelMarkerKind.Merchant).ToList() ?? [];
            if (merchants.Count < 2)
            {
                failures.Add($"mercanti: in città ce ne sono {merchants.Count}, attesi almeno 2");
            }

            foreach (var spot in merchants)
            {
                failures.AddRange(await IdleStaysOut(host, play, trial.Level!, spot));
            }

            foreach (var spot in merchants)
            {
                failures.AddRange(await NobodyStuck(host, play, trial, spot));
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

    // L'idle intero, coi vertici mossi dallo scheletro: nessuno dentro i muri, il bancone o gli oggetti della bottega più dello scarto,
    // e quanto la figura esce dalla capsula.
    private static async Task<List<string>> IdleStaysOut(Node host, TestPlay play, LevelPlace level, InteractionSpot spot)
    {
        var failures = new List<string>();
        var id = spot.Marker!.Id;
        var model = spot.GetNode<Node3D>("Merchant/Body").GetChildren().OfType<Node3D>().Single();
        var player = model.GetNode<AnimationPlayer>("Model/AnimationPlayer");
        var idle = player.GetAnimation("idle");
        var space = play.GetWorld3D().DirectSpaceState;
        var obstacle = spot.GetNode<StaticBody3D>("Merchant/Obstacle").GetRid();
        var skinned = model.FindChildren("*", nameof(MeshInstance3D), true, false).OfType<MeshInstance3D>().Select(Skinned).Where(mesh => mesh is not null).Select(mesh => mesh!).ToList();
        if (skinned.Count == 0)
        {
            failures.Add($"mercanti: del modello del mercante {id} non si leggono i vertici");
            return failures;
        }

        var (widest, widestBone, widestAt) = (0f, string.Empty, 0f);
        var touched = new Dictionary<string, (float At, string What, int Count, float Depth)>();
        var length = (float)idle.Length;
        var wasAt = player.CurrentAnimationPosition;
        var center = spot.GlobalPosition;
        using var point = new PhysicsPointQueryParameters3D { CollisionMask = 3u, Exclude = [obstacle, _ignored] };
        for (var at = 0f; at <= length + 0.0001f; at += IdleStep)
        {
            player.Seek(at, true);
            foreach (var mesh in skinned)
            {
                var poses = mesh.Binds.Select(bind => mesh.Skeleton.GlobalTransform * mesh.Skeleton.GetBoneGlobalPose(bind.Bone) * bind.Pose).ToArray();
                var meshToSkeleton = mesh.Instance.GlobalTransform;
                for (var v = 0; v < mesh.Vertices.Length; v++)
                {
                    var bind = mesh.BoneOf[v];
                    var world = bind >= 0 ? poses[bind] * mesh.Vertices[v] : meshToSkeleton * mesh.Vertices[v];
                    var flat = new Vector2(world.X - center.X, world.Z - center.Z).Length();
                    var bone = bind >= 0 ? mesh.Binds[bind].Name : "?";
                    if (flat > widest)
                    {
                        (widest, widestBone, widestAt) = (flat, bone, at);
                    }

                    if (!Inside(space, point, world))
                    {
                        continue;
                    }

                    // Dentro anche spostato dello scarto in ogni verso: non è solo un tocco.
                    if (!new[] { Vector3.Right, Vector3.Left, Vector3.Up, Vector3.Down, Vector3.Forward, Vector3.Back }.All(way => Inside(space, point, world + (way * Tolerance))))
                    {
                        continue;
                    }

                    var local = world - level.GlobalPosition;
                    var found = level.Plan.Boxes.Where(b => local.X >= b.X0 && local.X <= b.X1 && local.Y >= b.Y0 && local.Y <= b.Y1 && local.Z >= b.Z0 && local.Z <= b.Z1).Take(1).ToList();
                    var what = found.Count > 0 && found[0] is var inside ? $"il solido del luogo da ({inside.X0:0.00}, {inside.Y0:0.00}, {inside.Z0:0.00}) a ({inside.X1:0.00}, {inside.Y1:0.00}, {inside.Z1:0.00})" : "un solido del luogo";
                    var depth = found.Count > 0 ? new[] { local.X - found[0].X0, found[0].X1 - local.X, local.Y - found[0].Y0, found[0].Y1 - local.Y, local.Z - found[0].Z0, found[0].Z1 - local.Z }.Min() : 0f;
                    touched[bone] = touched.TryGetValue(bone, out var known) ? known with { Count = known.Count + 1, Depth = Math.Max(known.Depth, depth) } : (at, $"{what} in {world - center}", 1, depth);
                }
            }
        }

        player.Seek(wasAt, true);
        await Frames(host, 2);
        GD.Print($"[test-città] mercante {id}: nell'idle ({length:0.00} s) il punto più lontano dal suo asse è a {widest:0.00} m (osso {widestBone}, a {widestAt:0.00} s); la capsula ha raggio 0,35");
        foreach (var (bone, (at, what, count, depth)) in touched)
        {
            failures.Add($"mercanti: nell'idle del mercante {id} l'osso {bone} entra in {what} fino a {depth:0.00} m dentro (da {at:0.00} s, {count} vertici in tutto l'idle)");
        }

        return failures;
    }

    private static bool Inside(PhysicsDirectSpaceState3D space, PhysicsPointQueryParameters3D point, Vector3 at)
    {
        point.Position = at;
        return space.IntersectPoint(point, 1).Count > 0;
    }

    private sealed record Bind(int Bone, Transform3D Pose, string Name);

    private sealed record SkinnedMesh(MeshInstance3D Instance, Skeleton3D Skeleton, Bind[] Binds, Vector3[] Vertices, int[] BoneOf);

    // I vertici del modello e l'osso che pesa di più su ognuno (i modelli di Blockbench hanno un osso per pezzo).
    private static SkinnedMesh? Skinned(MeshInstance3D instance)
    {
        if (instance.Mesh is not ArrayMesh mesh || instance.GetNodeOrNull<Skeleton3D>(instance.Skeleton) is not { } skeleton || instance.Skin is not { } skin)
        {
            return null;
        }

        var binds = Enumerable.Range(0, skin.GetBindCount()).Select(b =>
        {
            var bone = skin.GetBindBone(b);
            if (bone < 0)
            {
                bone = skeleton.FindBone(skin.GetBindName(b));
            }

            return new Bind(bone, skin.GetBindPose(b), skeleton.GetBoneName(bone));
        }).ToArray();
        var vertices = new List<Vector3>();
        var boneOf = new List<int>();
        for (var s = 0; s < mesh.GetSurfaceCount(); s++)
        {
            var arrays = mesh.SurfaceGetArrays(s);
            var positions = arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            var bones = arrays[(int)Mesh.ArrayType.Bones].AsInt32Array();
            var weights = arrays[(int)Mesh.ArrayType.Weights].AsFloat32Array();
            var per = positions.Length > 0 && bones.Length > 0 ? bones.Length / positions.Length : 0;
            for (var v = 0; v < positions.Length; v++)
            {
                vertices.Add(positions[v]);
                var best = -1;
                var heaviest = 0f;
                for (var k = 0; k < per; k++)
                {
                    if (weights[(v * per) + k] > heaviest)
                    {
                        (best, heaviest) = (bones[(v * per) + k], weights[(v * per) + k]);
                    }
                }

                boneOf.Add(best);
            }
        }

        return vertices.Count == 0 ? null : new SkinnedMesh(instance, skeleton, binds, [.. vertices], [.. boneOf]);
    }


    // Da ogni posto vicino al mercante a cui si arriva a piedi, spinto contro di lui, se ne va.
    private static async Task<List<string>> NobodyStuck(Node host, TestPlay play, LevelTrial trial, InteractionSpot spot)
    {
        var failures = new List<string>();
        var id = spot.Marker!.Id;
        var home = spot.GlobalPosition;
        var space = play.GetWorld3D().DirectSpaceState;
        // Le botteghe stanno sulla terrazza a +3 (SNZ-363): il pavimento si cerca alla quota del mercante.
        var ground = new Ground(space, trial.Shown!.Position with { Y = home.Y }, trial.Level!.Plan.Level.Width, trial.Level.Plan.Level.Depth);
        var paths = ground.InFrontOf(home);
        if (paths.Count == 0)
        {
            failures.Add($"mercanti: davanti al mercante {id}, oltre il bancone (da 2,7 a 4 m verso +z), non c'è un posto in cui stare in piedi da cui partire a piedi");
            return failures;
        }

        var near = paths.Select(ground.Feet).Where(at => Flat(at - home).Length() < 1.4f).OrderBy(at => Flat(at - home).Length()).ToList();

        // Al più 8 posti, sparsi: i più vicini prima, poi uno ogni tanto.
        var picked = near.Count <= 8 ? near : [.. Enumerable.Range(0, 8).Select(i => near[i * near.Count / 8])];
        var tried = 0;
        var worst = float.PositiveInfinity;
        foreach (var start in picked)
        {
            foreach (var push in new[] { Flat(home - start).Normalized(), Rotate(Flat(home - start).Normalized(), Mathf.Pi / 4f), Rotate(Flat(home - start).Normalized(), -Mathf.Pi / 4f) })
            {
                tried++;
                await PutPlayer(host, play, start);
                var (_, closest) = await Walk(host, play, push, run: false, seconds: 0.8f, watch: home);
                worst = Math.Min(worst, closest);
                if (closest < 0.6f)
                {
                    failures.Add($"mercanti: spinto contro il mercante {id} da {start - trial.Shown.Position} gli si entra dentro (a {closest:0.00} m dal centro)");
                }

                // Se ne va: prima indietro, poi in una delle 8 direzioni.
                var from = play.Player.GlobalPosition;
                var away = -push;
                var (moved, _) = await Walk(host, play, away, run: false, seconds: 0.8f);
                var gone = moved;
                for (var step = 0; step < 8 && gone < 0.4f; step++)
                {
                    var (more, _) = await Walk(host, play, new Vector2(Mathf.Cos(step * Mathf.Pi / 4f), Mathf.Sin(step * Mathf.Pi / 4f)), run: false, seconds: 0.8f);
                    gone = Math.Max(gone, more);
                }

                if (gone < 0.4f)
                {
                    failures.Add($"mercanti: accanto al mercante {id}, in {from - trial.Shown.Position}, il personaggio resta incastrato (al più {gone:0.00} m in 9 direzioni)");
                }
            }
        }

        GD.Print($"[test-città] mercante {id}: {near.Count} posti a piedi a meno di 1,4 m, {tried} spinte contro di lui da {picked.Count} posti; il più vicino al centro {worst:0.00} m; nessuno resta incastrato se non scritto sopra");
        return failures;
    }

    private static Vector2 Flat(Vector3 vector) => new(vector.X, vector.Z);

    private static Vector2 Rotate(Vector2 vector, float angle) => vector.Rotated(angle);

    // Cammina nella direzione del mondo (x, z) con la camera girata a nord: dice quanto si è allontanato dal punto di partenza alla
    // fine, e quanto ci si è avvicinati in pianta a watch.
    private static async Task<(float Moved, float Closest)> Walk(Node host, TestPlay play, Vector2 way, bool run, float seconds, Vector3? watch = null)
    {
        var from = play.Player.GlobalPosition;
        var actions = new List<string>();
        if (way.X > 0.3f)
        {
            actions.Add("move_right");
        }

        if (way.X < -0.3f)
        {
            actions.Add("move_left");
        }

        if (way.Y > 0.3f)
        {
            actions.Add("move_down");
        }

        if (way.Y < -0.3f)
        {
            actions.Add("move_up");
        }

        if (run)
        {
            actions.Add("run");
        }

        var pitch = play.Camera.LookPitch;
        var closest = float.PositiveInfinity;
        play.Camera.SetLook(0f, pitch);
        foreach (var action in actions)
        {
            Input.ActionPress(action);
        }

        var frames = (int)(seconds * PhysicsFramesPerSecond);
        for (var frame = 0; frame < frames; frame++)
        {
            play.Camera.SetLook(0f, pitch);
            await PhysicsFrames(host, 1);
            if (watch is { } point)
            {
                closest = Math.Min(closest, Flat(play.Player.GlobalPosition - point).Length());
            }
        }

        ReleaseAll();
        await PhysicsFrames(host, 10);
        return (Flat(play.Player.GlobalPosition - from).Length(), closest);
    }

    private static void ReleaseAll()
    {
        foreach (var action in new[] { "move_left", "move_right", "move_up", "move_down", "run", "crouch", "attack", "interact" })
        {
            Input.ActionRelease(action);
        }
    }

    private static async Task PutPlayer(Node host, TestPlay play, Vector3 at)
    {
        play.Player.GlobalPosition = at;
        play.Player.Velocity = Vector3.Zero;
        await Frames(host, 2);
        play.Player.GlobalPosition = at;
    }

    private static bool Free(PhysicsDirectSpaceState3D space, Vector3 feet)
    {
        using var capsule = new CapsuleShape3D { Radius = 0.4f, Height = 1.6f };
        using var body = new PhysicsShapeQueryParameters3D
        {
            Shape = capsule,
            Transform = new Transform3D(Basis.Identity, feet + (Vector3.Up * 1.0f)),
            CollisionMask = 3u,
        };
        body.Exclude = [_ignored];
        if (space.IntersectShape(body, 1).Count > 0)
        {
            return false;
        }

        using var ray = PhysicsRayQueryParameters3D.Create(feet + (Vector3.Up * 0.2f), feet + (Vector3.Down * 0.3f), 3u);
        return space.IntersectRay(ray).Count > 0;
    }

    // Il pavimento della città a passi di 25 cm: dove il corpo sta in piedi e dove ci si arriva a piedi.
    private sealed class Ground(PhysicsDirectSpaceState3D space, Vector3 corner, int width, int depth)
    {
        private const float Step = 0.25f;
        private readonly Dictionary<(int I, int K), bool> _free = [];

        public Vector3 Feet((int I, int K) cell) => corner + new Vector3((cell.I + 0.5f) * Step, 0f, (cell.K + 0.5f) * Step);

        // Dove si arriva a piedi partendo davanti al mercante, oltre il bancone: il primo posto in cui si sta in piedi lungo +z (le
        // botteghe della città babilonese guardano a sud, SNZ-363), da
        // 2,7 a 4 m a passi di 25 cm. Vuoto se non ce n'è nessuno.
        public HashSet<(int I, int K)> InFrontOf(Vector3 home)
        {
            for (var distance = 2.7f; distance <= 4.001f; distance += Step)
            {
                var seen = From(home + new Vector3(0f, 0f, distance));
                if (seen.Count > 0)
                {
                    return seen;
                }
            }

            return [];
        }

        public HashSet<(int I, int K)> From(Vector3 start)
        {
            var first = (I: (int)((start.X - corner.X) / Step), K: (int)((start.Z - corner.Z) / Step));
            var seen = new HashSet<(int I, int K)>();
            if (!IsFree(first))
            {
                return seen;
            }

            var queue = new Queue<(int I, int K)>();
            seen.Add(first);
            queue.Enqueue(first);
            while (queue.TryDequeue(out var cell))
            {
                foreach (var next in new[] { (cell.I + 1, cell.K), (cell.I - 1, cell.K), (cell.I, cell.K + 1), (cell.I, cell.K - 1) })
                {
                    if (!seen.Contains(next) && IsFree(next))
                    {
                        seen.Add(next);
                        queue.Enqueue(next);
                    }
                }
            }

            return seen;
        }

        private bool IsFree((int I, int K) cell)
        {
            if (cell.I < 0 || cell.K < 0 || cell.I >= width / Step || cell.K >= depth / Step)
            {
                return false;
            }

            if (!_free.TryGetValue(cell, out var free))
            {
                free = Free(space, Feet(cell));
                _free[cell] = free;
            }

            return free;
        }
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
