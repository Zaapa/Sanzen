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
        foreach (var (name, x, z, pitch) in new[] { ("piazza", 30f, 25f, 0f), ("in alto", 30f, 25f, -300f), ("in basso", 30f, 25f, 700f), ("bottega", 46f, 9f, -400f) })
        {
            player.GlobalPosition = trial.Shown!.Position + new Vector3(x, 1.05f, z);
            Input.ParseInputEvent(new InputEventMouseMotion { Relative = new Vector2(0f, pitch), ScreenRelative = new Vector2(0f, pitch) });
            play.Camera.IsAimingWeapon = true;
            await Frames(60);
            bow.IsHeld = true;
            for (var step = 0; step < 3; step++)
            {
                await Frames(step == 0 ? 14 : 45);
                play.Camera.IsAimingWeapon = bow.IsClose;
                var camera = play.Camera;
                var piece = body.Outfit!.Weapons[0].Piece;
                var size = camera.GetViewport().GetVisibleRect().Size;
                string On(string what, Vector3 at) => $"{what} {(camera.IsPositionBehind(at) ? "DIETRO" : $"{camera.UnprojectPosition(at).X / size.X:0.00} {camera.UnprojectPosition(at).Y / size.Y:0.00}")} a {(at - camera.GlobalPosition).Length():0.00}";
                Vector3 Bone(string bone) => skeleton.GlobalTransform * skeleton.GetBoneGlobalPose(skeleton.FindBone(bone)).Origin;
                Vector3 Tip(string side) => skeleton.GlobalTransform * (skeleton.GetBoneGlobalPose(skeleton.FindBone("hand_" + side)) * new Vector3(0f, -0.15625f, 0f));
                var arrow = bow.GetChild<Node3D>(0);
                GD.Print($"[demo] {name} passo {step}: tensione {bow.Charge:0.00}, estratto {body.Outfit.IsDrawn}, inclinazione {camera.LookPitch:0.00}, campo {camera.Fov:0}, {On("testa", Bone("head"))}, {On("busto", Bone("torso"))}, {On("spalla l", Bone("upper_arm_l"))}, {On("mano l", Tip("l"))}, {On("mano r", Tip("r"))}, {On("cima", piece.GlobalTransform * new Vector3(0f, 0.28f, -0.906f))}, {On("fondo", piece.GlobalTransform * new Vector3(0f, 0.24f, 0.688f))}, mano-arco {Tip("l").DistanceTo(piece.GlobalPosition):0.000}, mano-cocca {Tip("r").DistanceTo(arrow.GlobalPosition):0.000}, freccia su mira {Mathf.RadToDeg((-arrow.GlobalBasis.Z).AngleTo(-camera.GlobalBasis.Z)):0.0} gradi, spalle {Mathf.RadToDeg((Bone("upper_arm_l") - Bone("upper_arm_r")).AngleTo(-camera.GlobalBasis.Z)):0} gradi dalla vista");
            }

            var target = play.Camera.AimPoint();
            bow.IsHeld = false;
            await Frames(90);
            var shot = player.GetParent().GetChild<Node3D>(-1);
            GD.Print($"[demo] {name}: tiri {bow.Shots}, punta a {(shot.GlobalPosition - (shot.GlobalBasis.Z * 0.8f)).DistanceTo(target):0.00} m dal punto mirato, posa finita, vicina {play.Camera.WeaponShare:0.00}");
            play.Camera.IsAimingWeapon = false;
            await Frames(40);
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
