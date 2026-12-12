using Godot;
using Sanzen.Core.Rules.Characters;
using CoreVector2 = System.Numerics.Vector2;

namespace Sanzen.Gameplay;

/// <summary>
/// Il personaggio del giocatore locale (T-004). Nodo sottile: legge le azioni della InputMap
/// (tastiera e mouse o controller), chiede a <see cref="Movement"/> e <see cref="Facing"/> di
/// Sanzen.Core la velocità e lo sguardo, e lascia alla fisica di Godot muri e ostacoli
/// (<see cref="CharacterBody3D.MoveAndSlide"/>). Il dispositivo attivo lo decide
/// <see cref="ControlDeviceTracker"/>: i movimenti valgono da tutti e due, lo sguardo segue il
/// mouse o la levetta destra a seconda di quale è attivo. Mentre una schermata ha il focus (l'inventario,
/// T-016) il personaggio non risponde al movimento.
/// </summary>
public partial class PlayerController : CharacterBody3D
{
    private static readonly StringName MoveLeft = "move_left";
    private static readonly StringName MoveRight = "move_right";
    private static readonly StringName MoveUp = "move_up";
    private static readonly StringName MoveDown = "move_down";
    private static readonly StringName AimLeft = "aim_left";
    private static readonly StringName AimRight = "aim_right";
    private static readonly StringName AimUp = "aim_up";
    private static readonly StringName AimDown = "aim_down";
    private static readonly StringName[] StickActions =
        [MoveLeft, MoveRight, MoveUp, MoveDown, AimLeft, AimRight, AimUp, AimDown];

    /// <summary>I parametri del movimento; se mancano si leggono dal file provvisorio (<see cref="ProvisionalParameters"/>).</summary>
    public MovementParameters? Parameters { get; set; }

    /// <summary>Il dispositivo attivo del giocatore locale.</summary>
    public ControlDeviceTracker Devices { get; } = new();

    public override void _Ready()
    {
        if (Parameters is null)
        {
            var loaded = ProvisionalParameters.LoadMovement();
            if (!loaded.IsSuccess)
            {
                foreach (var error in loaded.Errors)
                {
                    GD.PushError($"[Sanzen] errore nei parametri: {error}");
                }

                SetPhysicsProcess(false);
                return;
            }

            Parameters = loaded.Value;
        }

        Input.JoyConnectionChanged += OnJoyConnectionChanged;
    }

    public override void _ExitTree() => Input.JoyConnectionChanged -= OnJoyConnectionChanged;

    public override void _Input(InputEvent @event)
    {
        switch (@event)
        {
            case InputEventKey or InputEventMouseButton or InputEventMouseMotion:
                Devices.KeyboardMouseUsed();
                break;
            case InputEventJoypadButton { Pressed: true }:
                Devices.GamepadUsed();
                break;
            case InputEventJoypadMotion motion when IsStickPushed(motion):
                Devices.GamepadUsed();
                break;
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        var camera = GetViewport().GetCamera3D();
        if (Parameters is null || camera is null)
        {
            return;
        }

        // Una schermata col focus (l'inventario aperto, T-016) tiene i comandi: il personaggio sta fermo, ma
        // il gioco continua (nessuna pausa), e il personaggio resta nel mondo per gli altri.
        if (GetViewport().GuiGetFocusOwner() is { } focus && focus.IsVisibleInTree())
        {
            Velocity = Vector3.Zero;
            return;
        }

        var cameraYaw = camera.GlobalRotation.Y;
        var move = ToCore(Input.GetVector(MoveLeft, MoveRight, MoveUp, MoveDown));
        var velocity = Movement.Velocity(move, cameraYaw, Parameters.MoveSpeed);
        Velocity = new Vector3(velocity.X, 0f, velocity.Y);
        MoveAndSlide();

        var yaw = Devices.Active == ControlDevice.Gamepad
            ? Facing.ForGamepad(ToCore(Input.GetVector(AimLeft, AimRight, AimUp, AimDown)), move, cameraYaw, Rotation.Y)
            : FacingTowardsPointer(camera);
        Rotation = new Vector3(0f, yaw, 0f);
    }

    private float FacingTowardsPointer(Camera3D camera)
    {
        var pointer = GetViewport().GetMousePosition();
        var ground = new Plane(Vector3.Up, GlobalPosition.Y);
        if (ground.IntersectsRay(camera.ProjectRayOrigin(pointer), camera.ProjectRayNormal(pointer)) is not { } hit)
        {
            return Rotation.Y;
        }

        return Facing.TowardsPoint(new CoreVector2(GlobalPosition.X, GlobalPosition.Z), new CoreVector2(hit.X, hit.Z), Rotation.Y);
    }

    private void OnJoyConnectionChanged(long device, bool connected)
    {
        if (connected)
        {
            Devices.GamepadConnected();
        }
        else
        {
            Devices.GamepadDisconnected(Input.GetConnectedJoypads().Count);
        }
    }

    private static bool IsStickPushed(InputEventJoypadMotion motion)
    {
        foreach (var action in StickActions)
        {
            if (motion.IsActionPressed(action))
            {
                return true;
            }
        }

        return false;
    }

    private static CoreVector2 ToCore(Vector2 vector) => new(vector.X, vector.Y);
}
