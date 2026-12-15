using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Levels;
using Sanzen.World;

namespace Sanzen.Tests;

/// <summary>
/// La prima persona dentro gli edifici (SNZ-161), nella città vera. Il flag nasce spento, e spento dentro la bottega dell'erborista si resta in terza persona. Acceso:
/// in piazza terza persona, dentro prima, col corpo visibile; correndo e scattando testa, busto e spalle non passano davanti agli occhi; uscendo, e spegnendolo da
/// dentro, tutto torna com'era.
/// </summary>
public static class FirstPersonCheck
{
    private static readonly Vector3 Square = new(30f, 1.05f, 12f);
    private static readonly Vector3 Shop = new(46f, 1.05f, 14f);
    private static readonly string[] Upper = ["head", "torso", "upper_arm_l", "upper_arm_r"];

    public static async Task<List<string>> Run(Node host, PackedScene testPlayScene)
    {
        var failures = new List<string>();
        var content = ContentLoader.Load(new GodotContentSource("res://dati")).Value;
        var play = testPlayScene.Instantiate<TestPlay>();
        play.DebugCommandsOverride = true;
        play.Levels = LevelLibrary.Load(LevelFiles.ReadAll(), content).Value;
        play.Interactions = GameComposition.Interactions(content);
        host.AddChild(play);
        await Frames(host, 3);
        try
        {
            var trial = play.GetNode<LevelTrial>("LevelTrial");
            trial.Go("citta");
            await Frames(host, 3);
            var (camera, player) = (play.Camera, play.Player);
            var skeleton = player.GetNode<Skeleton3D>("Body/Model/Skeleton3D");
            var head = skeleton.FindBone("head");
            var usualFov = camera.Fov;
            camera.HasBuildings = true;

            async Task GoTo(Vector3 place)
            {
                Release();
                player.GlobalPosition = trial.Shown!.Position + place;
                await Frames(host, 90);
            }

            void Third(string where)
            {
                if (camera.IsIndoors || camera.IsFirstPerson || !Mathf.IsEqualApprox(camera.Fov, usualFov) || camera.DistanceFromHead < 1f || !skeleton.GetBonePoseScale(head).IsEqualApprox(Vector3.One))
                {
                    failures.Add($"prima persona, {where}: non è la terza persona di sempre (dentro {camera.IsIndoors}, campo {camera.Fov}, a {camera.DistanceFromHead:0.00} m dalla testa, testa {skeleton.GetBonePoseScale(head)})");
                }
            }

            if (!camera.FirstPersonIndoors)
            {
                failures.Add("prima persona: il flag non nasce acceso");
            }

            camera.FirstPersonIndoors = false;
            await GoTo(Shop);
            Third("flag spento, in bottega");

            camera.FirstPersonIndoors = true;
            await GoTo(Square);
            Third("flag acceso, in piazza");
            await GoTo(Shop);
            if (!camera.IsFirstPerson || camera.BodyTransparency > 0f || !player.GetNode<Node3D>("Body").Visible)
            {
                failures.Add($"prima persona, in bottega: prima persona {camera.IsFirstPerson}, corpo trasparente {camera.BodyTransparency}");
            }

            foreach (var bone in Upper)
            {
                if (skeleton.FindBone(bone) < 0)
                {
                    failures.Add($"prima persona: il corpo non ha l'osso {bone}, e il controllo non varrebbe");
                }
            }

            foreach (var (name, way, isDash) in new[] { ("corsa", "move_up", false), ("scatto", "move_up", true), ("scatto indietro", "move_down", true) })
            {
                await GoTo(Shop);
                Input.ActionPress(way);
                if (isDash)
                {
                    await Frames(host, 2);
                }
                else
                {
                    Input.ActionPress("run");
                }

                var start = player.GlobalPosition;
                if (isDash)
                {
                    Input.ActionPress("dash");
                }

                // Finché si va: lo scatto dura 18 passi.
                for (var frame = 0; frame < 24; frame++)
                {
                    await Frames(host, 1);
                    foreach (var bone in Upper)
                    {
                        var at = camera.GlobalTransform.AffineInverse() * (skeleton.GlobalTransform * skeleton.GetBoneGlobalPose(skeleton.FindBone(bone)).Origin);
                        if (-at.Z > 0.05f)
                        {
                            failures.Add($"prima persona, {name}: {bone} sta {-at.Z:0.00} m davanti agli occhi, al passo {frame}");
                            break;
                        }
                    }
                }

                if (player.GlobalPosition.DistanceTo(start) < 1f)
                {
                    failures.Add($"prima persona, {name}: il personaggio si è mosso solo di {player.GlobalPosition.DistanceTo(start):0.00} m");
                }
            }

            await GoTo(Square);
            Third("uscendo");
            await GoTo(Shop);
            camera.FirstPersonIndoors = false;
            await Frames(host, 60);
            Third("spegnendola da dentro");
        }
        finally
        {
            Release();
            host.RemoveChild(play);
            play.Free();
        }

        return failures;
    }

    private static void Release()
    {
        foreach (var action in new[] { "move_up", "move_down", "run", "dash" })
        {
            Input.ActionRelease(action);
        }
    }

    private static async Task Frames(Node host, int count)
    {
        for (var frame = 0; frame < count; frame++)
        {
            await host.ToSignal(host.GetTree(), SceneTree.SignalName.PhysicsFrame);
        }
    }
}
