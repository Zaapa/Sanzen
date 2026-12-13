using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using Sanzen.Core.Rules.Characters;
using Sanzen.Gameplay;
using Sanzen.World;
using CoreVector2 = System.Numerics.Vector2;

namespace Sanzen.Tests;

/// <summary>
/// Livello 2 di T-004, con input simulato sulla scena di prova del movimento (quella che il menu apre
/// con «Nuova partita», T-007): le azioni della InputMap hanno
/// tasto e controller, il personaggio si muove alla velocità del parametro rispetto a dove guarda la camera, un
/// muro lo ferma, la camera lo segue (T-067: il resto in <see cref="CameraCheck"/>), e il dispositivo attivo cambia con l'uso e col collegamento del controller.
/// </summary>
public static class MovementCheck
{
    private const int PhysicsFramesPerSecond = 60;

    private static readonly string[] MoveActions = ["move_left", "move_right", "move_up", "move_down"];
    private static readonly string[] AimActions = ["aim_left", "aim_right", "aim_up", "aim_down"];

    public static async Task<List<string>> Run(Node host, PackedScene playScene)
    {
        var failures = new List<string>();
        failures.AddRange(InputMapHasBothDevices());

        var main = playScene.Instantiate<Node3D>();
        host.AddChild(main);
        var tree = host.GetTree();
        await host.ToSignal(tree, SceneTree.SignalName.PhysicsFrame);

        var player = main.GetNodeOrNull<PlayerController>("Player");
        var camera = main.GetNodeOrNull<ThirdPersonCamera>("ThirdPersonCamera");
        if (player?.Parameters is null || camera is null)
        {
            failures.Add("la scena di prova non ha Player con i parametri e ThirdPersonCamera");
        }
        else
        {
            failures.AddRange(await MovesAtTheParameterSpeedAndTheCameraFollows(host, player, camera));
            failures.AddRange(await AWallStopsIt(host, player));
            failures.AddRange(await TheActiveDeviceFollowsUse(host, player));
        }

        host.RemoveChild(main);
        main.Free();
        return failures;
    }

    private static IEnumerable<string> InputMapHasBothDevices()
    {
        foreach (var action in MoveActions)
        {
            if (!HasEvent<InputEventKey>(action) || !HasEvent<InputEventJoypadMotion>(action))
            {
                yield return $"l'azione {action} non ha sia un tasto sia una levetta del controller";
            }
        }

        foreach (var action in AimActions)
        {
            if (!HasEvent<InputEventJoypadMotion>(action))
            {
                yield return $"l'azione {action} non ha la levetta destra del controller";
            }
        }
    }

    private static bool HasEvent<T>(string action)
        where T : InputEvent
    {
        if (!InputMap.HasAction(action))
        {
            return false;
        }

        foreach (var inputEvent in InputMap.ActionGetEvents(action))
        {
            if (inputEvent is T)
            {
                return true;
            }
        }

        return false;
    }

    private static async Task<List<string>> MovesAtTheParameterSpeedAndTheCameraFollows(Node host, PlayerController player, ThirdPersonCamera camera)
    {
        var failures = new List<string>();
        TestFloor.Add(player.GetParent(), new Vector3(100f, 0f, 100f));
        player.GlobalPosition = new Vector3(100f, 0f, 100f);
        camera.SetLook(0.7f, 0f);
        await PhysicsFrames(host, 1);
        var start = player.GlobalPosition;

        Input.ActionPress("move_right");
        await PhysicsFrames(host, PhysicsFramesPerSecond / 2);
        Input.ActionRelease("move_right");
        await PhysicsFrames(host, 3);
        await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
        await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);

        var travelled = Flat(player.GlobalPosition - start);
        var expected = Movement.ScreenToWorld(new CoreVector2(1f, 0f), camera.LookYaw) * player.Parameters!.MoveSpeed * 0.5f;
        if ((travelled - new Vector2(expected.X, expected.Y)).Length() > 0.2f)
        {
            failures.Add($"con «destra» per mezzo secondo il personaggio si e' spostato di {travelled}, atteso circa {expected}");
        }

        var cameraOffset = camera.GlobalPosition - player.GlobalPosition;
        var expectedOffset = (Vector3.Up * camera.Height) + (camera.GlobalBasis.X * camera.ShoulderOffset) + (camera.GlobalBasis.Z * camera.Distance);
        if ((cameraOffset - expectedOffset).Length() > 0.01f)
        {
            failures.Add($"la camera non segue il personaggio: scarto {cameraOffset}, atteso {expectedOffset}");
        }

        return failures;
    }

    private static async Task<List<string>> AWallStopsIt(Node host, PlayerController player)
    {
        var failures = new List<string>();
        var start = new Vector3(-100f, 0f, -100f);
        TestFloor.Add(player.GetParent(), start);
        player.GlobalPosition = start;

        // Un muro davanti, a 2 metri dal centro del personaggio, perpendicolare a «su» sullo schermo.
        var camera = player.GetViewport().GetCamera3D();
        var up = Movement.ScreenToWorld(new CoreVector2(0f, -1f), camera.GlobalRotation.Y);
        var direction = new Vector3(up.X, 0f, up.Y);
        var wall = new StaticBody3D
        {
            Rotation = new Vector3(0f, Facing.YawOf(up, 0f), 0f),
        };
        wall.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(6f, 2f, 0.5f) } });
        player.GetParent().AddChild(wall);
        wall.GlobalPosition = start + (direction * 2.25f) + new Vector3(0f, 1f, 0f);
        await PhysicsFrames(host, 1);

        Input.ActionPress("move_up");
        await PhysicsFrames(host, PhysicsFramesPerSecond);
        Input.ActionRelease("move_up");

        var along = (player.GlobalPosition - start).Dot(direction);
        if (along >= 2f)
        {
            failures.Add($"il personaggio ha attraversato il muro: avanzato di {along:0.00} m, il muro era a 2 m");
        }
        else if (along < 1f)
        {
            failures.Add($"verso il muro il personaggio e' avanzato solo di {along:0.00} m");
        }

        wall.GetParent().RemoveChild(wall);
        wall.Free();
        return failures;
    }

    private static async Task<List<string>> TheActiveDeviceFollowsUse(Node host, PlayerController player)
    {
        var failures = new List<string>();
        var tree = host.GetTree();

        Input.ParseInputEvent(new InputEventJoypadMotion { Device = 0, Axis = JoyAxis.LeftX, AxisValue = 1f });
        await host.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        await host.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        if (player.Devices.Active != ControlDevice.Gamepad)
        {
            failures.Add("spingendo la levetta del controller il dispositivo attivo non diventa il controller");
        }

        Input.ParseInputEvent(new InputEventJoypadMotion { Device = 0, Axis = JoyAxis.LeftX, AxisValue = 0f });
        Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = Key.W, Pressed = true });
        Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = Key.W, Pressed = false });
        await host.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        await host.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        if (player.Devices.Active != ControlDevice.KeyboardMouse)
        {
            failures.Add("premendo un tasto il dispositivo attivo non torna tastiera e mouse");
        }

        Input.Singleton.EmitSignal(Input.SignalName.JoyConnectionChanged, 0, true);
        if (player.Devices.Active != ControlDevice.Gamepad)
        {
            failures.Add("collegando un controller il dispositivo attivo non diventa il controller");
        }

        if (Input.GetConnectedJoypads().Count == 0)
        {
            Input.Singleton.EmitSignal(Input.SignalName.JoyConnectionChanged, 0, false);
            if (player.Devices.Active != ControlDevice.KeyboardMouse)
            {
                failures.Add("scollegando il controller i comandi non tornano a tastiera e mouse");
            }
        }
        else
        {
            GD.Print("[test-game] un controller vero e' collegato: salto la prova dello scollegamento simulato");
        }

        return failures;
    }

    private static async Task PhysicsFrames(Node host, int count)
    {
        for (var i = 0; i < count; i++)
        {
            await host.ToSignal(host.GetTree(), SceneTree.SignalName.PhysicsFrame);
        }
    }

    private static Vector2 Flat(Vector3 vector) => new(vector.X, vector.Z);
}
