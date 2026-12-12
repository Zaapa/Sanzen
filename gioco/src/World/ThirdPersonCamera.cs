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
/// Da vicino il corpo sfuma (<see cref="BodyFade"/>). Tenendo premuta <c>camera_front_view</c> la
/// stessa camera fa mezzo giro attorno al personaggio (SNZ-91): lo si vede in viso, e oltre lui ciò che ha alle
/// spalle; intanto il corpo non si gira, e si cammina e si colpisce come prima, senza il mirino (SNZ-88).
/// <para>
/// Solo presentazione: velocità, direzione del colpo e danni sono di Sanzen.Core; qui si dice al personaggio dove
/// si guarda (<see cref="LookYaw"/>, <see cref="BodyYaw"/>) e dove si colpisce (<see cref="AimPoint"/>).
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

    // Ciò che si chiede alla fisica a ogni fotogramma: si riusa, e si libera uscendo dalla scena.
    private SphereShape3D _probe = null!;
    private SphereShape3D _arrival = null!;
    private PhysicsShapeQueryParameters3D _sweepQuery = null!;
    private PhysicsShapeQueryParameters3D _touchQuery = null!;
    private PhysicsRayQueryParameters3D _wallQuery = null!;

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

    // SNZ-105, rimedio in prova: per quanti fotogrammi disegnati il corpo resta appena trasparente, e quanto. A occhio è
    // pieno, ma il motore lo disegna con le pipeline del corpo che sfuma: sotto 1/1000 le salterebbe.
    private const float PreparationTransparency = 0.01f;
    private int _framesToPrepare;

    // La vista frontale: a che punto è il giro (0 dietro la spalla, 1 davanti), da che parte passa, e quanto il
    // giocatore l'ha girata da sé mentre la tiene. Lo sguardo vero resta quello di prima.
    private float _front;
    private float _frontTurn;
    private Vector2 _frontLook;

    // Da dove parte la mira e verso dove: la spalla e il verso della vista di sempre, anche mentre la camera è girata.
    private Vector3 _aimFrom;
    private Vector3 _aimForward;
    private float _aimSideFree = 1f;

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

    /// <summary>Quanto dura il mezzo giro della vista frontale, e quello del ritorno.</summary>
    [Export]
    public float FrontSeconds { get; set; }

    /// <summary>La spalla scelta: 1 la destra, -1 la sinistra.</summary>
    public int Shoulder { get; private set; } = 1;

    /// <summary>Dove guarda il giocatore: «avanti» per chi cammina. Nella vista frontale resta quella di prima.</summary>
    public float LookYaw => _yaw;

    public float LookPitch => _pitch;

    /// <summary>Vero finché si tiene la vista frontale.</summary>
    public bool FrontView { get; private set; }

    /// <summary>Se si può colpire: si è vivi e il puntatore è del gioco. Anche nella vista frontale.</summary>
    public bool CanAim => Captured && !IsDead;

    /// <summary>
    /// Se c'è il mirino: si può colpire e la camera è dietro la spalla, finito anche il ritorno dalla vista frontale.
    /// Senza, si colpisce dove guarda il corpo, che per il colpo non si gira.
    /// </summary>
    public bool HasCrosshair => CanAim && !FrontView && _front <= 0f;

    /// <summary>Quanto il corpo è trasparente adesso: 0 pieno, 1 non si vede.</summary>
    public float BodyTransparency => _transparency;

    /// <summary>Quanto dista la camera dalla testa, in metri.</summary>
    public float DistanceFromHead => GlobalPosition.DistanceTo(Head);

    /// <summary>Se aprendo la scena ha preparato le pipeline del corpo che sfuma (<see cref="PrepareFade"/>).</summary>
    public bool PreparesFade { get; private set; }

    /// <summary>Vero mentre il corpo è appena trasparente solo per quello, e non perché la camera gli è addosso.</summary>
    public bool IsPreparingFade { get; private set; }

    public Control Crosshair => GetNode<Control>("Overlay/Crosshair");

    private bool Captured => _pointer is { Captured: true };

    private bool IsDead => _player is { IsDead: true };

    private Vector3 Head => ShownPosition + (Vector3.Up * Height);

    // Il personaggio si muove ai passi della fisica, la camera a ogni fotogramma: la posizione mostrata sta fra
    // gli ultimi due passi, se no su uno schermo a più di 60 Hz il corpo trema rispetto allo sfondo.
    private Vector3 ShownPosition => _before.Position.Lerp(_now.Position, (float)Engine.GetPhysicsInterpolationFraction());

    public override void _EnterTree()
    {
        _probe = new SphereShape3D { Radius = WallRadius };
        _arrival = new SphereShape3D { Radius = WallRadius * 0.95f }; // appoggiata a un muro non lo tocca
        _sweepQuery = new PhysicsShapeQueryParameters3D { Shape = _probe, CollisionMask = CameraLayer };
        _touchQuery = new PhysicsShapeQueryParameters3D { Shape = _arrival, CollisionMask = CameraLayer };
        _wallQuery = new PhysicsRayQueryParameters3D { CollisionMask = CameraLayer };
    }

    public override void _ExitTree()
    {
        _sweepQuery.Dispose();
        _touchQuery.Dispose();
        _wallQuery.Dispose();
        _probe.Dispose();
        _arrival.Dispose();
    }

    public override void _Ready()
    {
        TopLevel = true;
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

    /// <summary>
    /// Il rimedio in prova di SNZ-105: per i primi <paramref name="frames"/> fotogrammi il corpo si disegna con le pipeline
    /// di quando sfuma, così il motore le compila aprendo la scena e non alla prima parete.
    /// </summary>
    public void PrepareFade(int frames)
    {
        PreparesFade = true;
        _framesToPrepare = frames;
    }

    /// <summary>Porta lo sguardo in una direzione (radianti), per esempio arrivando in un luogo.</summary>
    public void SetLook(float yaw, float pitch)
    {
        _yaw = Mathf.Wrap(yaw, -Mathf.Pi, Mathf.Pi);
        _pitch = ClampPitch(pitch);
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
            EndFrontView();
        }
        else if (Captured && !FrontView && @event.IsActionPressed(SwapShoulderAction))
        {
            Shoulder = -Shoulder;
        }
        else if (Captured && !FrontView && !IsDead && @event.IsActionPressed(FrontViewAction))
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
        // Aprendo una schermata, perdendo il fuoco o morendo la vista frontale finisce, anche col tasto ancora giù.
        if (FrontView && (!Captured || IsDead))
        {
            EndFrontView();
        }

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
        Crosshair.Visible = HasCrosshair;
    }

    /// <summary>
    /// Dove guarda il corpo adesso: dove guarda il giocatore; dopo un colpo, ancora verso la mira. Nella vista
    /// frontale lo sguardo non cambia: il corpo finisce il giro che stava facendo e poi resta fermo, anche per gli altri.
    /// </summary>
    public float BodyYaw(float current, double delta)
    {
        var target = _aimHold > 0f ? AimFrom(_player!.GlobalPosition).Yaw : _yaw;
        return Mathf.Wrap(Mathf.RotateToward(current, target, Mathf.DegToRad(BodyTurnDegreesPerSecond) * (float)delta), -Mathf.Pi, Mathf.Pi);
    }

    /// <summary>
    /// Si colpisce ora da <paramref name="origin"/>: la direzione della mira, l'unica per ogni colpo, o <c>null</c> se
    /// adesso non si può mirare (<see cref="CanAim"/>). Col mirino il corpo ci resta girato per
    /// <see cref="AimHoldSeconds"/>; nella vista frontale è la stessa che si avrebbe senza, e il corpo resta com'è.
    /// </summary>
    public AimDirection? TakeAim(Vector3 origin)
    {
        if (!CanAim)
        {
            return null;
        }

        _aimHold = HasCrosshair ? AimHoldSeconds : 0f;
        return AimFrom(origin);
    }

    /// <summary>
    /// Ciò che sta sotto il mirino; nella vista frontale, ciò che ci starebbe lasciandola. Il raggio comincia alla profondità del personaggio (ciò che sta fra lui e la
    /// camera non è un bersaglio) e si ferma su ciò che ferma chi cammina, sul pavimento e sui nemici; il proprio
    /// corpo e i compagni li attraversa. Se comincia già dentro un nemico addosso, il punto è lì. Se non trova
    /// niente, è in fondo.
    /// </summary>
    public Vector3 AimPoint()
    {
        using var query = PhysicsRayQueryParameters3D.Create(_aimFrom, _aimFrom + (_aimForward * AimRange), BodiesLayer | CameraLayer);
        query.CollideWithAreas = true;
        query.HitFromInside = true;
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

            // Di un'area conta solo il bersaglio di un nemico; di ciò in cui il raggio comincia (la normale è zero), anche.
            var isEnemy = hit["collider"].AsGodotObject() is Hurtbox { Combatant.Team: CombatTeam.Enemies };
            var isSolid = hit["collider"].AsGodotObject() is not Area3D && !hit["normal"].AsVector3().IsZeroApprox();
            if (isEnemy || isSolid)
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
            // Sempre dalla parte della spalla. A metà del ritorno invece si riparte da dov'è.
            _frontTurn = Mathf.Pi * Shoulder;
            _frontLook = Vector2.Zero;
        }
    }

    private void EndFrontView()
    {
        FrontView = false;
        if (_front >= 1f)
        {
            // Chi l'ha fatta girare a lungo non rivede tutti i giri: al più tre quarti, dalla parte da cui è venuta.
            var side = Mathf.Sign(_frontTurn);
            _frontLook.X = side * Mathf.Wrap(_frontLook.X * side, -1.5f * Mathf.Pi, 0.5f * Mathf.Pi);
        }
    }

    private float ClampPitch(float pitch) => Mathf.Clamp(pitch, Mathf.DegToRad(MinPitchDegrees), Mathf.DegToRad(MaxPitchDegrees));

    private void Turn(Vector2 radians, double sensitivity)
    {
        radians *= (float)sensitivity;
        if (CameraOptions.Current.InvertY)
        {
            radians.Y = -radians.Y;
        }

        if (FrontView)
        {
            _frontLook = new Vector2(_frontLook.X + radians.X, ClampPitch(_pitch + _frontLook.Y + radians.Y) - _pitch);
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

        // La vista frontale gira e basta: perno, distanza e spalla sono gli stessi per tutto il giro.
        _front = Mathf.MoveToward(_front, FrontView ? 1f : 0f, delta / FrontSeconds);
        var front = Mathf.SmoothStep(0f, 1f, _front);
        var basis = Basis.FromEuler(new Vector3(ClampPitch(_pitch + (front * _frontLook.Y)), _yaw + (front * (_frontTurn + _frontLook.X)), 0f));
        var back = 1f - Mathf.Exp(-ReturnSpeed * delta);

        // Prima di lato, dal perno alla spalla: in un corridoio la spalla può essere già nel muro.
        _side = Mathf.MoveToward(_side, Shoulder, 2f * delta / ShoulderSwapSeconds);
        var shoulder = ShoulderPoint(basis, ref _sideFree, back);

        // La mira è quella della vista di sempre: con la camera girata la sua spalla si cerca a parte.
        (_aimFrom, _aimForward) = (shoulder, -basis.Z);
        if (_front > 0f)
        {
            var usual = Basis.FromEuler(new Vector3(_pitch, _yaw, 0f));
            (_aimFrom, _aimForward) = (ShoulderPoint(usual, ref _aimSideFree, back), -usual.Z);
        }
        else
        {
            _aimSideFree = _sideFree;
        }

        // Poi indietro.
        var wanted = Distance * FreeFraction(shoulder, basis.Z * Distance);
        _distance = wanted < _distance ? wanted : Mathf.Lerp(_distance, wanted, back);
        GlobalTransform = new Transform3D(basis, shoulder + (basis.Z * _distance));
        ShowPlayer();
    }

    // Il punto sopra la spalla per una vista: quanto può andare di lato, subito in meno e piano in più.
    private Vector3 ShoulderPoint(Basis view, ref float sideFree, float back)
    {
        var sideways = view.X * (ShoulderOffset * Mathf.Sin(_side * Mathf.Pi / 2f));
        var free = FreeFraction(Head, sideways);
        sideFree = free < sideFree ? free : Mathf.Lerp(sideFree, free, back);
        return Head + (sideways * sideFree);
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
        var transparency = Mathf.Clamp(Mathf.InverseLerp(FadeStart, FadeEnd, DistanceFromHead), 0f, 1f);
        IsPreparingFade = _framesToPrepare > 0 && transparency < PreparationTransparency;
        if (IsPreparingFade)
        {
            _framesToPrepare--;
            transparency = PreparationTransparency;
        }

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
        _sweepQuery.Transform = new Transform3D(Basis.Identity, from);
        _sweepQuery.Motion = motion;
        var free = space.CastMotion(_sweepQuery)[0];

        var (length, direction) = (motion.Length(), motion.Normalized());
        _wallQuery.From = from;
        _wallQuery.To = from + (direction * (length + RayBeyond));
        using var hit = space.IntersectRay(_wallQuery);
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

    private bool IsTouching(PhysicsDirectSpaceState3D space, Vector3 at)
    {
        _touchQuery.Transform = new Transform3D(Basis.Identity, at);
        using var touched = (Godot.Collections.Array)space.IntersectShape(_touchQuery, 1);
        return touched.Count > 0;
    }

    private static CoreVector3 ToCore(Vector3 vector) => new(vector.X, vector.Y, vector.Z);
}
