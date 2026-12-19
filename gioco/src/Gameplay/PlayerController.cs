using System;
using Godot;
using Sanzen.Core.Common;
using Sanzen.Core.Rules.Characters;
using Sanzen.Core.Rules.Combat;
using Sanzen.World;
using CoreVector2 = System.Numerics.Vector2;

namespace Sanzen.Gameplay;

/// <summary>
/// Il personaggio del giocatore locale (T-004). Nodo sottile: legge le azioni della InputMap
/// (tastiera e mouse o controller), chiede a <see cref="Movement"/> di Sanzen.Core la velocità e
/// lascia alla fisica di Godot muri e ostacoli (<see cref="CharacterBody3D.MoveAndSlide"/>). Si cammina
/// rispetto a dove guarda il giocatore e il corpo guarda sempre di là, verso il mirino: lo dice la camera
/// (<see cref="ThirdPersonCamera"/>, T-067). Movimento e vista valgono da tutti e due i dispositivi; quello
/// attivo lo decide <see cref="ControlDeviceTracker"/>. Cammina sui pavimenti e sulle rampe delle scale, e da un bordo
/// cade (SNZ-110). Tenendo <c>run</c> si corre (SNZ-111): quando e quanto lo dice <see cref="Pace"/>.
/// Premendo <c>crouch</c> ci si accovaccia e ci si rialza (SNZ-112): lo dice <see cref="Posture"/>, e qui si abbassano le capsule; di corsa
/// invece si scivola (SNZ-119): lo dicono <see cref="Slide"/> e <see cref="Impulse"/>, che dà direzione e velocità finché dura. Premendo
/// <c>dash</c> si scatta dove ci si sta muovendo, anche in volo (SNZ-113, <see cref="Core.Rules.Characters.Dash"/>). Premendo
/// <c>jump</c> si salta (SNZ-118): quando si può, quanto si sale e dove si va in aria lo dice <see cref="Core.Rules.Characters.Jump"/>. Mentre
/// una schermata ha il focus (l'inventario, T-016) il personaggio non risponde al movimento. Il balzo del protettore (SNZ-300, <see cref="Leap"/>)
/// porta il corpo ad arco fino al punto d'arrivo, coi tempi e l'arco che dice <see cref="GuardianLeap.Velocity"/>: in volo non si fa nient'altro, e un
/// muro lo ferma dove tocca.
/// </summary>
public partial class PlayerController : CharacterBody3D
{
    private static readonly StringName MoveLeft = "move_left";
    private static readonly StringName MoveRight = "move_right";
    private static readonly StringName MoveUp = "move_up";
    private static readonly StringName MoveDown = "move_down";
    // DEMO (SNZ-20): quanto del passo resta a chi mira con l'arco.

    private static readonly StringName Run = "run";
    private static readonly StringName Crouch = "crouch";
    private static readonly StringName JumpAction = "jump";
    private static readonly StringName DashAction = "dash";
    private static readonly StringName MapAction = "map_toggle";
    private static readonly StringName AimLeft = "aim_left";
    private static readonly StringName AimRight = "aim_right";
    private static readonly StringName AimUp = "aim_up";
    private static readonly StringName AimDown = "aim_down";
    private static readonly StringName[] StickActions =
        [MoveLeft, MoveRight, MoveUp, MoveDown, AimLeft, AimRight, AimUp, AimDown];

    // Ciò che regge chi cammina: i pavimenti stanno solo nello strato della camera (ARCHITETTURA §7.3).
    private const uint GroundMask = ThirdPersonCamera.BodiesLayer | ThirdPersonCamera.CameraLayer;

    // Ciò che ferma il corpo quando non è in piano: anche ciò che sta, senza vedersi, sopra i muri e i mobili alti (SNZ-118).
    private const uint SolidMask = GroundMask | LevelPlace.GuardsLayer;

    // E quando è in piano: il pavimento no, se no i suoi spigoli si sentono.
    private const uint WallMask = SolidMask & ~ThirdPersonCamera.CameraLayer;

    // Un pavimento è in piano se la sua normale è in su almeno così; ci si sta sopra se è entro LevelError dai piedi; e un
    // passo in piano non solleva più di LevelRise.
    private const float LevelNormal = 0.9999f;
    private const float LevelError = 0.02f;
    private const float LevelRise = 0.002f;
    private const float LevelReach = 0.4f;
    private const float SnapLift = 0.02f;

    // Se il motore sul piano fa meno di questa parte del passo, o cadendo di quest'altra, ma più in là il corpo ci sta, è il motore che non sa
    // uscirne (SNZ-118): il passo lo si fa a mano. Un passo più corto di così, in metri, non si guarda.
    private const float LeastShare = 0.1f;
    private const float LeastFallShare = 0.95f;
    private const float LeastStep = 0.002f;

    // Un passo più lungo di così (uno scatto) il motore lo fa d'un colpo, e può girare intorno a uno spigolo che il passo, in linea retta, taglia: l'ospite
    // guarda la corda fra due stati, e lì in mezzo il corpo non ci sta. Perciò anche a metà strada il corpo deve starci.
    private const float ChordStep = 0.2f;

    // Scorrendo si guarda avanti fin qui, e di lato a passi di tanto, per tante volte: oltre, contro un muro si striscerebbe.
    private const float SlipLook = 0.15f;
    private const int SlipTurns = 4;
    private const float SlipTurn = Mathf.Pi / 12f;

    private readonly Pace _pace = new();
    private readonly Posture _posture = new();
    private readonly Impulse _impulse = new();
    private readonly Slide _slide;
    private readonly Dash _dash;
    private readonly MapHold _map = new();
    private readonly Jump _jump = new();

    // Si chiedono a ogni passo: ogni GetNode con un testo fa un NodePath, che .NET deve finalizzare (ARCHITETTURA §9.2).
    private CharacterAnimator? _animator;
    private PlayerCombat? _combat;
    private RayCast3D _floor = null!;
    private Headroom _headroom = null!;
    private BodySpace _space = null!;
    private LowerableCapsule _capsule = null!;
    private Hurtbox _hurtbox = null!;
    private bool _wasLevel;
    private bool _isOnGround;
    private float _drop;

    // Il balzo in corso (SNZ-300): da dove, verso dove, quanto dura, quanto sale e da quanto vola.
    private bool _isLeaping;
    private System.Numerics.Vector3 _leapFrom;
    private System.Numerics.Vector3 _leapTo;
    private double _leapSeconds;
    private double _leapArc;
    private double _leapElapsed;
    private double _leapLift;

    // Se in un passo del balzo il corpo fa meno di questa parte della strada, un muro l'ha fermato: atterra lì.
    private const float LeapStopShare = 0.3f;

    public PlayerController()
    {
        _slide = new Slide(_posture, _impulse);
        _dash = new Dash(_posture, _impulse, _slide);
    }

    /// <summary>
    /// Dove va a mettersi da sé, a passo, chi rianima un compagno KO (SNZ-203), e dove guarda: lo mette chi segue la rianimazione, e
    /// <c>null</c> lo lascia. Premendo una direzione comanda chi gioca.
    /// </summary>
    public (Vector3 At, Vector3 Facing)? KneelAt { get; set; }

    /// <summary>
    /// Durante il lavoro a mano alla Fucina (SNZ-276) il corpo lo mette il minigioco, postazione per postazione: dove sta e dove guarda, a ogni
    /// passo. Non cammina, non cade e non sbatte: scivola fra le postazioni come lo porta chi lo guida. <c>null</c> fuori dal lavoro.
    /// </summary>
    public (Vector3 At, float Yaw)? WorkPose { get; set; }

    /// <summary>A che parte dell'andatura si cammina mirando con un'arma da tiro (<c>combat.aimingPace</c>, SNZ-20): lo dice chi combatte.</summary>
    public float AimingPace { get; set; } = 1f;

    /// <summary>I parametri del movimento; se mancano si leggono dal file provvisorio (<see cref="ProvisionalParameters"/>).</summary>
    public MovementParameters? Parameters { get; set; }

    /// <summary>Il dispositivo attivo del giocatore locale.</summary>
    public ControlDeviceTracker Devices { get; } = new();

    /// <summary>Chi anima il corpo (SNZ-88).</summary>
    public CharacterAnimator Animator => _animator ??= GetNode<CharacterAnimator>(CharacterAnimator.NodeName);

    /// <summary>Vero a vita zero: non cammina, non si gira e non mira (<see cref="PlayerCombat.IsDead"/>).</summary>
    public bool IsDead => Combat.IsDead;

    /// <summary>Vero da KO (SNZ-203, <see cref="PlayerCombat.IsDown"/>): striscia piano, e non salta, non scatta, non scivola e non si accovaccia.</summary>
    public bool IsDown => Combat.IsDown;

    /// <summary>Vero se è accovacciato (SNZ-112): il corpo che urta e quello che si colpisce sono più bassi, qui e per l'ospite.</summary>
    public bool IsLow => _posture.IsLow;

    /// <summary>Lo slancio in corso (SNZ-119), che si manda all'ospite e agli altri con la posizione.</summary>
    public ImpulseKind Impulse => _impulse.Kind;

    /// <summary>Vero se è per aria, saltando o cadendo (SNZ-118): si manda all'ospite e agli altri con la posizione.</summary>
    public bool IsAirborne => _jump.IsAirborne;

    /// <summary>Quanti salti ha fatto, da 0 a 255 e poi da capo.</summary>
    public byte Jumps => _jump.Count;

    /// <summary>Il combattimento del personaggio.</summary>
    public PlayerCombat Combat => _combat ??= GetNode<PlayerCombat>("PlayerCombat");

    public override void _EnterTree()
    {
        _floor = new RayCast3D { Enabled = false, TopLevel = true, CollisionMask = GroundMask };
        AddChild(_floor, false, InternalMode.Back);
        _headroom = new Headroom();
        AddChild(_headroom, false, InternalMode.Back);
        _space = new BodySpace();
        AddChild(_space, false, InternalMode.Back);
    }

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

        _capsule = new LowerableCapsule(GetNode<CollisionShape3D>("Collision"));
        _hurtbox = GetNode<Hurtbox>("Hurtbox");
        _headroom.Prepare(Parameters, _capsule.Radius, this);
        _space.Prepare(SolidMask, this);
        FloorMaxAngle = Mathf.DegToRad(Parameters.MaxSlopeDegrees);
        Animator.SetSpeeds(Parameters);

        Input.JoyConnectionChanged += OnJoyConnectionChanged;
    }

    public override void _ExitTree()
    {
        Input.JoyConnectionChanged -= OnJoyConnectionChanged;
        _floor.Free();
        _headroom.Free();
        _space.Free();
    }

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

    // Dopo l'interfaccia: un pulsante del controller premuto su un menu non fa accovacciare, e Spazio o A, che lì scelgono, non
    // fanno saltare.
    public override void _UnhandledInput(InputEvent @event)
    {
        if (TakeMoveInput(@event))
        {
            GetViewport().SetInputAsHandled();
        }
    }

    /// <summary>
    /// Accovacciarsi, saltare e scattare da <paramref name="event"/>; vero se l'ha usato. Lo chiama anche una schermata che lascia camminare
    /// (<see cref="IWalkableScreen"/>) per un tasto che lì sceglierebbe (Spazio salta, non preme la cella).
    /// </summary>
    public bool TakeMoveInput(InputEvent @event)
    {
        ArgumentNullException.ThrowIfNull(@event);

        // Con l'inventario aperto i pulsanti del controller sono dell'interfaccia (A prende, B annulla): non saltano né scattano.
        if (@event is InputEventJoypadButton && GetViewport().GuiGetFocusOwner() is { } focus && focus.IsVisibleInTree())
        {
            return false;
        }

        if (@event.IsActionPressed(MapAction) && !IsStill)
        {
            ToggleMap();
            return true;
        }

        // Con la mappa in mano si cammina e basta (SNZ-243).
        if (_map.IsOpen && (@event.IsActionPressed(JumpAction) || @event.IsActionPressed(DashAction)))
        {
            return true;
        }

        if (@event.IsActionPressed(Crouch) && !IsStill)
        {
            if (!_jump.IsJumping && !_dash.IsDashing)
            {
                _slide.Press(IsRunning);
            }

            return true;
        }

        if (_isLeaping && (@event.IsActionPressed(JumpAction) || @event.IsActionPressed(DashAction) || @event.IsActionPressed(Crouch)))
        {
            return true; // in volo nel balzo non si salta, non si scatta e non ci si abbassa (SNZ-300)
        }

        if (Parameters is not null && @event.IsActionPressed(JumpAction) && !IsStill)
        {
            _jump.Press(Parameters);
            return true;
        }

        if (@event.IsActionPressed(DashAction) && !IsStill)
        {
            AskDash();
            return true;
        }

        return false;
    }

    /// <summary>Vero mentre scatta (SNZ-113).</summary>
    public bool IsDashing => _dash.IsDashing;

    /// <summary>
    /// Vero se tiene in mano la pergamena con la mappa del dungeon (SNZ-243, <see cref="MapHold"/>): si cammina al passo della mappa e non si
    /// corre, salta, scatta né colpisce; la camera passa agli occhi (<see cref="ThirdPersonCamera.HoldsMap"/>).
    /// </summary>
    public bool ReadsMap => _map.IsOpen;

    /// <summary>Se qui c'è una mappa da estrarre: lo dice chi la mostra (un piano del dungeon). Senza, il tasto della mappa non fa niente.</summary>
    public Func<bool>? MapHere { get; set; }

    /// <summary>La pergamena è stata estratta o riposta.</summary>
    public event Action<bool>? MapToggled;

    /// <summary>Il tasto della mappa (<c>map_toggle</c>): la estrae dove c'è, vivi e in piedi, o la ripone. Lo usa anche la prova del motore.</summary>
    public void ToggleMap()
    {
        if (_map.Toggle(CanHoldMap))
        {
            MapToggled?.Invoke(_map.IsOpen);
        }
    }

    private bool CanHoldMap => !IsDead && !IsDown && MapHere?.Invoke() == true;

    /// <summary>Scatta appena può, verso dove si sta muovendo o in avanti (SNZ-113): il comando, e le abilità che useranno lo stesso movimento.</summary>
    public void AskDash()
    {
        if (Parameters is not null && _map.AllowsActions && !_isLeaping)
        {
            _dash.Press(Parameters);
        }
    }

    private static readonly CoreVector2 Ahead = new(0f, -1f);

    // Di corsa davvero, coi piedi a terra: un colpo partito in questo stesso passo l'ha già tolto.
    private bool IsRunning => _pace.IsRunning && _isOnGround && !_jump.IsJumping;

    // Una schermata col focus tiene i comandi: il personaggio sta fermo, ma il gioco continua (nessuna pausa), e il personaggio resta nel
    // mondo per gli altri. L'inventario no (SNZ-81, IWalkableScreen): con lui aperto si cammina.
    // Da morto uguale: il corpo resta dov'è caduto e com'è girato, per tutti.
    private bool IsStill => IsDead || (GetViewport().GuiGetFocusOwner() is { } focus && focus.IsVisibleInTree() && !LetsWalk(focus));

    // Senza allocazioni: si sale fra i genitori del controllo col focus.
    private static bool LetsWalk(Node focus)
    {
        for (Node? node = focus; node is not null; node = node.GetParent())
        {
            if (node is IWalkableScreen)
            {
                return true;
            }
        }

        return false;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (Parameters is null || GetViewport().GetCamera3D() is not ThirdPersonCamera camera)
        {
            return;
        }

        if (_isLeaping)
        {
            FlyLeap((float)delta);
            return;
        }

        // Chi sta fermo ma è per aria cade lo stesso.
        var isStill = IsStill;
        var move = isStill ? CoreVector2.Zero : ToCore(Input.GetVector(MoveLeft, MoveRight, MoveUp, MoveDown));
        if (_map.IsOpen && _map.Keep(CanHoldMap)) // si guarda solo con la mappa in mano: a ogni passo non costa niente
        {
            MapToggled?.Invoke(false);
        }

        camera.HoldsMap = _map.IsOpen;
        Animator.IsHoldingMap = _map.IsOpen;
        Animator.IsDrinking = Combat.IsDrinking; // SNZ-383: la fialetta alla bocca
        if (WorkPose is { } work)
        {
            (GlobalPosition, Rotation, Velocity) = (work.At, new Vector3(0f, work.Yaw, 0f), Vector3.Zero);
            Animator.IsAirborne = false;
            return;
        }

        var holdsRun = Input.IsActionPressed(Run) && !camera.IsAimingWeapon && !Combat.IsGuarding && !Combat.IsPulsing && !IsDown && _map.AllowsActions; // con lo scudo alzato non si corre (SNZ-190), girando nel turbine (SNZ-299), da KO nemmeno, con la mappa in mano neanche
        var holdsCrouch = !isStill && !IsDown && Input.IsActionPressed(Crouch);
        var way = Movement.Velocity(move, camera.LookYaw, 1f);
        var seconds = (float)delta;
        var jumps = Stand(move, holdsRun, holdsCrouch, way, Parameters, seconds, out var leap);
        var isImpulse = _impulse.Kind != ImpulseKind.None;
        var isDash = _dash.IsDashing;
        if (jumps)
        {
            _jump.Start(leap ?? Movement.Velocity(move, camera.LookYaw, _pace.Step(move, holdsRun, Parameters, seconds)), Parameters);
            Animator.PlayJump();
        }

        var (isJump, isHeld) = (_jump.IsJumping, _jump.IsHeld);
        var velocity = isImpulse ? _impulse.Way * _impulse.Step(Parameters, seconds)
            : isJump ? _jump.Steer(Movement.Velocity(move, camera.LookYaw, 1f), Parameters, seconds)
            : Movement.Velocity(move, camera.LookYaw, _pace.Step(move, holdsRun, Parameters, seconds, IsLow, _map.IsOpen) * (camera.IsAimingWeapon ? AimingPace : 1f) * Combat.PaceShare);
        var kneels = KneelAt is { } kneel && move == CoreVector2.Zero && !isImpulse && !isJump && !IsDown;
        if (kneels)
        {
            velocity = Approach(KneelAt!.Value.At, Parameters.MoveSpeed, seconds);
        }

        var from = Position;
        _drop = 0f;
        if (isHeld)
        {
            FlyLevel(velocity, seconds);
        }
        else if (isJump)
        {
            Fly(velocity, _jump.Rise(Parameters, seconds), seconds);
        }
        else
        {
            Walk(velocity, Parameters, seconds);
        }

        _space.SetHeight(Parameters, IsLow);
        StayOut(from, seconds);
        Fall(from, _drop, seconds);
        GetOut(from, new Vector3(velocity.X, 0f, velocity.Y) * seconds);
        if (!IsLow && !_headroom.IsClear(GlobalPosition))
        {
            // Premendo contro il bordo di un ostacolo basso il motore ci fa scivolare sotto: in piedi lì non si va, e si resta
            // dov'era prima del passo, ma chi cade cade, e chi salta (SNZ-118) sale se lì c'è posto, se no resterebbe appeso. Se il
            // posto non c'è nemmeno così ci si abbassa ora: parte questo stato. Chi scivola (SNZ-119) è basso, e lì sotto ci passa.
            var height = Position.Y;
            Position = new Vector3(from.X, height, from.Z);
            if (!isJump || !_headroom.IsClear(GlobalPosition))
            {
                Position = new Vector3(from.X, Mathf.Min(from.Y, height), from.Z);
            }

            Stand(move, holdsRun, holdsCrouch, way, Parameters, seconds, out _);
        }

        var moved = new CoreVector2(Position.X - from.X, Position.Z - from.Z);
        _isOnGround = _wasLevel || (isJump ? TouchesFloorRising(Position.Y - from.Y) : IsOnFloor());
        _impulse.Moved(moved.Length(), _isOnGround, seconds);
        _jump.Moved(moved, (Position.Y - from.Y) / seconds, _isOnGround, seconds);
        if (isHeld && !_dash.IsDashing)
        {
            _jump.Release(_impulse.Way, _impulse.Speed);
        }

        Animator.IsAirborne = _jump.IsAirborne;
        if (isJump)
        {
            // Chi tocca terra ha ancora la velocità che aveva in aria, e da lì cammina o corre.
            _pace.Follow(Mathf.Max(_jump.Across.Length(), Parameters.MoveSpeed), Parameters, seconds);
        }
        else if (isImpulse)
        {
            // Un dash che un muro ha fermato a metà non lascia la sua velocità a chi cammina.
            _pace.Follow(isDash && !_dash.IsDashing ? Mathf.Min(_impulse.Speed, Parameters.MoveSpeed) : _impulse.Speed, Parameters, seconds);
        }
        else
        {
            _pace.Moved(moved, camera.LookYaw, Parameters);
        }

        if (kneels)
        {
            var facing = KneelAt!.Value.Facing - Position;
            Rotation = new Vector3(0f, Mathf.Atan2(-facing.X, -facing.Z), 0f);
        }
        else if (!isStill)
        {
            Rotation = new Vector3(0f, camera.BodyYaw(Rotation.Y, delta), 0f);
        }
    }

    // Saltando, in cima al salto, strisciando contro un muro il motore a volte dice «a terra» senza nessun pavimento fra i contatti: chi sale e non
    // ha sotto di sé niente su cui posarsi non è atterrato, e se lo si crede si salta ancora per aria, e l'ospite lo respinge.
    private bool TouchesFloorRising(float rose)
    {
        if (!IsOnFloor() || rose <= LeastStep)
        {
            return IsOnFloor();
        }

        var least = Mathf.Cos(FloorMaxAngle);
        for (var contact = 0; contact < GetSlideCollisionCount(); contact++)
        {
            if (GetSlideCollision(contact).GetNormal().Y >= least)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Vero mentre vola nel balzo del protettore (SNZ-300): non si manda la posizione all'ospite finché non atterra.</summary>
    public bool IsLeaping => _isLeaping;

    /// <summary>
    /// Il balzo del protettore (SNZ-300): resta dov'è per <paramref name="liftSeconds"/> secondi, finché il gesto si stacca da terra (SNZ-374), poi
    /// da lì fino a <paramref name="to"/>, in <paramref name="flightSeconds"/> secondi, con l'arco alto <paramref name="arcHeight"/> metri: l'arrivo
    /// cade quando il gesto tocca terra. Lo slancio, il salto e la scivolata che c'erano finiscono. Da morti e da KO no.
    /// </summary>
    public void Leap(Vector3 to, double liftSeconds, double flightSeconds, double arcHeight)
    {
        if (IsDead || IsDown || !(flightSeconds > 0))
        {
            return;
        }

        _impulse.Stop();
        _jump.Stop();
        _slide.Forget();
        _dash.Forget();
        (_isLeaping, _leapFrom, _leapTo, _leapSeconds, _leapArc, _leapElapsed, _leapLift) = (true, ToCore(GlobalPosition), ToCore(to), flightSeconds, arcHeight, 0, Math.Max(0, liftSeconds));
        (Animator.IsSliding, Animator.IsDashing) = (false, false);
        Velocity = Vector3.Zero;
        if (_leapLift <= 0)
        {
            TakeOff();
        }
    }

    // Un passo del balzo: prima di staccarsi si resta lì; poi la velocità a metà del passo, il volo, e l'arrivo alla fine del tempo o contro un muro.
    private void FlyLeap(float seconds)
    {
        if (IsDead || IsDown)
        {
            EndLeap();
            return;
        }

        if (_leapLift > 0)
        {
            _leapLift -= seconds;
            Velocity = Vector3.Zero;
            if (_leapLift <= 1e-6)
            {
                TakeOff();
            }

            return;
        }

        var from = Position;
        var velocity = GuardianLeap.Velocity(_leapFrom, _leapTo, _leapSeconds, _leapArc, _leapElapsed + (seconds / 2f));
        var across = new CoreVector2(velocity.X, velocity.Z);
        Fly(across, velocity.Y, seconds);
        StayOut(from, seconds);
        _leapElapsed += seconds;
        if (across.LengthSquared() > 1e-6f)
        {
            Rotation = new Vector3(0f, Mathf.Atan2(-across.X, -across.Y), 0f);
        }

        var (asked, moved) = (across.Length() * seconds, ((Position - from) with { Y = 0f }).Length());
        if (_leapElapsed >= _leapSeconds - 1e-6 || (asked > LeastStep && moved < asked * LeapStopShare))
        {
            EndLeap();
        }
    }

    // Si stacca da terra: il volo parte da dove si è adesso.
    private void TakeOff()
    {
        (_leapLift, _leapFrom) = (0, ToCore(GlobalPosition));
        Animator.IsAirborne = true;
    }

    private void EndLeap()
    {
        (_isLeaping, _leapLift) = (false, 0);
        Velocity = Velocity with { X = 0f, Z = 0f };
        Animator.IsAirborne = _jump.IsAirborne;
    }

    // Verso il punto, al più a passo, senza passarlo.
    private CoreVector2 Approach(Vector3 at, float speed, float seconds)
    {
        var way = new CoreVector2(at.X - Position.X, at.Z - Position.Z);
        var distance = way.Length();
        return distance < LeastStep ? CoreVector2.Zero : way / distance * Mathf.Min(speed, distance / seconds);
    }

    // In piedi o accovacciato, e le capsule di conseguenza. Da morto il corpo resta com'è caduto. Vero se adesso si salta: prima ci si
    // rialza, se c'è posto, e la scivolata finisce e dà la sua velocità (leap).
    private bool Stand(CoreVector2 move, bool holdsRun, bool holdsCrouch, CoreVector2 way, MovementParameters parameters, float seconds, out CoreVector2? leap)
    {
        leap = null;
        if (IsDead)
        {
            _jump.Stop();
            _slide.Forget();
            _dash.Forget();
            _posture.Forget();
            _isOnGround = false;
            (Animator.IsSliding, Animator.IsDashing) = (false, false);
            return false;
        }

        if (IsDown)
        {
            // Da KO si striscia: niente salti, scatti, scivolate né accovacciati, ma i piedi restano a terra.
            _jump.Stop();
            _slide.Forget();
            _dash.Forget();
            _posture.Forget();
            Animator.IsLow = false;
            (Animator.IsSliding, Animator.IsDashing) = (false, false);
            return false;
        }

        var fits = IsLow ? _headroom.CanRise(GlobalPosition) : _headroom.IsClear(GlobalPosition);
        var (lands, isAirborne) = (_dash.Lands(_isOnGround), _jump.IsAirborne);
        var jumps = _jump.IsDue(parameters, isLateAllowed: !_dash.IsSpent) && fits && !_dash.IsDashing;
        if (jumps)
        {
            leap = _slide.Leap(parameters);
            _posture.Rise();
        }

        var wouldRun = Movement.GaitOf(move, holdsRun, isStriking: false, parameters) == Gait.Run;
        var dashWay = way == CoreVector2.Zero && GetViewport().GetCamera3D() is ThirdPersonCamera camera ? Movement.Velocity(Ahead, camera.LookYaw, 1f) : way;
        var dashes = _dash.Step(dashWay, !jumps && fits, isAirborne, parameters, seconds);
        if ((dashes && !isAirborne) || lands)
        {
            _pace.Tire(_impulse.Left + parameters.Dash.WalkSeconds); // in volo no: il fiato manca da quando si atterra
        }

        if (dashes)
        {
            if (isAirborne)
            {
                _jump.Hold(parameters);
            }

            Combat.Combatant?.Dodge(parameters.Dash.DodgeSeconds); // conta solo per chi decide: su un client lo dice l'ospite
        }

        _slide.Step(holdsCrouch, IsRunning && wouldRun, way, _pace.Speed, parameters);
        _posture.Step(holdsRun, wouldRun, fits, _slide.IsSliding);
        var drop = parameters.StandHeight - parameters.HeightOf(IsLow);
        _capsule.Lower(drop);
        _hurtbox.Lower(drop);
        Animator.IsLow = IsLow;
        (Animator.IsSliding, Animator.IsDashing) = (_slide.IsSliding, _dash.IsDashing);
        return jumps;
    }

    // Saltando non ci si attacca a nessun pavimento: il motore dice dove ci si posa, e che cosa ferma la testa.
    private void Fly(CoreVector2 velocity, float rise, float seconds)
    {
        (_wasLevel, FloorSnapLength) = (false, 0f);
        MoveOffLevel(new Vector3(velocity.X, rise, velocity.Y), seconds);
    }

    // Scattando in volo la quota resta quella. Il motore, di striscio contro uno spigolo inclinato, farebbe salire: lì ci si ferma. Se
    // invece ci si posa, lo scatto continua a terra. Il passo si fa in due metà: intero, qualche spigolo il motore non lo vede, e ci si entra.
    private void FlyLevel(CoreVector2 velocity, float seconds)
    {
        var from = Position;
        Fly(velocity / 2f, 0f, seconds);
        if (!IsOnFloor())
        {
            Fly(velocity / 2f, 0f, seconds);
        }

        MoveAndCollide(Vector3.Zero); // come in Walk: dallo spigolo in cui il motore è entrato senza accorgersene si esce subito
        if (Position.Y > from.Y + LevelRise && !IsOnFloor())
        {
            Position = from;
            MoveAndCollide(new Vector3(velocity.X, 0f, velocity.Y) * seconds);
        }
    }

    private void MoveOffLevel(Vector3 velocity, float seconds)
    {
        (Velocity, _drop) = (velocity, velocity.Y * seconds);
        MoveAndSlide();
    }

    // Ogni tanto, contro uno spigolo, il motore non vede l'urto ed entra nella pietra con tutto il passo, e con quello di un dash non ne esce
    // più (SNZ-113): il passo finisce dove il corpo ci sta ancora. Chi c'è già dentro ne esce, non più in fretta di chi cammina.
    private void StayOut(Vector3 from, float seconds)
    {
        var (horizontal, toward) = (new Vector3(Position.X - from.X, 0f, Position.Z - from.Z).Length(), Position);
        if (!_space.Fits(toward) || (horizontal > ChordStep && !_space.Fits(Halfway(from, toward))))
        {
            Position = _space.Out(from, toward, Parameters!.MoveSpeed * seconds);
        }
    }

    // Il punto a metà del passo, all'altezza del più alto dei due estremi: la corda in 3D scendendo da uno spigolo o salendo un gradino passa dentro il
    // solido, e un passo lecito (uno scatto giù da una rampa) ne uscirebbe troncato. Contro lo spigolo di un pilastro, in piano, non cambia niente.
    private static Vector3 Halfway(Vector3 from, Vector3 toward) => from.Lerp(toward, 0.5f) with { Y = Mathf.Max(from.Y, toward.Y) };

    // Per aria, in un angolo largo quanto il corpo, il motore a volte lo tiene appeso (SNZ-118): se sotto c'è posto si cade lo stesso, e si
    // continua ad accelerare. Fino al pavimento, che il corpo più stretto di BodySpace toccherebbe tardi.
    private void Fall(Vector3 from, float drop, float seconds)
    {
        if (drop >= 0f || IsOnFloor() || Position.Y - from.Y <= drop * LeastFallShare)
        {
            return;
        }

        Look(Position, -drop);
        var to = Position with { Y = _floor.IsColliding() ? Mathf.Max(_floor.GetCollisionPoint().Y, from.Y + drop) : from.Y + drop };
        if (to.Y < Position.Y && _space.FitsAlong(Position, to))
        {
            (Position, Velocity) = (to, Velocity with { Y = drop / seconds });
        }
    }

    // E negli angoli larghi quanto il corpo il motore a volte non lo muove più, da nessuna parte (SNZ-118): se dove si vuole andare, o un poco di
    // lato, ci si sta, ci si va, scorrendo come lungo un muro. Contro un muro no: lì non ci si sta, e di lato nemmeno fino a SlipTurns. E contro uno
    // spigolo solo nemmeno: lì il motore si ferma apposta, e chi preme resta fermo come prima.
    private void GetOut(Vector3 from, Vector3 wanted)
    {
        var (asked, moved) = (wanted.Length(), ((Position - from) with { Y = 0f }).Length());
        if (asked <= LeastStep || moved >= asked * LeastShare)
        {
            return;
        }

        var start = new Vector3(from.X, Position.Y, from.Z);

        // Un corpo che ne tocca un altro a meno del margine di sicurezza del motore, per esempio sul bordo di un ostacolo basso, per il motore non si
        // muove più, nemmeno via da lì: se senza margine il passo è libero (allontanarsi, o strisciare) lo si fa a mano.
        if (!TestMove(new Transform3D(GlobalTransform.Basis, start), wanted, null, 0f) && _space.Fits(start + wanted))
        {
            Position = start + wanted;
            return;
        }

        for (var turn = 0; turn <= SlipTurns * 2; turn++)
        {
            var angle = (turn + 1) / 2 * (turn % 2 == 0 ? SlipTurn : -SlipTurn);
            var way = wanted.Rotated(Vector3.Up, angle) * Mathf.Cos(angle);
            if (_space.FitsWell(start + way) && _space.FitsAlong(start, start + (way * Mathf.Max(1f, SlipLook / asked))))
            {
                Position = _space.IsBetween(start) ? start + way : Position;
                return;
            }
        }
    }

    // Sul piano ci si muove come prima delle scale: solo in orizzontale, coi muri del modo fluttuante. Il modo a terra,
    // contro un muro o uno spigolo, si comporta in un altro modo: serve sulle rampe, sui bordi e per aria.
    private void Walk(CoreVector2 velocity, MovementParameters parameters, float seconds)
    {
        var across = new Vector3(velocity.X, 0f, velocity.Y);
        if (LevelFloor() is { } level)
        {
            var from = Position with { Y = level };
            Position = from;
            Velocity = across;
            (MotionMode, CollisionMask) = (MotionModeEnum.Floating, WallMask);
            MoveAndSlide();

            // Ogni tanto, contro uno spigolo, il motore non vede l'urto ed entra con tutto il passo (SNZ-126): se ne esce subito,
            // e non al passo dopo. Chi non è entrato non si muove.
            MoveAndCollide(Vector3.Zero);
            (MotionMode, CollisionMask) = (MotionModeEnum.Grounded, SolidMask);
            _wasLevel = true;
            if (Position.Y - level <= LevelRise)
            {
                // Il bordo di un ostacolo basso spinge in giù, e qui il pavimento non ferma: coi piedi sottoterra ci si passerebbe.
                Position = Position with { Y = Mathf.Max(Position.Y, level) };
                return;
            }

            // È salito contro qualcosa di inclinato: il piede di una rampa, o un ostacolo basso. Il passo si rifà a terra.
            Position = from;
        }

        var (start, falling) = (Position, Velocity.Y);
        FloorSnapLength = Movement.GroundSnap(velocity.Length(), parameters, seconds);
        if (_wasLevel)
        {
            // Dal piano a una rampa: il motore deve sapere che si era a terra, se no all'inizio della discesa si vola.
            _wasLevel = false;
            Position += Vector3.Up * SnapLift;
            ApplyFloorSnap();
            Position -= IsOnFloor() ? Vector3.Zero : Vector3.Up * SnapLift;
        }

        MoveOffLevel(across with { Y = Movement.FallVelocity(Velocity.Y, IsOnFloor(), parameters, seconds) }, seconds);

        // In un passo di un dash si scende di mezzo metro, per restare sulle scale. Se invece sotto c'è un pavimento in piano era un
        // bordo: da lì si cade, come di corsa (SNZ-113). Il passo si rifà, e ci si attacca solo a ciò che è vicino.
        var near = Movement.GroundSnap(Mathf.Min(velocity.Length(), parameters.RunSpeed), parameters, seconds);
        if (start.Y - Position.Y > near && FloorSnapLength > near && IsAboveLevel() && start.Y - Position.Y > near + SlopeBetween(start - (across * seconds), start, Position))
        {
            (Position, FloorSnapLength) = (start, near);
            MoveOffLevel(across with { Y = Movement.FallVelocity(falling, onGround: false, parameters, seconds) }, seconds);
        }
    }

    // Di quanto si scenderebbe da from a to seguendo la rampa che c'è in mezzo, anche corta; in piano zero. Si guarda anche il passo di
    // prima: in piano si va dritti, e quello può averla già saltata.
    private float SlopeBetween(Vector3 before, Vector3 from, Vector3 to)
    {
        const int looks = 10;
        var (way, most) = (to - from, 0f);
        for (var look = 0; look < looks; look++)
        {
            Look(before + ((to - before) * look / looks), LevelReach - way.Y);
            most = _floor.IsColliding() && _floor.GetCollisionNormal() is { Y: > 0f } up ? Mathf.Max(most, ((up.X * way.X) + (up.Z * way.Z)) / up.Y) : most;
        }

        return most;
    }

    private void Look(Vector3 at, float depth)
    {
        _floor.GlobalPosition = at + (Vector3.Up * LevelReach);
        _floor.TargetPosition = Vector3.Down * (LevelReach + depth);
        _floor.ForceRaycastUpdate();
    }

    // La quota del pavimento in piano su cui si sta, proprio sotto il centro del corpo. Lo dice un raggio: il corpo intero,
    // già appoggiato, il motore a volte lo fa passare dentro il pavimento di qualche centimetro.
    private float? LevelFloor()
    {
        return IsAboveLevel() && Mathf.Abs(_floor.GetCollisionPoint().Y - GlobalPosition.Y) <= LevelError ? _floor.GetCollisionPoint().Y : null;
    }

    private bool IsAboveLevel()
    {
        Look(GlobalPosition, LevelError);
        return _floor.IsColliding() && _floor.GetCollisionNormal().Y >= LevelNormal;
    }

    /// <summary>
    /// Si colpisce ora: il corpo si gira subito verso la mira, ma non nella vista frontale. Restituisce la direzione, o
    /// <c>null</c> se adesso non si colpisce: anche scivolando (SNZ-119) e scattando (SNZ-113), che sono movimenti di tutto il corpo. Con
    /// <paramref name="height"/> la direzione parte da quell'altezza sopra i piedi: quella da cui parte un proiettile (SNZ-20).
    /// </summary>
    public AimDirection? FaceAim(float height = 0f)
    {
        if (_impulse.Kind != ImpulseKind.None || _isLeaping || GetViewport().GetCamera3D() is not ThirdPersonCamera camera || camera.TakeAim(GlobalPosition + (Vector3.Up * height)) is not { } aim)
        {
            return null;
        }

        if (camera.HasCrosshair)
        {
            Rotation = new Vector3(0f, aim.Yaw, 0f);
        }

        return aim;
    }

    /// <summary>
    /// Si colpisce da vicino ora (SNZ-356): come <see cref="FaceAim"/>, ma se <paramref name="turner"/> trova un nemico davanti il colpo va verso di lui e
    /// il corpo gli si volta in fretta, senza scatti (<see cref="ThirdPersonCamera.TurnBody"/>); la camera resta dov'è. Nella vista frontale, come sempre,
    /// il corpo resta com'è e il colpo va dove si guarda.
    /// </summary>
    public AimDirection? FaceStrike(StrikeTurner? turner)
    {
        if (_impulse.Kind != ImpulseKind.None || _isLeaping || GetViewport().GetCamera3D() is not ThirdPersonCamera camera || camera.TakeAim(GlobalPosition) is not { } aim)
        {
            return null;
        }

        if (!camera.HasCrosshair)
        {
            return aim;
        }

        if (turner?.Toward(GlobalPosition, aim.Yaw) is { } toward)
        {
            var turn = turner.Parameters;
            camera.TurnBody(toward, (float)turn.StrikeTurnDegreesPerSecond, (float)turn.StrikeTurnHoldSeconds);
            return aim with { Yaw = toward };
        }

        Rotation = new Vector3(0f, aim.Yaw, 0f);
        return aim;
    }

    /// <summary>L'ospite lo rimette dove dice lui: fermo, e senza finire lo slancio (SNZ-119) o il salto (SNZ-118) che aveva.</summary>
    public void PutBack(Vector3 at)
    {
        _isLeaping = false;
        GlobalPosition = at;
        Velocity = Vector3.Zero;
        _impulse.Stop();
        _jump.Stop();
        _pace.PutBack();
    }

    /// <summary>È partito un colpo: finché dura non si corre (SNZ-111).</summary>
    public void Strike()
    {
        if (Parameters is not null)
        {
            _pace.Strike(Parameters);
        }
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

    private static System.Numerics.Vector3 ToCore(Vector3 vector) => new(vector.X, vector.Y, vector.Z);
}
