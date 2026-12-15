using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Levels;
using Sanzen.Gameplay;
using Sanzen.World;

namespace Sanzen.Tests;

/// <summary>Prova della camera di mira (SNZ-20).</summary>
public partial class AimProbe : Node
{
    private static readonly (string Bone, Vector3 From, Vector3 To, Vector3 Joint)[] Arms =
    [
        ("forearm_r", new(5f, 18f, -1.5f), new(8f, 24f, 1.5f), new(6.5f, 22f, 0f)), ("hand_r", new(5f, 13f, -1.5f), new(8f, 18f, 1.5f), new(6.5f, 17f, 0f)), ("upper_arm_r", new(5f, 24f, -1.5f), new(8f, 27f, 1.5f), new(6.5f, 25.5f, 0f)),
        ("forearm_l", new(-8f, 18f, -1.5f), new(-5f, 24f, 1.5f), new(-6.5f, 22f, 0f)), ("forearm_l", new(-10f, 17.5f, -3f), new(-7f, 20.5f, 3f), new(-6.5f, 22f, 0f)), ("hand_l", new(-8f, 13f, -1.5f), new(-5f, 18f, 1.5f), new(-6.5f, 17f, 0f)),
    ];

    private static readonly (string Bone, Vector3 Low, Vector3 High, Vector3 Origin)[] Trunk =
    [
        ("torso", new(-3.5f, 19f, -2f), new(3.5f, 22f, 2f), new(0f, 19f, 0f)), ("torso", new(-4.5f, 22f, -3f), new(4.5f, 27f, 2f), new(0f, 19f, 0f)),
        ("torso", new(-4.5f, 24.5f, -5.5f), new(4.5f, 27.5f, 0f), new(0f, 19f, 0f)), ("torso", new(-4.5f, 22f, -5f), new(3.5f, 27f, -3f), new(0f, 19f, 0f)),
        ("head", new(-4f, 28f, -4f), new(4f, 36f, 4f), new(0f, 28f, 0f)), ("pelvis", new(-4.5f, 17f, -2f), new(4.5f, 19f, 2f), new(0f, 17f, 0f)),
    ];

    public override async void _Ready()
    {
        var content = ContentLoader.Load(new GodotContentSource("res://dati")).Value;
        var play = GD.Load<PackedScene>("res://scenes/world/test_play.tscn").Instantiate<TestPlay>();
        play.Levels = LevelLibrary.Load(LevelFiles.ReadAll(), content).Value;
        play.Interactions = GameComposition.Interactions(content);
        AddChild(play);
        await Frames(3);
        var trial = play.GetNode<LevelTrial>("LevelTrial");
        trial.Go("citta");
        await Frames(5);
        var player = play.Player;
        var body = player.GetNode<ModularRig>("Body");
        new Wardrobe(content).Outfits.Wear(body, "archer");
        player.Animator.IsWeaponDrawn = true;
        var bow = new BowAim();
        player.AddChild(bow);
        var skeleton = body.GetNode<Skeleton3D>("Model/Skeleton3D");
        foreach (var (name, x, z, pitch) in new[] { ("piazza", 30f, 25f, 0f), ("in alto", 30f, 25f, -300f), ("in basso", 30f, 25f, 700f), ("cammina avanti", 30f, 25f, -400f), ("cammina a sinistra", 30f, 25f, 0f), ("cammina indietro", 30f, 25f, 0f) })
        {
            foreach (var key in new[] { "move_up", "move_left", "move_down" })
            {
                Input.ActionRelease(key);
            }

            if (name.StartsWith("cammina", System.StringComparison.Ordinal))
            {
                Input.ActionPress(name.EndsWith("avanti", System.StringComparison.Ordinal) ? "move_up" : name.EndsWith("sinistra", System.StringComparison.Ordinal) ? "move_left" : "move_down");
            }

            player.GlobalPosition = trial.Shown!.Position + new Vector3(x, 1.05f, z);
            Input.ParseInputEvent(new InputEventMouseMotion { Relative = new Vector2(0f, pitch), ScreenRelative = new Vector2(0f, pitch) });
            play.Camera.IsAimingWeapon = true;
            await Frames(60);
            bow.IsHeld = true;
            for (var step = 0; step < 5; step++)
            {
                await Frames(step == 0 ? 13 : 12);
                play.Camera.IsAimingWeapon = bow.IsClose;
                var camera = play.Camera;
                var piece = body.Outfit!.Weapons[0].Piece;
                var size = camera.GetViewport().GetVisibleRect().Size;
                string On(string what, Vector3 at) => $"{what} {(camera.IsPositionBehind(at) ? "DIETRO" : $"{camera.UnprojectPosition(at).X / size.X:0.00} {camera.UnprojectPosition(at).Y / size.Y:0.00}")} a {(at - camera.GlobalPosition).Length():0.00}";
                Vector3 Bone(string bone) => skeleton.GlobalTransform * skeleton.GetBoneGlobalPose(skeleton.FindBone(bone)).Origin;
                Vector3 Tip(string side) => skeleton.GlobalTransform * (skeleton.GetBoneGlobalPose(skeleton.FindBone("hand_" + side)) * new Vector3(0f, -0.15625f, 0f));
                var arrow = bow.GetChild<Node3D>(0);
                var deepest = 0f;
                var where = "";
                foreach (var (bone, from, to, joint) in Arms)
                {
                    var pose = skeleton.GetBoneGlobalPose(skeleton.FindBone(bone));
                    for (var n = 0; n < 5 * 9 * 5; n++)
                    {
                        var share = new Vector3(n % 5 / 4f, n / 5 % 9 / 8f, n / 45 / 4f);
                        var at = pose * ((from + ((to - from) * share) - joint) / 16f);
                        foreach (var (part, low, high, origin) in Trunk)
                        {
                            var local = (skeleton.GetBoneGlobalPose(skeleton.FindBone(part)).AffineInverse() * at * 16f) + origin;
                            var inside = Mathf.Min(Mathf.Min(Mathf.Min(local.X - low.X, high.X - local.X), Mathf.Min(local.Y - low.Y, high.Y - local.Y)), Mathf.Min(local.Z - low.Z, high.Z - local.Z));
                            if (inside > deepest)
                            {
                                (deepest, where) = (inside, bone + " in " + part);
                            }
                        }
                    }
                }

                Quaternion Of(string bone) => skeleton.GetBoneGlobalPose(skeleton.FindBone(bone)).Basis.GetRotationQuaternion();
                GD.Print($"[demo] {name} passo {step}: velocità {player.Velocity.Length():0.0}, nel corpo {deepest:0.00} unità {where}, bacino {Mathf.RadToDeg(Of("pelvis").GetEuler().Y):0}, busto {Mathf.RadToDeg(Of("torso").GetEuler().Y):0}, coscia {Mathf.RadToDeg(Of("thigh_l").GetEuler().Y):0}, piede {Mathf.RadToDeg(Of("foot_l").GetEuler().Y):0}");
                if (body.Outfit.Weapons.Count > 0 && body.Outfit.Weapons[0].Piece.FindChild("Skeleton3D", true, false) is Skeleton3D wood && wood.FindBone("flesso_alto_1") is var limb and >= 0)
                {
                    GD.Print($"[demo] {name} passo {step}: flettente {Mathf.RadToDeg(wood.GetBonePoseRotation(limb).GetAngle()):0.0} gradi");
                }

                GD.Print($"[demo] {name} passo {step}: tensione {bow.Charge:0.00}, estratto {body.Outfit.IsDrawn}, inclinazione {camera.LookPitch:0.00}, campo {camera.Fov:0}, {On("testa", Bone("head"))}, {On("busto", Bone("torso"))}, {On("spalla l", Bone("upper_arm_l"))}, {On("mano l", Tip("l"))}, {On("mano r", Tip("r"))}, {On("cima", piece.GlobalTransform * new Vector3(0f, 0.28f, -0.906f))}, {On("fondo", piece.GlobalTransform * new Vector3(0f, 0.24f, 0.688f))}, mano-arco {Tip("l").DistanceTo(piece.GlobalPosition):0.000}, mano-cocca {Tip("r").DistanceTo(arrow.GlobalPosition):0.000}, freccia su mira {Mathf.RadToDeg((-arrow.GlobalBasis.Z).AngleTo(-camera.GlobalBasis.Z)):0.0} gradi, spalle {Mathf.RadToDeg((Bone("upper_arm_l") - Bone("upper_arm_r")).AngleTo(-camera.GlobalBasis.Z)):0} gradi dalla vista");
            }

            var target = play.Camera.AimPoint();
            bow.IsHeld = false;
            await Frames(90);
            var shot = player.GetParent().GetChild<Node3D>(-1);
            GD.Print($"[demo] {name}: tiri {bow.Shots}, punta a {(shot.GlobalPosition - (shot.GlobalBasis.Z * 1.1f)).DistanceTo(target):0.00} m dal punto mirato, posa finita, vicina {play.Camera.WeaponShare:0.00}");
            play.Camera.IsAimingWeapon = false;
            await Frames(40);
        }

        // Il volo: forte e debole, in piano e verso il cielo, fino a che si ferma.
        foreach (var (name, pitch, hold) in new[] { ("forte in piano", -150f, 90), ("debole in piano", 0f, 27), ("forte verso il cielo", -450f, 90), ("debole verso il cielo", 0f, 27) })
        {
            foreach (var key in new[] { "move_up", "move_left", "move_down" })
            {
                Input.ActionRelease(key);
            }

            player.GlobalPosition = trial.Shown!.Position + new Vector3(30f, 1.05f, 25f);
            Input.ParseInputEvent(new InputEventMouseMotion { Relative = new Vector2(0f, pitch), ScreenRelative = new Vector2(0f, pitch) });
            await Frames(30);
            bow.IsHeld = true;
            play.Camera.IsAimingWeapon = true;
            await Frames(hold);
            var (charge, target) = (bow.Charge, play.Camera.AimPoint());
            bow.IsHeld = false;
            await Frames(2);
            var shot = player.GetParent().GetChild<Node3D>(-1);
            var start = shot.GlobalPosition;
            var top = start.Y;
            var seconds = 0f;
            var last = start;
            var way = -shot.GlobalBasis.Z;
            var gone = false;
            for (var step = 0; step < 600 && IsInstanceValid(shot); step++)
            {
                await Frames(1);
                gone = !IsInstanceValid(shot);
                if (gone || (seconds > 0f && shot.GlobalPosition.IsEqualApprox(last)))
                {
                    break;
                }

                way = -shot.GlobalBasis.Z;

                (last, top, seconds) = (shot.GlobalPosition, Mathf.Max(top, shot.GlobalPosition.Y), seconds + (1f / 60f));
            }

            var tip = last + (way * 1.1f);
            GD.Print($"[demo] volo {name}{(gone ? " (sparita)" : "")}: carica {charge:0.00}, inclinazione {play.Camera.LookPitch:0.00}, mirato a {target.DistanceTo(start):0.0} m, sale di {top - start.Y:0.0} m, si ferma dopo {seconds:0.00} s a {new Vector2(tip.X - start.X, tip.Z - start.Z).Length():0.0} m, quota punta {tip.Y - trial.Shown!.Position.Y:0.00}, scarto dal mirino {tip.DistanceTo(target):0.00} m, punta inclinata di {Mathf.RadToDeg(Mathf.Asin(way.Y)):0} gradi");
            play.Camera.IsAimingWeapon = false;
        }

        GameExit.Quit(GetTree(), 0);
    }

    private async Task Frames(int count)
    {
        for (var frame = 0; frame < count; frame++)
        {
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        }
    }
}
