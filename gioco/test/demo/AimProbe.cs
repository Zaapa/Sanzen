using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Levels;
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
        foreach (var (name, x, z) in new[] { ("piazza", 30f, 25f), ("muro alle spalle", 30f, 35.4f), ("bottega", 46f, 9f) })
        {
            play.Player.GlobalPosition = trial.Shown!.Position + new Vector3(x, 1.05f, z);
            foreach (var aims in new[] { false, true, false })
            {
                play.Camera.IsAimingWeapon = aims;
                await Frames(90);
                var body = play.Player.GetNode<Skeleton3D>("Body/Model/Skeleton3D");
                string At(string bone)
                {
                    var seen = play.Camera.UnprojectPosition(body.GlobalTransform * body.GetBoneGlobalPose(body.FindBone(bone)).Origin) / play.Camera.GetViewport().GetVisibleRect().Size;
                    return $"{bone} {seen.X:0.00} {seen.Y:0.00}";
                }

                var point = play.Camera.AimPoint();
                var onScreen = play.Camera.UnprojectPosition(point) / play.Camera.GetViewport().GetVisibleRect().Size;
                GD.Print($"[demo] {name}, mira {aims}: camera {play.Camera.GlobalPosition - play.Player.GlobalPosition}, campo {play.Camera.Fov}, trasparente {play.Camera.BodyTransparency:0.00}, {At("head")}, {At("torso")}, {At("pelvis")}, {At("foot_l")}, punto mirato sullo schermo {onScreen.X:0.00} {onScreen.Y:0.00} a {point.DistanceTo(play.Player.GlobalPosition):0.0} m");
            }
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
