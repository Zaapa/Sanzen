using Godot;
using Sanzen.Core.Rules.Characters;
using Sanzen.World;
using CoreVector2 = System.Numerics.Vector2;

namespace Sanzen.Gameplay;

/// <summary>
/// Il personaggio del giocatore locale (T-004). Nodo sottile: legge le azioni della InputMap
/// (tastiera e mouse o controller), chiede a <see cref="Movement"/> di Sanzen.Core la velocità e
/// lascia alla fisica di Godot muri e ostacoli (<see cref="CharacterBody3D.MoveAndSlide"/>). Si cammina
/// rispetto a dove guarda il giocatore e il corpo guarda sempre di là, verso il mirino: lo dice la camera
/// (<see cref="ThirdPersonCamera"/>, T-067). Movimento e vista valgono da tutti e due i dispositivi; quello
/// attivo lo decide <see cref="ControlDeviceTracker"/>. Mentre una schermata ha il focus (l'inventario,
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

    // Si chiedono a ogni passo: ogni GetNode con un testo fa un NodePath, che .NET deve finalizzare (ARCHITETTURA §9.2).
    private CharacterAnimator? _animator;
    private PlayerCombat? _combat;

    /// <summary>I parametri del movimento; se mancano si leggono dal file provvisorio (<see cref="ProvisionalParameters"/>).</summary>
    public MovementParameters? Parameters { get; set; }

    /// <summary>Il dispositivo attivo del giocatore locale.</summary>
    public ControlDeviceTracker Devices { get; } = new();

    /// <summary>Chi anima il corpo (SNZ-88).</summary>
    public CharacterAnimator Animator => _animator ??= GetNode<CharacterAnimator>(CharacterAnimator.NodeName);

    /// <summary>Vero a vita zero: non cammina, non si gira e non mira (<see cref="PlayerCombat.IsDead"/>).</summary>
    public bool IsDead => Combat.IsDead;

    /// <summary>Il combattimento del personaggio.</summary>
    public PlayerCombat Combat => _combat ??= GetNode<PlayerCombat>("PlayerCombat");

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
        if (Parameters is null || GetViewport().GetCamera3D() is not ThirdPersonCamera camera)
        {
            return;
        }

        // Una schermata col focus (l'inventario aperto, T-016) tiene i comandi: il personaggio sta fermo, ma
        // il gioco continua (nessuna pausa), e il personaggio resta nel mondo per gli altri.
        // Da morto uguale: il corpo resta dov'è caduto e com'è girato, per tutti.
        if (IsDead || (GetViewport().GuiGetFocusOwner() is { } focus && focus.IsVisibleInTree()))
        {
            Velocity = Vector3.Zero;
            return;
        }

        var move = ToCore(Input.GetVector(MoveLeft, MoveRight, MoveUp, MoveDown));
        var velocity = Movement.Velocity(move, camera.LookYaw, Parameters.MoveSpeed);
        Velocity = new Vector3(velocity.X, 0f, velocity.Y);
        MoveAndSlide();
        Rotation = new Vector3(0f, camera.BodyYaw(Rotation.Y, delta), 0f);
    }

    /// <summary>
    /// Si colpisce ora: il corpo si gira subito verso la mira, ma non nella vista frontale. Restituisce la direzione, o
    /// <c>null</c> se adesso non si colpisce.
    /// </summary>
    public AimDirection? FaceAim()
    {
        if (GetViewport().GetCamera3D() is not ThirdPersonCamera camera || camera.TakeAim(GlobalPosition) is not { } aim)
        {
            return null;
        }

        if (camera.HasCrosshair)
        {
            Rotation = new Vector3(0f, aim.Yaw, 0f);
        }

        return aim;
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
