using System.Collections.Generic;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Rules.Characters;
using Sanzen.Core.Rules.Combat;
using Sanzen.Core.Save;
using Sanzen.Gameplay;
using Sanzen.UI;
using CoreVector3 = System.Numerics.Vector3;

namespace Sanzen.World;

/// <summary>
/// La camera del gioco (T-067, D-53, ARCHITETTURA §7.3, §7.6): in terza persona, sopra una spalla del giocatore
/// locale, legata a lui dalla scena del luogo. La girano il mouse e la levetta destra (le azioni <c>aim_*</c>)
/// finché il puntatore è del gioco (<see cref="PointerControl"/>), con le scelte di <see cref="CameraOptions"/>. Non
/// entra nei muri: una sfera va dal perno alla spalla e poi indietro, e la camera sta dove la sfera si ferma.
/// Da vicino il corpo sfuma (<see cref="BodyFade"/>). Tenendo premuta <c>camera_front_view</c> passa davanti al
/// personaggio e lo inquadra in viso: intanto il corpo non si gira, si cammina come prima e non si colpisce.
/// <para>
/// Solo presentazione: velocità, direzione del colpo e danni sono di Sanzen.Core; qui si dice al personaggio dove
/// si guarda (<see cref="LookYaw"/>, <see cref="BodyYaw"/>) e che cosa c'è sotto il mirino (<see cref="AimPoint"/>).
/// I valori stanno tutti in <c>scenes/world/third_person_camera.tscn</c>.
/// </para>
/// </summary>
public partial class ThirdPersonCamera : Camera3D
{
    /// <summary>Lo strato <c>corpi</c> di project.godot: ciò che ferma chi cammina.</summary>
    public const uint BodiesLayer = 1;

    /// <summary>Lo strato <c>camera</c> di project.godot: ciò che ferma la camera.</summary>
    public const uint CameraLayer = 2;

    // Quanto il raggio guarda oltre l'arrivo, in metri: di sbieco la sfera tocca un muro ben prima del suo centro.
    private const float RayBeyond = 4f;

    private static readonly StringName SwapShoulderAction = "camera_swap_shoulder";
    private static readonly StringName FrontViewAction = "camera_front_view";

    // Ciò che del personaggio si vede, col suo posto rispetto a lui.
    private readonly List<(Node3D Node, Transform3D Offset)> _shownParts = [];
    private PlayerController? _player;
    private PointerControl? _pointer;
    private Node3D? _body;
    private SphereShape3D? _probe;
    private SphereShape3D? _arrival;
    private (Vector3 Position, float Yaw) _before;
    private (Vector3 Position, float Yaw) _now;
    private CameraShoulder _startShoulder;
    private float _yaw;
    private float _pitch;
    private float _side;
    private float _sideFree = 1f;
    private float _distance;
    private float _aimHold;
    private float _transparency;

    // La vista frontale: quanto ci è arrivata (0 dietro la spalla, 1 davanti), di quanto gira attorno al
    // personaggio per arrivarci, e quanto il giocatore si sta guardando intorno.
    private float _front;
    private float _frontTurn;
    private Vector2 _frontLook;

    [Export]
    public NodePath PlayerPath { get; set; } = new();

    [Export]
    public NodePath PointerPath { get; set; } = new();

    /// <summary>Quanto sta indietro, in metri, quando non c'è un muro.</summary>
    [Export]
    public float Distance { get; set; }

    /// <summary>L'altezza del punto attorno a cui gira, la testa, dai piedi del personaggio.</summary>
    [Export]
    public float Height { get; set; }

    /// <summary>Lo scarto di lato: la camera sta sopra la spalla, il personaggio dall'altra parte del mirino.</summary>
    [Export]
    public float ShoulderOffset { get; set; }

    [Export]
    public float ShoulderSwapSeconds { get; set; }

    /// <summary>Con la sensibilità a 1.</summary>
    [Export]
    public float MouseDegreesPerPixel { get; set; }

    /// <summary>Con la sensibilità a 1.</summary>
    [Export]
    public float StickYawDegreesPerSecond { get; set; }

    /// <summary>Con la sensibilità a 1.</summary>
    [Export]
    public float StickPitchDegreesPerSecond { get; set; }

    [Export]
    public float MinPitchDegrees { get; set; }

    [Export]
    public float MaxPitchDegrees { get; set; }

    [Export]
    public float StartPitchDegrees { get; set; }

    /// <summary>Il raggio della sfera che cerca i muri.</summary>
    [Export]
    public float WallRadius { get; set; }

    /// <summary>Quanto in fretta torna indietro dopo un muro (più alto, più in fretta); verso il personaggio va subito.</summary>
    [Export]
    public float ReturnSpeed { get; set; }

    /// <summary>Sotto questa distanza dalla testa il corpo comincia a sparire.</summary>
    [Export]
    public float FadeStart { get; set; }

    /// <summary>Sotto questa distanza dalla testa il corpo non si vede più.</summary>
    [Export]
    public float FadeEnd { get; set; }

    [Export]
    public float BodyTurnDegreesPerSecond { get; set; }

    /// <summary>Dopo un colpo, per quanto il corpo resta girato verso la mira.</summary>
    [Export]
    public float AimHoldSeconds { get; set; }

    /// <summary>Fin dove cerca che cosa c'è sotto il mirino.</summary>
    [Export]
    public float AimRange { get; set; }

    /// <summary>Più vicino di così al personaggio il punto sotto il mirino non conta (<see cref="Aim.Towards"/>).</summary>
    [Export]
    public float AimMinDistance { get; set; }

    /// <summary>Quanto dura il passaggio davanti al personaggio, e quello del ritorno.</summary>
    [Export]
    public float FrontSeconds { get; set; }

    [Export]
    public float FrontDistance { get; set; }

    /// <summary>L'altezza del punto inquadrato nella vista frontale, dai piedi: più bassa della testa, per vedere anche il corpo.</summary>
    [Export]
    public float FrontHeight { get; set; }

    [Export]
    public float FrontPitchDegrees { get; set; }

    /// <summary>Di quanto ci si può guardare intorno nella vista frontale, da ogni parte: in orizzontale e in verticale.</summary>
    [Export]
    public Vector2 FrontLookDegrees { get; set; }

    /// <summary>La spalla scelta: 1 la destra, -1 la sinistra.</summary>
    public int Shoulder { get; private set; } = 1;

    /// <summary>Dove guarda il giocatore: «avanti» per chi cammina. Nella vista frontale resta quella di prima.</summary>
    public float LookYaw => _yaw;

    public float LookPitch => _pitch;

    /// <summary>Vero finché si tiene la vista frontale.</summary>
    public bool FrontView { get; private set; }

    /// <summary>Se c'è il mirino, e quindi si può colpire: il puntatore è del gioco e la camera è dietro la spalla.</summary>
    public bool CanAim => Captured && !FrontView && _front <= 0f;

    public Control Crosshair => GetNode<Control>("Overlay/Crosshair");

    private bool Captured => _pointer is { Captured: true };

    private Vector3 Head => ShownPosition + (Vector3.Up * Height);

    // Il personaggio si muove ai passi della fisica, la camera a ogni fotogramma: la posizione mostrata sta fra
    // gli ultimi due passi, se no su uno schermo a più di 60 Hz il corpo trema rispetto allo sfondo.
    private Vector3 ShownPosition => _before.Position.Lerp(_now.Position, (float)Engine.GetPhysicsInterpolationFraction());

    public override void _Ready()
    {
        TopLevel = true;
        _probe = new SphereShape3D { Radius = WallRadius };
        _arrival = new SphereShape3D { Radius = WallRadius * 0.95f }; // appoggiata a un muro non lo tocca
        _pointer = GetNodeOrNull<PointerControl>(PointerPath);
        _player = GetNodeOrNull<PlayerController>(PlayerPath);
        if (_player is not null)
        {
            _body = _player.GetNode<Node3D>("Body");
            _shownParts.Add((_body, _body.Transform));
            var disc = _player.GetNode<Node3D>("GroundDisc");
            _shownParts.Add((disc, disc.Transform));
            _now = (_player.GlobalPosition, _player.Rotation.Y);
            _before = _now;
        }

        StartOn(CameraOptions.Current.Shoulder);
        _side = Shoulder;
        _distance = Distance;
        SetLook(_now.Yaw, Mathf.DegToRad(StartPitchDegrees));
        Place(0f);
        MakeCurrent();
    }

    /// <summary>Porta lo sguardo in una direzione (radianti), per esempio arrivando in un luogo.</summary>
    public void SetLook(float yaw, float pitch)
    {
        _yaw = Mathf.Wrap(yaw, -Mathf.Pi, Mathf.Pi);
        _pitch = Mathf.Clamp(pitch, Mathf.DegToRad(MinPitchDegrees), Mathf.DegToRad(MaxPitchDegrees));
    }

    public override void _Input(InputEvent @event)
    {
        if (Captured && @event is InputEventMouseMotion motion)
        {
            // ScreenRelative: i pixel del mouse, senza la scala della finestra.
            Turn(-motion.ScreenRelative * Mathf.DegToRad(MouseDegreesPerPixel), CameraOptions.Current.MouseSensitivity);
        }
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (FrontView && @event.IsActionReleased(FrontViewAction))
        {
            FrontView = false;
        }
        else if (Captured && !FrontView && @event.IsActionPressed(SwapShoulderAction))
        {
            Shoulder = -Shoulder;
        }
        else if (Captured && !FrontView && @event.IsActionPressed(FrontViewAction))
        {
            BeginFrontView();
        }
        else
        {
            return;
        }

        GetViewport().SetInputAsHandled();
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_player is null)
        {
            return;
        }

        // Dopo il passo del personaggio, che nella scena viene prima.
        _before = _now;
        _now = (_player.GlobalPosition, _player.Rotation.Y);
        if (_before.Position.DistanceTo(_now.Position) > 1f)
        {
            // Non ha camminato: è stato messo altrove (il rientro, una correzione dell'ospite).
            _before = _now;
        }

        _aimHold = Mathf.Max(0f, _aimHold - (float)delta);
    }

    public override void _Process(double delta)
    {
        // Aprendo una schermata o perdendo il fuoco la vista frontale finisce, anche col tasto ancora giù.
        FrontView &= Captured;
        if (CameraOptions.Current.Shoulder != _startShoulder)
        {
            StartOn(CameraOptions.Current.Shoulder);
        }

        if (Captured)
        {
            var stick = Input.GetVector("aim_left", "aim_right", "aim_up", "aim_down");
            stick *= stick.Length(); // poco inclinata, mira fine
            var degrees = new Vector2(-stick.X * StickYawDegreesPerSecond, -stick.Y * StickPitchDegreesPerSecond) * (float)delta;
            Turn(degrees * (Mathf.Pi / 180f), CameraOptions.Current.StickSensitivity);
        }

        Place((float)delta);
        Crosshair.Visible = CanAim;
    }

    /// <summary>
    /// Dove guarda il corpo adesso: dove guarda il giocatore; dopo un colpo, ancora verso la mira; nella vista
    /// frontale resta com'è, così nemmeno gli altri giocatori lo vedono girarsi.
    /// </summary>
    public float BodyYaw(float current, double delta)
    {
        if (FrontView)
        {
            return current;
        }

        var target = _aimHold > 0f ? AimFrom(_player!.GlobalPosition).Yaw : _yaw;
        return Mathf.Wrap(Mathf.RotateToward(current, target, Mathf.DegToRad(BodyTurnDegreesPerSecond) * (float)delta), -Mathf.Pi, Mathf.Pi);
    }

    /// <summary>
    /// Si colpisce ora da <paramref name="origin"/>: la direzione della mira, a cui il corpo resta girato per
    /// <see cref="AimHoldSeconds"/>; <c>null</c> se adesso non si può mirare (<see cref="CanAim"/>).
    /// </summary>
    public AimDirection? TakeAim(Vector3 origin)
    {
        if (!CanAim)
        {
            return null;
        }

        _aimHold = AimHoldSeconds;
        return AimFrom(origin);
    }

    /// <summary>
    /// Ciò che sta sotto il mirino. Il raggio comincia alla profondità del personaggio (ciò che sta fra lui e la
    /// camera non è un bersaglio) e si ferma su ciò che ferma chi cammina, sul pavimento e sui nemici; il proprio
    /// corpo e i compagni li attraversa. Se non trova niente, il punto è in fondo.
    /// </summary>
    public Vector3 AimPoint()
    {
        var forward = -GlobalBasis.Z;
        var from = GlobalPosition + (forward * _distance);
        var query = PhysicsRayQueryParameters3D.Create(from, from + (forward * AimRange), BodiesLayer | CameraLayer);
        query.CollideWithAreas = true;
        var crossed = new Godot.Collections.Array<Rid>();
        if (_player is not null)
        {
            crossed.Add(_player.GetRid());
        }

        while (true)
        {
            query.Exclude = crossed;
            var hit = GetWorld3D().DirectSpaceState.IntersectRay(query);
            if (hit.Count == 0)
            {
                return query.To;
            }

            // Di un'area conta solo il bersaglio di un nemico.
            if (hit["collider"].AsGodotObject() is not Area3D area || area is Hurtbox { Combatant.Team: CombatTeam.Enemies })
            {
                return hit["position"].AsVector3();
            }

            crossed.Add(hit["rid"].AsRid());
        }
    }

    private AimDirection AimFrom(Vector3 origin)
    {
        var point = AimPoint();
        return Aim.Towards(ToCore(origin), ToCore(point), new AimDirection(_yaw, _pitch), AimMinDistance);
    }

    private void StartOn(CameraShoulder shoulder)
    {
        _startShoulder = shoulder;
        Shoulder = shoulder == CameraShoulder.Left ? -1 : 1;
    }

    private void BeginFrontView()
    {
        FrontView = true;
        _aimHold = 0f;
        if (_front <= 0f)
        {
            // Davanti al corpo com'è adesso, passando dalla parte della spalla.
            _frontTurn = Mathf.AngleDifference(_yaw, _now.Yaw) + (Mathf.Pi * Shoulder);
            _frontLook = Vector2.Zero;
        }
    }

    private void Turn(Vector2 radians, double sensitivity)
    {
        radians *= (float)sensitivity;
        if (CameraOptions.Current.InvertY)
        {
            radians.Y = -radians.Y;
        }

        if (FrontView)
        {
            var limit = FrontLookDegrees * (Mathf.Pi / 180f);
            _frontLook = (_frontLook + radians).Clamp(-limit, limit);
        }
        else
        {
            SetLook(_yaw + radians.X, _pitch + radians.Y);
        }
    }

    private void Place(float delta)
    {
        if (_player is null)
        {
            return;
        }

        _front = Mathf.MoveToward(_front, FrontView ? 1f : 0f, delta / FrontSeconds);
        var front = Mathf.SmoothStep(0f, 1f, _front);
        var yaw = _yaw + (front * (_frontTurn + _frontLook.X));
        var pitch = Mathf.Lerp(_pitch, Mathf.DegToRad(FrontPitchDegrees) + _frontLook.Y, front);
        var basis = Basis.FromEuler(new Vector3(pitch, yaw, 0f));
        var pivot = ShownPosition + (Vector3.Up * Mathf.Lerp(Height, FrontHeight, front));
        var back = 1f - Mathf.Exp(-ReturnSpeed * delta);

        // Prima di lato, dal perno alla spalla: in un corridoio la spalla può essere già nel muro.
        _side = Mathf.MoveToward(_side, Shoulder, 2f * delta / ShoulderSwapSeconds);
        var sideways = basis.X * (ShoulderOffset * Mathf.Sin(_side * Mathf.Pi / 2f) * (1f - front));
        var sideFree = FreeFraction(pivot, sideways);
        _sideFree = sideFree < _sideFree ? sideFree : Mathf.Lerp(_sideFree, sideFree, back);
        var shoulder = pivot + (sideways * _sideFree);

        // Poi indietro.
        var full = Mathf.Lerp(Distance, FrontDistance, front);
        var wanted = full * FreeFraction(shoulder, basis.Z * full);
        _distance = wanted < _distance ? wanted : Mathf.Lerp(_distance, wanted, back);
        GlobalTransform = new Transform3D(basis, shoulder + (basis.Z * _distance));
        ShowPlayer();
    }

    private void ShowPlayer()
    {
        var yaw = Mathf.LerpAngle(_before.Yaw, _now.Yaw, (float)Engine.GetPhysicsInterpolationFraction());
        var shown = _player!.GlobalTransform.AffineInverse() * new Transform3D(new Basis(Vector3.Up, yaw), ShownPosition);
        foreach (var (node, rest) in _shownParts)
        {
            node.Transform = shown * rest;
        }

        // Anche a trasparenza ferma, finché c'è: un modulo montato in quel momento sfuma col resto.
        var transparency = Mathf.Clamp(Mathf.InverseLerp(FadeStart, FadeEnd, GlobalPosition.DistanceTo(Head)), 0f, 1f);
        if (transparency > 0f || _transparency > 0f)
        {
            BodyFade.Show(_body!, transparency);
        }

        _transparency = transparency;
    }

    // Quanta parte di `motion` la sfera percorre prima di ciò che ferma la camera. CastMotion, a certi angoli
    // rispetto a un muro, non lo vede e lo attraversa. Perciò due controlli esatti: il raggio del centro, che dice
    // dove la sfera toccherebbe la faccia davanti, e all'arrivo se la sfera tocca altro (uno spigolo, il soffitto).
    private float FreeFraction(Vector3 from, Vector3 motion)
    {
        if (motion.IsZeroApprox())
        {
            return 1f;
        }

        var space = GetWorld3D().DirectSpaceState;
        var query = new PhysicsShapeQueryParameters3D
        {
            Shape = _probe,
            Transform = new Transform3D(Basis.Identity, from),
            Motion = motion,
            CollisionMask = CameraLayer,
        };
        var free = space.CastMotion(query)[0];

        var (length, direction) = (motion.Length(), motion.Normalized());
        var hit = space.IntersectRay(PhysicsRayQueryParameters3D.Create(from, from + (direction * (length + RayBeyond)), CameraLayer));
        if (hit.Count > 0 && -direction.Dot(hit["normal"].AsVector3()) is > 0f and var slope)
        {
            var touch = from.DistanceTo(hit["position"].AsVector3()) - (WallRadius / slope);
            free = Mathf.Clamp(touch / length, 0f, free);
        }

        if (!IsTouching(space, from + (motion * free)))
        {
            return free;
        }

        var (clear, touching) = (0f, free);
        for (var halving = 0; halving < 7; halving++)
        {
            var middle = (clear + touching) / 2f;
            (clear, touching) = IsTouching(space, from + (motion * middle)) ? (clear, middle) : (middle, touching);
        }

        return clear;
    }

    private bool IsTouching(PhysicsDirectSpaceState3D space, Vector3 at) => space.IntersectShape(new PhysicsShapeQueryParameters3D
    {
        Shape = _arrival,
        Transform = new Transform3D(Basis.Identity, at),
        CollisionMask = CameraLayer,
    }, 1).Count > 0;

    private static CoreVector3 ToCore(Vector3 vector) => new(vector.X, vector.Y, vector.Z);
}
