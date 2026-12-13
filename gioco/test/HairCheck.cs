using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Common;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Registries;
using Sanzen.Gameplay;

namespace Sanzen.Tests;

/// <summary>
/// Livello 2 di SNZ-145: i capelli lunghi cadono. Ogni capigliatura lunga, addosso a una pedina che fa tutto ciò che fa un giocatore,
/// a 60 fotogrammi al secondo: quanto entra nel corpo, quanto si stacca dal punto d'attacco sulla testa e quanto sporge, cioè i gradi
/// fra il filo che va dall'attacco alla punta e com'è da ferma. Le misure sono sulla mesh, in unità del modello.
/// </summary>
public sealed class HairCheck
{
    private const string AvatarScene = "res://scenes/gameplay/player_avatar.tscn";
    private const float Frame = 1f / 60f;
    private const float Units = 16f;

    // Quanto si ammette, in unità e in gradi. Da fermi i capelli sono quelli del modello.
    private const float MostInside = 1.2f;
    private const float MostDetached = 0.1f;
    private const float MostDegrees = 50f;
    private const float MostDegreesStill = 1f;

    // Correndo restano indietro di almeno tanti gradi; a terra non stanno più sotto di così, in unità (la
    // nuca dei capelli lunghi, che è della testa).
    private const float LeastDegrees = 15f;
    private const float MostUnderFloor = 1.6f;

    // Dove comincia e dove finisce, a riposo, ogni pezzo che cade, e quanto è largo da una parte: le misure del modello.
    private static readonly Dictionary<string, Strand[]> Long = new()
    {
        ["hair_long"] = [new(new(0f, 28.5f, 4.5f), new(0f, 19.5f, 4.5f), 5f)],
        ["hair_braid"] = [new(new(0f, 33f, 7f), new(0f, 20.5f, 7f), 2.5f)],
        ["hair_ponytail"] = [new(new(0f, 37f, 8.5f), new(0f, 22.5f, 9f), 3.5f)],
        ["hair_two_braids"] = [new(new(-5f, 33f, 4f), new(-5.7f, 20.3f, 8.6f), 2.5f), new(new(5f, 33f, 4f), new(5.7f, 20.3f, 8.6f), 2.5f)],
        ["hair_dreadlocks"] =
        [
            new(new(-4f, 29.5f, 4.5f), new(-4.4f, 21.5f, 4.5f), 1.2f), new(new(-1.5f, 29.5f, 4.5f), new(-1.7f, 18.5f, 4.5f), 1.2f),
            new(new(1.5f, 29.5f, 4.5f), new(1.8f, 20.5f, 4.5f), 1.2f), new(new(4f, 29.5f, 4.5f), new(4.5f, 19.5f, 4.5f), 1.2f),
        ],
        ["hair_half_up"] =
        [
            new(new(-3.5f, 32f, 3f), new(-4.35f, 27.04f, 3.76f), 1.5f), new(new(-0.5f, 32f, 4f), new(-0.4f, 26.02f, 4.81f), 2f), new(new(3f, 32.5f, 3f), new(3.89f, 27.54f, 3.76f), 1.5f),
        ],
    };

    // I pezzi del corpo contro cui si misura (base.bbmodel): l'osso, da, a.
    private static readonly (string Bone, Aabb Box)[] Body =
    [
        ("head", Box(-4f, 28f, -4f, 4f, 36f, 4f)), ("torso", Box(-4.5f, 22f, -3f, 4.5f, 27f, 2f)), ("torso", Box(-3.5f, 19f, -2f, 3.5f, 22f, 2f)), ("pelvis", Box(-4.5f, 17f, -2f, 4.5f, 19f, 2f)),
        ("upper_arm_l", Box(-8f, 24f, -1.5f, -5f, 27f, 1.5f)), ("upper_arm_r", Box(5f, 24f, -1.5f, 8f, 27f, 1.5f)),
        ("forearm_l", Box(-8f, 18f, -1.5f, -5f, 22f, 1.5f)), ("forearm_r", Box(5f, 18f, -1.5f, 8f, 22f, 1.5f)),
    ];

    private static readonly Deed[] Deeds =
    [
        new("fermo", 1f, (_, _) => Vector3.Zero, MostDegreesStill),
        new("accovacciato", 1.5f, (avatar, _) =>
        {
            avatar.IsLow = true;
            return Vector3.Zero;
        }, MostDegrees),
        new("accovacciato che cammina", 1.5f, (avatar, _) =>
        {
            avatar.IsLow = true;
            return new(0f, 0f, -2.5f);
        }, MostDegrees),
        new("corsa", 2f, (_, time) => time < 1.6f ? new(0f, 0f, -8f) : Vector3.Zero, MostDegrees, LeastDegrees),
        new("corsa di lato e indietro", 2f, (_, time) => time < 1f ? new(8f, 0f, 0f) : new(0f, 0f, 5f), MostDegrees),
        new("salto", 1.6f, (avatar, time) =>
        {
            const float Up = 5.75f;
            const float Gravity = 15f;
            var flight = time - 0.4f;
            var airborne = flight >= 0f && flight < 2f * Up / Gravity;
            (avatar.IsAirborne, avatar.Jumps) = (airborne, airborne ? (byte)1 : (byte)0);
            return new(0f, airborne ? Up - (Gravity * flight) : 0f, -8f);
        }, MostDegrees),
        new("dash", 1.3f, (avatar, time) =>
        {
            var dashing = time is >= 0.4f and < 0.7f;
            avatar.Impulse = dashing ? ImpulseKind.Dash : ImpulseKind.None;
            return new(0f, 0f, dashing ? -8f * Mathf.Lerp(3.05f, 0.3f, (time - 0.4f) / 0.3f) : -8f);
        }, MostDegrees),
        new("scivolata", 1.8f, (avatar, time) =>
        {
            var sliding = time is >= 0.4f and < 1.2f;
            avatar.Impulse = sliding ? ImpulseKind.Slide : ImpulseKind.None;
            return new(0f, 0f, sliding ? -8f * Mathf.Lerp(1.1f, 0.3f, (time - 0.4f) / 0.8f) : -8f);
        }, MostDegrees),
        new("morto", 2.5f, (avatar, _) =>
        {
            avatar.ShowLife(isDead: true);
            return Vector3.Zero;
        }, 180f, OnFloor: true),
    ];

    private readonly Node _host;
    private readonly Wardrobe _wardrobe;
    private readonly List<string> _failures = [];

    private HairCheck(Node host, Wardrobe wardrobe) => (_host, _wardrobe) = (host, wardrobe);

    public static async Task<List<string>> Run(Node host, Wardrobe wardrobe)
    {
        var check = new HairCheck(host, wardrobe);
        foreach (var deed in Deeds)
        {
            await check.LongHairHangs(deed);
        }

        await check.ItSettlesAtOnce_AndStopsFarAway();
        await check.TheBonesBelongToTheHair();

        return check._failures;
    }

    private static Aabb Box(float x0, float y0, float z0, float x1, float y1, float z1) => new(new Vector3(x0, y0, z0) / Units, new Vector3(x1 - x0, y1 - y0, z1 - z0) / Units);

    private async Task LongHairHangs(Deed deed)
    {
        var movement = ProvisionalParameters.LoadMovement().Value;
        var worn = new List<Worn>();
        foreach (var (hair, strands) in Long)
        {
            var avatar = GameScenes.Instantiate<PlayerAvatar>(AvatarScene);
            _host.AddChild(avatar);
            avatar.Position = new Vector3(worn.Count * 3f, 0f, 0f);
            avatar.Animator.SetSpeeds(movement);
            avatar.Animator.SetProcess(false);
            var body = avatar.GetNode<ModularRig>("Body");
            _wardrobe.Dress(body, Appearances.Starting(_wardrobe.Content) with { Hair = new WearableId(hair) });
            worn.Add(new Worn(hair, avatar, body, strands));
        }

        var camera = new Camera3D { Current = true };
        _host.AddChild(camera);
        for (var time = 0f; time < deed.Seconds; time += Frame)
        {
            foreach (var one in worn)
            {
                one.Avatar.Position += deed.Act(one.Avatar, time) * Frame;
                one.Avatar.Animator._Process(Frame);
                camera.Position = worn[0].Avatar.Position + new Vector3(6f, 1.5f, 8f);
                one.Step(Frame);
                if (deed.OnFloor && time < deed.Seconds - 0.5f)
                {
                    one.Lowest = float.PositiveInfinity; // conta com'è a terra, non mentre cade
                }
            }

            await _host.ToSignal(_host.GetTree(), SceneTree.SignalName.ProcessFrame);
        }

        foreach (var one in worn)
        {
            GD.Print(string.Create(CultureInfo.InvariantCulture,
                $"[test-game] capelli: {one.Hair} {deed.Name}: {one.Inside:0.00} unità nel corpo, staccati di {one.Detached:0.00}, sporgono di {one.Degrees:0}° (media {one.MeanDegrees:0}°), punto più basso {one.Lowest:0.0}"));

            // A terra la testa ci è sopra, e l'attaccatura si alza fino al pavimento.
            var (mostInside, mostDetached) = deed.OnFloor ? (2f, 1.5f) : (MostInside, MostDetached);
            if (one.Inside > mostInside || one.Detached > mostDetached || one.Degrees > deed.MostDegrees || one.Degrees < deed.LeastDegrees || one.Lowest < -MostUnderFloor || one.Frames < deed.Seconds / Frame * 0.9f)
            {
                _failures.Add(string.Create(CultureInfo.InvariantCulture,
                    $"capelli: {one.Hair} {deed.Name}: {one.Inside:0.00} unità nel corpo ({one.Where}; al più {mostInside}), staccati di {one.Detached:0.00} ({mostDetached}), sporgono di {one.Degrees:0.0}° (da {deed.LeastDegrees} a {deed.MostDegrees}), punto più basso {one.Lowest:0.0} (almeno {-MostUnderFloor}), {one.Frames} fotogrammi"));
            }

            one.Avatar.Free();
        }

        camera.Free();
    }

    // Vestito, spostato di colpo, girato o tornato vicino: al primo fotogramma i capelli sono come da fermo. Oltre la distanza delle
    // facce, o dietro la camera, le molle si fermano; e un fotogramma non alloca niente.
    private async Task ItSettlesAtOnce_AndStopsFarAway()
    {
        var camera = new Camera3D { Current = true, Position = new Vector3(0f, 1.5f, 5f) };
        _host.AddChild(camera);
        var body = GameScenes.Instantiate<ModularRig>("res://scenes/visual/base_body.tscn");
        _host.AddChild(body);
        _wardrobe.Dress(body, Appearances.Starting(_wardrobe.Content) with { Hair = new WearableId("hair_two_braids") });
        var skeleton = body.GetNode<Skeleton3D>("Model/Skeleton3D");
        skeleton.ModifierCallbackModeProcess = Skeleton3D.ModifierCallbackModeProcessEnum.Manual;
        if (skeleton.GetNodeOrNull<HairMotion>(HairMotion.NodeName) is not { } motion)
        {
            _failures.Add("capelli: le due trecce non hanno chi le muove");
            camera.Free();
            body.Free();
            return;
        }

        motion.SetProcess(false);
        var tip = skeleton.FindBone("hair_left_4");
        var (rest, seen) = (skeleton.GetBoneGlobalRest(tip).Origin, Vector3.Zero);
        skeleton.SkeletonUpdated += () => seen = skeleton.GetBoneGlobalPose(tip).Origin;

        async Task<float> Moved()
        {
            motion._Process(Frame);
            skeleton.Advance(Frame);
            await _host.ToSignal(_host.GetTree(), SceneTree.SignalName.ProcessFrame);
            return seen.DistanceTo(rest) * Units;
        }

        async Task Expect(string what, bool active, float most)
        {
            var moved = await Moved();
            if (motion.Active != active || moved > most)
            {
                _failures.Add(string.Create(CultureInfo.InvariantCulture, $"capelli: {what} la punta si sposta di {moved:0.00} unità (al più {most}), molle {motion.Active}, attese {active}"));
            }
        }

        await Expect("appena messi,", true, 0.1f);
        body.Position = new Vector3(0f, 0f, 0.1f);
        if (await Moved() < 0.3f)
        {
            _failures.Add("capelli: partendo a sei metri al secondo non restano indietro");
        }

        camera.Position = new Vector3(300f, 21.5f, 5f);
        (body.Position, body.Rotation) = (new Vector3(300f, 20f, 0f), new Vector3(0f, 2f, 0f));
        await Expect("dopo un viaggio,", true, 0.1f);
        await Expect("al fotogramma dopo il viaggio,", true, 0.1f);
        camera.Position = new Vector3(300f, 21.5f, 25f);
        await Expect("a 25 metri", false, 0.1f);
        camera.Position = new Vector3(300f, 21.5f, 5f);
        await Expect("tornati vicino", true, 0.1f);
        camera.Position = new Vector3(300f, 21.5f, -5f);
        await Expect("dietro la camera", false, 0.1f);
        camera.Position = new Vector3(300f, 21.5f, 5f);

        var least = long.MaxValue;
        for (var turn = 0; turn < 5; turn++)
        {
            var before = GC.GetAllocatedBytesForCurrentThread();
            for (var frame = 0; frame < 100; frame++)
            {
                motion._Process(Frame);
            }

            least = Math.Min(least, GC.GetAllocatedBytesForCurrentThread() - before);
        }

        if (least != 0)
        {
            _failures.Add($"capelli: 100 fotogrammi allocano {least} byte");
        }

        camera.Free();
        body.Free();
    }

    // Le ossa arrivano con la capigliatura: chi ha i capelli corti ha solo quelle del corpo, e chi li cambia riusa quelle che ci sono.
    private async Task TheBonesBelongToTheHair()
    {
        var body = GameScenes.Instantiate<ModularRig>("res://scenes/visual/base_body.tscn");
        _host.AddChild(body);
        var skeleton = body.GetNode<Skeleton3D>("Model/Skeleton3D");
        var own = skeleton.GetBoneCount();
        var starting = Appearances.Starting(_wardrobe.Content);
        foreach (var (hair, bones, chains) in new[] { ("hair_short", 0, -1), ("hair_braid", 4, 1), ("hair_ponytail", 4, 1), ("hair_short", 4, 0), ("hair_none", 4, 0), ("hair_two_braids", 12, 2), ("hair_braid", 12, 1) })
        {
            _wardrobe.Dress(body, starting with { Hair = new WearableId(hair) });
            await _host.ToSignal(_host.GetTree(), SceneTree.SignalName.ProcessFrame);
            var found = skeleton.GetNodeOrNull<HairMotion>(HairMotion.NodeName)?.SettingCount ?? -1;
            if (skeleton.GetBoneCount() - own != bones || found != chains)
            {
                _failures.Add($"capelli: con {hair} lo scheletro ha {skeleton.GetBoneCount() - own} ossa in più (attese {bones}) e {found} pezzi che cadono (attesi {chains})");
            }
        }

        // Nel giro del motore, senza farlo avanzare a mano: la posa che si vede resta indietro.
        var (tip, most) = (skeleton.FindBone("hair_back_4"), 0f);
        skeleton.SkeletonUpdated += () => most = Math.Max(most, skeleton.GetBoneGlobalPose(tip).Origin.DistanceTo(skeleton.GetBoneGlobalRest(tip).Origin) * Units);
        var camera = new Camera3D { Current = true, Position = new Vector3(0f, 1.5f, 5f) };
        _host.AddChild(camera);
        for (var frame = 0; frame < 20; frame++)
        {
            body.Position += new Vector3(0f, 0f, -5f * (float)_host.GetProcessDeltaTime());
            await _host.ToSignal(_host.GetTree(), SceneTree.SignalName.ProcessFrame);
        }

        if (most < 0.5f)
        {
            _failures.Add($"capelli: nel gioco la treccia di chi corre si sposta di {most:0.00} unità");
        }

        camera.Free();
        body.Free();
    }

    private sealed record Strand(Vector3 From, Vector3 To, float Width);

    private sealed record Deed(string Name, float Seconds, Func<PlayerAvatar, float, Vector3> Act, float MostDegrees, float LeastDegrees = 0f, bool OnFloor = false);

    // Una pedina con la sua capigliatura, e le misure peggiori viste finora.
    private sealed class Worn
    {
        private readonly int _head;
        private readonly (Vector3 From, Vector3 To, int First, int Last, Transform3D FirstRest, Transform3D LastRest)[] _strands;
        private readonly (Vector3 Point, int Bone)[] _points;
        private readonly (int Bone, Aabb Box)[] _body;
        private float _seconds;

        public Worn(string hair, PlayerAvatar avatar, ModularRig body, Strand[] strands)
        {
            (Hair, Avatar, Skeleton) = (hair, avatar, body.GetNode<Skeleton3D>("Model/Skeleton3D"));
            Skeleton.ModifierCallbackModeProcess = Skeleton3D.ModifierCallbackModeProcessEnum.Manual;
            _head = Skeleton.FindBone("head");
            _body = [.. Body.Select(part => (Skeleton.FindBone(part.Bone), part.Box))];
            var mesh = Wardrobe.Worn(body, Core.Data.Definitions.WearablePart.Hair)!;
            var points = Samples(mesh).ToList();
            _strands = [.. strands.Select(strand =>
            {
                var (from, to) = (strand.From / Units, strand.To / Units);
                var last = points.MinBy(point => point.Point.DistanceSquaredTo(to)).Bone;
                var first = last;
                while (Skeleton.GetBoneParent(first) is var parent && parent != _head && Skeleton.GetBoneName(parent).StartsWith(HairMotion.BonePrefix, StringComparison.Ordinal))
                {
                    first = parent;
                }

                return (from, to, first, last, Skeleton.GetBoneGlobalRest(first).AffineInverse(), Skeleton.GetBoneGlobalRest(last).AffineInverse());
            })];

            // Ciò che pende: dall'attacco in giù, sotto le spalle.
            _points = [.. points.Where(point => point.Point.Y <= 28.6f / Units && strands.Any(strand =>
            {
                var near = Geometry3D.GetClosestPointToSegment(point.Point, strand.From / Units, strand.To / Units) * Units;
                return Mathf.Abs(point.Point.X * Units - near.X) <= strand.Width && Mathf.Abs(point.Point.Z * Units - near.Z) <= 2.2f;
            }))];
            Skeleton.SkeletonUpdated += Measure;
        }

        public string Hair { get; }

        public PlayerAvatar Avatar { get; }

        public Skeleton3D Skeleton { get; }

        public float Inside { get; private set; }

        /// <summary>In che osso entrano di più, e con che punto, a riposo.</summary>
        public string Where { get; private set; } = "";

        public float Detached { get; private set; }

        public float Degrees { get; private set; }

        /// <summary>Il punto più basso di ciò che pende, in unità dal pavimento.</summary>
        public float Lowest { get; set; } = float.PositiveInfinity;

        public float MeanDegrees => _seconds / Math.Max(1, Frames);

        public int Frames { get; private set; }

        public void Step(float seconds)
        {
            var motion = Skeleton.GetNodeOrNull<HairMotion>(HairMotion.NodeName);
            motion?.SetProcess(false);
            motion?._Process(seconds);
            Skeleton.Advance(seconds);
        }

        private void Measure()
        {
            Frames++;
            var head = Skeleton.GetBoneGlobalPose(_head) * Skeleton.GetBoneGlobalRest(_head).AffineInverse();
            var most = 0f;
            foreach (var strand in _strands)
            {
                var anchor = head * strand.From;
                Detached = Math.Max(Detached, (Skeleton.GetBoneGlobalPose(strand.First) * (strand.FirstRest * strand.From)).DistanceTo(anchor) * Units);
                var tip = Skeleton.GetBoneGlobalPose(strand.Last) * (strand.LastRest * strand.To);
                most = Math.Max(most, Mathf.RadToDeg((tip - anchor).AngleTo(strand.To - strand.From)));
            }

            Degrees = Math.Max(Degrees, most);
            _seconds += most;
            foreach (var (point, bone) in _points)
            {
                var at = Skeleton.GetBoneGlobalPose(bone) * (Skeleton.GetBoneGlobalRest(bone).AffineInverse() * point);
                Lowest = Math.Min(Lowest, at.Y * Units);
                foreach (var (part, box) in _body)
                {
                    var inBox = Skeleton.GetBoneGlobalRest(part) * (Skeleton.GetBoneGlobalPose(part).AffineInverse() * at);
                    var (low, high) = (inBox - box.Position, box.End - inBox);
                    var depth = Math.Min(Math.Min(Math.Min(low.X, low.Y), Math.Min(low.Z, high.X)), Math.Min(high.Y, high.Z));
                    if (depth * Units > Inside)
                    {
                        (Inside, Where) = (depth * Units, $"{Skeleton.GetBoneName(part)}, punto {point * Units}");
                    }
                }
            }
        }

        // I vertici della mesh, i punti di mezzo dei lati e i centri dei triangoli, con l'osso che li porta.
        private IEnumerable<(Vector3 Point, int Bone)> Samples(MeshInstance3D mesh)
        {
            for (var surface = 0; surface < mesh.Mesh.GetSurfaceCount(); surface++)
            {
                using var arrays = mesh.Mesh.SurfaceGetArrays(surface);
                var vertices = arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                var (bones, indices) = (arrays[(int)Mesh.ArrayType.Bones].AsInt32Array(), arrays[(int)Mesh.ArrayType.Index].AsInt32Array());
                for (var corner = 0; corner < indices.Length; corner += 3)
                {
                    var (a, b, c) = (vertices[indices[corner]], vertices[indices[corner + 1]], vertices[indices[corner + 2]]);
                    var bone = Skeleton.FindBone(mesh.Skin.GetBindName(bones[indices[corner] * 4]));
                    foreach (var point in new[] { a, b, c, (a + b) / 2f, (b + c) / 2f, (c + a) / 2f, (a + b + c) / 3f })
                    {
                        yield return (point, bone);
                    }
                }
            }
        }
    }
}
