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
using Sanzen.Core.Models;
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
    private const float MostInside = 0.3f;

    // La mezza coda è disegnata appena dentro il petto della camicia già da ferma, e da ferma non si cambia: non deve entrare di più.
    private const float MostInsideHalfUp = 0.36f;

    // Partendo di lato il busto gira di 70° in un decimo di secondo: per qualche fotogramma un dreadlock sfiora la camicia e la manica.
    private const float MostInsideTurning = 0.5f;
    private const float MostDetached = 0.1f;
    private const float MostDegrees = 65f;
    private const float MostDegreesStill = 1f;

    // Correndo restano indietro di almeno tanti gradi; a terra non stanno più sotto di così, in unità (la
    // nuca dei capelli lunghi, che è della testa).
    private const float LeastDegrees = 15f;
    private const float MostUnderFloor = 1.6f;

    // Dove comincia e dove finisce, a riposo, ogni pezzo che cade: le misure del modello.
    private static readonly Dictionary<string, Strand[]> Long = new()
    {
        ["hair_long"] = [new(new(0f, 28.5f, 4.5f), new(0f, 19.5f, 4.5f))],
        ["hair_braid"] = [new(new(0f, 33f, 7f), new(0f, 20.5f, 7f))],
        ["hair_ponytail"] = [new(new(0f, 37f, 8.5f), new(0f, 22.5f, 9f))],
        ["hair_two_braids"] = [new(new(-5f, 33f, 4f), new(-5.7f, 20.3f, 8.6f)), new(new(5f, 33f, 4f), new(5.7f, 20.3f, 8.6f))],
        ["hair_dreadlocks"] =
        [
            new(new(-4f, 29.5f, 4.5f), new(-4.4f, 21.5f, 4.5f)), new(new(-1.5f, 29.5f, 4.5f), new(-1.7f, 18.5f, 4.5f)),
            new(new(1.5f, 29.5f, 4.5f), new(1.8f, 20.5f, 4.5f)), new(new(4f, 29.5f, 4.5f), new(4.5f, 19.5f, 4.5f)),
        ],
        ["hair_half_up"] =
        [
            new(new(-3.5f, 32f, 3f), new(-4.35f, 27.04f, 3.76f)), new(new(-0.5f, 32f, 4f), new(-0.4f, 26.02f, 4.81f)), new(new(3f, 32.5f, 3f), new(3.89f, 27.54f, 3.76f)),
        ],
    };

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
        new("corsa di lato e indietro", 2f, (_, time) => time < 1f ? new(8f, 0f, 0f) : new(0f, 0f, 5f), MostDegrees, MostInside: MostInsideTurning),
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
        new("girandosi di scatto", 2f, (avatar, time) =>
        {
            avatar.Rotation = new Vector3(0f, time < 0.5f ? 0f : time < 1f ? Mathf.Min((time - 0.5f) * 15f, Mathf.Pi) : Mathf.Max(Mathf.Pi - ((time - 1f) * 15f), -Mathf.Pi / 2f), 0f);
            return Vector3.Zero;
        }, MostDegrees),
        new("accovacciato che si gira", 2f, (avatar, time) =>
        {
            avatar.IsLow = true;
            avatar.Rotation = new Vector3(0f, Mathf.Sin(time * 6f) * 1.5f, 0f);
            return Vector3.Zero;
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

        await check.CrouchedInTheGame();
        await check.ItSettlesAtOnce_AndStopsFarAway();
        await check.TheBonesBelongToTheHair();

        return check._failures;
    }

    private static float MostInsideOf(string hair) => hair == "hair_half_up" ? MostInsideHalfUp : MostInside;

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
            worn.Add(new Worn(hair, _wardrobe.Content.Wearables.Get(new WearableId(hair)).Model!, body, strands) { Avatar = avatar });
        }

        var camera = new Camera3D { Current = true };
        _host.AddChild(camera);
        for (var time = 0f; time < deed.Seconds; time += Frame)
        {
            foreach (var one in worn)
            {
                one.Avatar!.Position += deed.Act(one.Avatar, time) * Frame;
                one.Avatar.Animator._Process(Frame);
                camera.Position = worn[0].Avatar!.Position + new Vector3(6f, 1.5f, 8f);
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
            var (mostInside, mostDetached) = deed.OnFloor ? (2f, 1.5f) : (Math.Max(deed.MostInside, MostInsideOf(one.Hair)), MostDetached);
            if (one.Inside > mostInside || one.Detached > mostDetached || one.Degrees > deed.MostDegrees || one.Degrees < deed.LeastDegrees || one.Lowest < -MostUnderFloor || one.Frames < deed.Seconds / Frame * 0.9f)
            {
                _failures.Add(string.Create(CultureInfo.InvariantCulture,
                    $"capelli: {one.Hair} {deed.Name}: {one.Inside:0.00} unità nel corpo e nei vestiti ({one.Where}; al più {mostInside}), staccati di {one.Detached:0.00} ({mostDetached}), sporgono di {one.Degrees:0.0}° (da {deed.LeastDegrees} a {deed.MostDegrees}), punto più basso {one.Lowest:0.0} (almeno {-MostUnderFloor}), {one.Frames} fotogrammi"));
            }

            one.Avatar!.Free();
        }

        camera.Free();
    }

    // Come nella foto della persona: il personaggio di questo PC nella scena di prova, accovacciato, col giro del motore e la sua camera.
    private async Task CrouchedInTheGame()
    {
        foreach (var (hair, strands) in Long)
        {
            var scene = GD.Load<PackedScene>("res://scenes/world/test_play.tscn").Instantiate<Node3D>();
            _host.AddChild(scene);
            var player = scene.GetNode<PlayerController>("Player");
            var body = player.GetNode<ModularRig>("Body");
            _wardrobe.Dress(body, Appearances.Starting(_wardrobe.Content) with { Hair = new WearableId(hair) });
            var one = new Worn(hair, _wardrobe.Content.Wearables.Get(new WearableId(hair)).Model!, body, strands);
            await _host.ToSignal(_host.GetTree().CreateTimer(0.5), SceneTreeTimer.SignalName.Timeout);
            _host.GetViewport().GuiReleaseFocus(); // il menu è aperto dietro, e terrebbe i comandi
            _host.GetViewport().PushInput(new InputEventAction { Action = "crouch", Pressed = true });
            _host.GetViewport().PushInput(new InputEventAction { Action = "crouch", Pressed = false });
            await _host.ToSignal(_host.GetTree().CreateTimer(1.2), SceneTreeTimer.SignalName.Timeout);
            GD.Print(string.Create(CultureInfo.InvariantCulture, $"[test-game] capelli: {hair} in partita: {one.Inside:0.00} unità nel corpo, staccati di {one.Detached:0.00}, sporgono di {one.Degrees:0}° (media {one.MeanDegrees:0}°), punto più basso {one.Lowest:0.0} ({one.Where}; basso {player.Animator.Motion?.LowWeight}, molle {one.Skeleton.GetNodeOrNull<HairMotion>(HairMotion.NodeName)?.Active})"));
            if (one.Inside > MostInsideOf(hair) || player.Animator.Motion?.LowWeight < 0.99f)
            {
                _failures.Add(string.Create(CultureInfo.InvariantCulture, $"capelli: {hair} accovacciato in partita: {one.Inside:0.00} unità ({one.Where}; al più {MostInsideOf(hair)}), basso {player.Animator.Motion?.LowWeight}"));
            }

            scene.Free();
        }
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
        var (rest, seen, isSeen) = (skeleton.GetBoneGlobalRest(tip).Origin, Vector3.Zero, false);
        skeleton.SkeletonUpdated += () => (seen, isSeen) = (skeleton.GetBoneGlobalPose(tip).Origin, true);

        async Task<float> Moved()
        {
            isSeen = false;
            motion._Process(Frame);
            skeleton.Advance(Frame);
            for (var wait = 0; wait < 5 && !isSeen; wait++)
            {
                await _host.ToSignal(_host.GetTree(), SceneTree.SignalName.ProcessFrame); // la posa arriva a fine fotogramma, o a quello dopo
            }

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
        body.Position = new Vector3(0f, 0f, -0.1f);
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

    private sealed record Strand(Vector3 From, Vector3 To);

    private sealed record Deed(string Name, float Seconds, Func<PlayerAvatar, float, Vector3> Act, float MostDegrees, float LeastDegrees = 0f, bool OnFloor = false, float MostInside = HairCheck.MostInside);

    // Una pedina con la sua capigliatura, e le misure peggiori viste finora. Contro il corpo e tutti i vestiti insieme, blocco per blocco:
    // i capelli stanno sopra al più largo, qualunque cosa si porti. Di una ciocca si guardano i blocchi interi, non le ossa.
    private sealed class Worn
    {
        private static readonly string[] Surfaces =
        [
            "base", "abito_sopra_camicia", "abito_sopra_tunica", "abito_sopra_gilet", "abito_sotto_pantaloni", "abito_sotto_corti", "abito_sotto_gonnellino",
        ];

        private readonly int _head;
        private readonly (Vector3 From, Vector3 To, int First, int Last, Transform3D FirstRest, Transform3D LastRest)[] _strands;
        private readonly (int Bone, string Name, Vector3[] Points, Vector3 Middle, float Reach)[] _blocks;
        private readonly (int Bone, string Name, Transform3D ToBox, Vector3 Half)[] _body;
        private float _seconds;

        public Worn(string hair, string model, ModularRig body, Strand[] strands)
        {
            (Hair, Skeleton) = (hair, body.GetNode<Skeleton3D>("Model/Skeleton3D"));
            _head = Skeleton.FindBone("head");
            _body = [.. Surfaces.SelectMany(name => Blocks(name).Where(block => Skeleton.GetBoneName(block.Bone) != "head").Select(block => (block.Bone, $"{block.Name} di {name}", block.Place.AffineInverse(), block.Half)))];
            var blocks = Blocks(model).Where(block => Skeleton.GetBoneName(block.Bone).StartsWith(HairMotion.BonePrefix, StringComparison.Ordinal)).ToList();
            _blocks = [.. blocks.Select(block => (block.Bone, block.Name, Skin(block.Half).Select(point => block.Place * point).ToArray(), block.Place.Origin, block.Half.Length()))];
            _strands = [.. strands.Select(strand =>
            {
                var (from, to) = (strand.From / Units, strand.To / Units);
                var tips = Enumerable.Range(0, Skeleton.GetBoneCount()).Where(bone => Skeleton.GetBoneName(bone).StartsWith(HairMotion.BonePrefix, StringComparison.Ordinal));
                var last = Skeleton.GetBoneParent(tips.MinBy(bone => Skeleton.GetBoneGlobalRest(bone).Origin.DistanceSquaredTo(to)));
                var first = last;
                while (Skeleton.GetBoneParent(first) is var parent && parent != _head)
                {
                    first = parent;
                }

                return (from, to, first, last, Skeleton.GetBoneGlobalRest(first).AffineInverse(), Skeleton.GetBoneGlobalRest(last).AffineInverse());
            })];
            Skeleton.SkeletonUpdated += Measure;
        }

        public string Hair { get; }

        public PlayerAvatar? Avatar { get; init; }

        public Skeleton3D Skeleton { get; }

        public float Inside { get; private set; }

        /// <summary>Quale blocco entra di più, e in quale.</summary>
        public string Where { get; private set; } = "";

        public float Detached { get; private set; }

        public float Degrees { get; private set; }

        /// <summary>Il punto più basso di ciò che pende, in unità dal pavimento.</summary>
        public float Lowest { get; set; } = float.PositiveInfinity;

        public float MeanDegrees => _seconds / Math.Max(1, Frames);

        public int Frames { get; private set; }

        public void Step(float seconds)
        {
            Skeleton.ModifierCallbackModeProcess = Skeleton3D.ModifierCallbackModeProcessEnum.Manual;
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
            foreach (var (bone, name, points, middle, reach) in _blocks)
            {
                var pose = Skeleton.GetBoneGlobalPose(bone);
                foreach (var point in points)
                {
                    Lowest = Math.Min(Lowest, (pose * point).Y * Units);
                }

                foreach (var (part, surface, toBox, half) in _body)
                {
                    var inBox = toBox * Skeleton.GetBoneGlobalPose(part).AffineInverse() * pose;
                    if ((inBox * middle).Length() > half.Length() + reach)
                    {
                        continue; // troppo lontani per toccarsi
                    }

                    foreach (var point in points)
                    {
                        var room = half - (inBox * point).Abs();
                        var depth = Math.Min(room.X, Math.Min(room.Y, room.Z)) * Units;
                        if (depth > Inside)
                        {
                            (Inside, Where) = (depth, $"{name} in {surface}");
                        }
                    }
                }
            }
        }

        // I blocchi di un modello: l'osso, dove stanno rispetto all'osso e metà della loro misura, in metri del modello.
        private List<(int Bone, string Name, Transform3D Place, Vector3 Half)> Blocks(string name)
        {
            var model = BlockModelReader.Read($"{name}.bbmodel", FileAccess.GetFileAsString($"res://asset/modelli/{name}.bbmodel")).Value;

            // Un giunto si piega a metà: la parte in alto segue l'osso di sopra.
            var cubes = model.Cubes.SelectMany(cube => cube.Name.StartsWith("giunto_", StringComparison.Ordinal)
                ? new[] { cube with { From = cube.From with { Y = (cube.From.Y + cube.To.Y) / 2f }, Bone = model.Bones[cube.Bone].Parent }, cube with { To = cube.To with { Y = (cube.From.Y + cube.To.Y) / 2f } } }
                : [cube]);
            return [.. cubes.Select(cube =>
            {
                var bone = Skeleton.FindBone(model.Bones[cube.Bone].Name);
                var turn = ModelPoses.RotationOf(cube.Rotation);
                var (origin, middle) = (ToGodot(cube.Origin), ToGodot((cube.From + cube.To) / 2f));
                var basis = new Basis(new Quaternion(turn.X, turn.Y, turn.Z, turn.W));
                var place = new Transform3D(basis, (origin + (basis * (middle - origin))) / Units);
                return (bone, cube.Name, Skeleton.GetBoneGlobalRest(bone).AffineInverse() * place, ToGodot(cube.To - cube.From) / 2f / Units);
            })];
        }

        // I punti della superficie di un blocco, ogni mezza unità al più.
        private static IEnumerable<Vector3> Skin(Vector3 half)
        {
            var steps = (half * Units * 4f).Ceil();
            for (var x = 0; x <= steps.X; x++)
            {
                for (var y = 0; y <= steps.Y; y++)
                {
                    for (var z = 0; z <= steps.Z; z++)
                    {
                        if (x == 0 || y == 0 || z == 0 || x == steps.X || y == steps.Y || z == steps.Z)
                        {
                            yield return ((new Vector3(x, y, z) / steps * 2f) - Vector3.One) * half;
                        }
                    }
                }
            }
        }

        private static Vector3 ToGodot(System.Numerics.Vector3 value) => new(value.X, value.Y, value.Z);
    }
}
