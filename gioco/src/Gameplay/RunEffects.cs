using Godot;
using Sanzen.World;

namespace Sanzen.Gameplay;

/// <summary>
/// Che cosa si vede attorno a chi corre (SNZ-111): uno sbuffo di polvere sotto ogni piede che appoggia, e poche scie d'aria
/// accanto e dietro al corpo; chi scivola (SNZ-119) alza polvere di continuo, dai piedi e da dove striscia; chi
/// atterra da un salto o da una caduta (SNZ-118) ne alza un poco tutto attorno; chi scatta (SNZ-113) ne alza uno sbuffo dove parte e
/// lascia scie di vento lungo tutta la strada, anche al livello Bassa. Sta sotto il personaggio di questo PC e sotto la pedina di ogni altro, e guarda solo chi anima
/// il corpo (<see cref="CharacterAnimator"/>): quindi vale uguale per tutti, senza messaggi. «Di corsa» è in proporzione alle
/// velocità di quel personaggio. Niente per chi cammina, è fermo, è morto o non ha un pavimento sotto i piedi. I valori
/// stanno in <c>run_effects.tscn</c>.
/// </summary>
public partial class RunEffects : Node3D
{
    // Dopo chi mette la posa sulle ossa.
    private const int AfterTheAnimation = 110;

    // Da quanto sopra i piedi si cerca il pavimento, e fin quanto sotto: i gradini hanno una rampa, e un piede ci sta sopra.
    private const float LookFrom = 0.6f;
    private const float LookTo = 0.35f;

    // Da che parte della velocità di un salto, arrivando a terra, si alza polvere: un gradino o un saltello no.
    private const float DustyLanding = 0.5f;

    // Quanto lontano dal mezzo del corpo nasce quella polvere, in metri: attorno ai piedi.
    private const float LandingRing = 0.22f;

    // Scattando, quante scie al più in un fotogramma: anche a pochi fotogrammi coprono la strada, e mai una raffica.
    private const int MostAtOnce = 6;

    private CharacterAnimator _animator = null!;
    private Node3D _body = null!;
    private Skeleton3D _skeleton = null!;
    private RayCast3D _floor = null!;
    private CubeSwarm _dust = null!;
    private CubeSwarm _wind = null!;
    private CubeSwarm _dashWind = null!;
    private bool _wasDashing;
    private Vector3 _dashedFrom;
    private float _untilNextTrail;
    private float _untilNextPuff;
    private int _frontFoot;
    private int _backFoot;

    [Export]
    public NodePath AnimatorPath { get; set; } = new();

    /// <summary>Quanti cubetti di polvere per appoggio, al livello Alta.</summary>
    [Export]
    public int DustPerStep { get; set; }

    /// <summary>A quanto schizzano, in parte della velocità di chi corre: all'indietro, in su e di lato.</summary>
    [Export]
    public Vector3 DustSpeed { get; set; }

    /// <summary>Ogni quanti metri un cubetto scivolando, al livello Alta.</summary>
    [Export]
    public float SlideDustEveryMeters { get; set; }

    /// <summary>Quanti cubetti atterrando, al livello Alta.</summary>
    [Export]
    public int LandingDust { get; set; }

    /// <summary>A quanto schizzano atterrando, in metri al secondo: in fuori e in su.</summary>
    [Export]
    public Vector2 LandingDustSpeed { get; set; }

    /// <summary>Da quale parte della corsa c'è aria: 0 è il passo di quel personaggio, 1 la sua corsa.</summary>
    [Export]
    public float WindFromShare { get; set; }

    /// <summary>Ogni quanti metri una scia, al livello Alta.</summary>
    [Export]
    public float WindEveryMeters { get; set; }

    /// <summary>Quanto di lato dal mezzo del corpo, da e a.</summary>
    [Export]
    public Vector2 WindSide { get; set; }

    /// <summary>Quanto sopra i piedi, da e a.</summary>
    [Export]
    public Vector2 WindHeight { get; set; }

    /// <summary>Quanto dietro, da e a.</summary>
    [Export]
    public Vector2 WindBehind { get; set; }

    /// <summary>Quanto la scia segue il corpo, da 0 (ferma nell'aria) a 1.</summary>
    [Export]
    public float WindFollows { get; set; }

    /// <summary>Scattando, ogni quanti metri una scia al livello Alta.</summary>
    [Export]
    public float DashWindEveryMeters { get; set; }

    /// <summary>Quanto di lato dal mezzo del corpo, da e a.</summary>
    [Export]
    public Vector2 DashWindSide { get; set; }

    /// <summary>Quanto sopra i piedi, da e a.</summary>
    [Export]
    public Vector2 DashWindHeight { get; set; }

    /// <summary>Quanto la scia segue chi scatta, da 0 (ferma nell'aria) a 1.</summary>
    [Export]
    public float DashWindFollows { get; set; }

    /// <summary>Quanti cubetti di polvere dove il dash parte, al livello Alta.</summary>
    [Export]
    public int DashDust { get; set; }

    public CubeSwarm DashWind => GetNode<CubeSwarm>("DashWind");

    public CubeSwarm Dust => GetNode<CubeSwarm>("Dust");

    public CubeSwarm Wind => GetNode<CubeSwarm>("Wind");

    public override void _Ready()
    {
        ProcessPriority = AfterTheAnimation;
        (_dust, _wind, _dashWind) = (Dust, Wind, DashWind);
        _animator = GetNode<CharacterAnimator>(AnimatorPath);
        _body = _animator.GetNode<Node3D>(_animator.BodyPath);
        _skeleton = _body.GetNode<Skeleton3D>("Model/Skeleton3D");
        (_frontFoot, _backFoot) = (_skeleton.FindBone("foot_l"), _skeleton.FindBone("foot_r"));
        _floor = new RayCast3D
        {
            Enabled = false,
            TopLevel = true,
            TargetPosition = Vector3.Down * (LookFrom + LookTo),
            CollisionMask = ThirdPersonCamera.BodiesLayer | ThirdPersonCamera.CameraLayer,
        };
        AddChild(_floor, false, InternalMode.Back);
    }

    public override void _Process(double delta)
    {
        if (_animator.Motion is not { } motion || motion.IsDead || !IsVisibleInTree())
        {
            _wasDashing = false;
            return;
        }

        var velocity = _animator.Velocity;
        if (motion.IsDashing)
        {
            Rush(velocity);
        }

        _wasDashing = motion.IsDashing;
        if (motion.Touchdown >= DustyLanding)
        {
            Settle();
        }

        if (motion is { IsSliding: true, SlideWeight: > 0.4f })
        {
            Scrape(velocity, (float)delta);
        }
        else if (motion.RunWeight > 0.5f && motion.Landed is { } landed)
        {
            RaiseDust(_skeleton.GlobalTransform * new Vector3(landed.X, landed.Y, landed.Z), velocity);
        }

        if (!motion.IsDashing && motion.RunShareOf(velocity.Length()) >= WindFromShare)
        {
            Blow(velocity, (float)delta);
        }
    }

    // Le scie del dash nascono lungo la strada fatta in questo fotogramma, non dove il corpo è arrivato.
    private void Rush(Vector3 velocity)
    {
        var now = _body.GlobalPosition;
        if (!_wasDashing)
        {
            (_dashedFrom, _untilNextTrail) = (now, 0f);
            if (FloorUnder(now) is { } ground)
            {
                for (var cube = 0; cube < Mathf.CeilToInt(DashDust * _dust.Share); cube++)
                {
                    Throw(now with { Y = ground + 0.03f }, velocity.LimitLength(_animator.Motion!.RunSpeed), 0.2f);
                }
            }
        }

        var way = now - _dashedFrom;
        var length = way.Length();
        if (length < 0.001f || _dashWind.Share <= 0f)
        {
            return;
        }

        var ahead = way / length;
        var aside = ahead.Cross(Vector3.Up).Normalized();
        var next = _untilNextTrail;
        for (var trail = 0; next <= length; trail++)
        {
            if (trail < MostAtOnce)
            {
                var side = _dashWind.Dice() < 0f ? -1f : 1f;
                var at = _dashedFrom + (ahead * next) + (aside * (side * Between(DashWindSide))) + (Vector3.Up * Between(DashWindHeight));
                _dashWind.Emit(at, velocity * DashWindFollows, ahead, 0.75f + (0.25f * _dashWind.Dice()));
            }

            next += DashWindEveryMeters / _dashWind.Share * (1f + (0.3f * _dashWind.Dice()));
        }

        (_untilNextTrail, _dashedFrom) = (next - length, now);
    }

    private void Settle()
    {
        var feet = _body.GlobalPosition;
        if (FloorUnder(feet) is not { } ground)
        {
            return;
        }

        var cubes = Mathf.CeilToInt(LandingDust * _dust.Share);
        var first = _dust.Dice() * Mathf.Pi;
        for (var cube = 0; cube < cubes; cube++)
        {
            var away = Vector3.Forward.Rotated(Vector3.Up, first + ((cube + (0.3f * _dust.Dice())) * Mathf.Tau / cubes));
            var throwing = (away * (LandingDustSpeed.X * (1f + (0.3f * _dust.Dice())))) + (Vector3.Up * (LandingDustSpeed.Y * (1f + (0.4f * _dust.Dice()))));
            _dust.Emit((feet + (away * LandingRing)) with { Y = ground + 0.03f }, throwing, away, 0.9f + (0.3f * _dust.Dice()));
        }
    }

    private void RaiseDust(Vector3 foot, Vector3 velocity)
    {
        if (FloorUnder(foot) is not { } ground)
        {
            return;
        }

        for (var cube = 0; cube < Mathf.CeilToInt(DustPerStep * _dust.Share); cube++)
        {
            Throw(foot with { Y = ground + 0.03f }, velocity, 0.08f);
        }
    }

    // Uno ogni tanti metri, a turno sotto il tallone davanti, il piede piegato e dove striscia il corpo: più piano, meno polvere.
    private void Scrape(Vector3 velocity, float seconds)
    {
        _untilNextPuff -= velocity.Length() * _dust.Share * seconds;
        if (_untilNextPuff > 0f)
        {
            return;
        }

        _untilNextPuff = SlideDustEveryMeters * (1f + (0.4f * _dust.Dice()));
        var turn = _dust.Dice();
        var at = turn < -0.3f ? _body.GlobalPosition : _skeleton.GlobalTransform * _skeleton.GetBoneGlobalPose(turn < 0.5f ? _frontFoot : _backFoot).Origin;
        if (FloorUnder(at) is { } ground)
        {
            Throw(at with { Y = ground + 0.03f }, velocity, 0.14f);
        }
    }

    private void Throw(Vector3 from, Vector3 velocity, float spread)
    {
        var (ahead, aside) = (velocity.Normalized(), velocity.Cross(Vector3.Up).Normalized());
        var throwing = (ahead * (-DustSpeed.X * (1f + (0.4f * _dust.Dice())))) + (Vector3.Up * (DustSpeed.Y * (1f + (0.4f * _dust.Dice())))) + (aside * (DustSpeed.Z * _dust.Dice()));
        var turned = ahead.Rotated(Vector3.Up, _dust.Dice());
        _dust.Emit(from + (aside * (spread * _dust.Dice())), throwing * velocity.Length(), turned, 0.8f + (0.3f * _dust.Dice()));
    }

    private void Blow(Vector3 velocity, float seconds)
    {
        _untilNextTrail -= velocity.Length() * _wind.Share * seconds;
        if (_untilNextTrail > 0f)
        {
            return;
        }

        // Una sola anche dopo un fotogramma lungo: mai una raffica.
        _untilNextTrail = WindEveryMeters * (1f + (0.4f * _wind.Dice()));
        var feet = _body.GlobalPosition;
        if (FloorUnder(feet) is null)
        {
            return;
        }

        var ahead = velocity.Normalized();
        var aside = velocity.Cross(Vector3.Up).Normalized() * (_wind.Dice() < 0f ? -1f : 1f);
        var at = feet + (aside * Between(WindSide)) + (Vector3.Up * Between(WindHeight)) - (ahead * Between(WindBehind));
        _wind.Emit(at, velocity * WindFollows, ahead, 0.8f + (0.2f * _wind.Dice()));
    }

    private float Between(Vector2 range) => Mathf.Lerp(range.X, range.Y, (_wind.Dice() + 1f) / 2f);

    private float? FloorUnder(Vector3 point)
    {
        _floor.GlobalPosition = point + (Vector3.Up * LookFrom);
        _floor.ForceRaycastUpdate();
        return _floor.IsColliding() ? _floor.GetCollisionPoint().Y : null;
    }
}
