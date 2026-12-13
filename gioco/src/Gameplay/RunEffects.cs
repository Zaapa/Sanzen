using Godot;
using Sanzen.World;

namespace Sanzen.Gameplay;

/// <summary>
/// Che cosa si vede attorno a chi corre (SNZ-111): uno sbuffo di polvere sotto ogni piede che appoggia, e poche scie d'aria
/// accanto e dietro al corpo. Sta sotto il personaggio di questo PC e sotto la pedina di ogni altro, e guarda solo chi anima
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

    private CharacterAnimator _animator = null!;
    private Node3D _body = null!;
    private Skeleton3D _skeleton = null!;
    private RayCast3D _floor = null!;
    private CubeSwarm _dust = null!;
    private CubeSwarm _wind = null!;
    private float _untilNextTrail;

    [Export]
    public NodePath AnimatorPath { get; set; } = new();

    /// <summary>Quanti cubetti di polvere per appoggio, al livello Alta.</summary>
    [Export]
    public int DustPerStep { get; set; }

    /// <summary>A quanto schizzano, in parte della velocità di chi corre: all'indietro, in su e di lato.</summary>
    [Export]
    public Vector3 DustSpeed { get; set; }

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

    public CubeSwarm Dust => GetNode<CubeSwarm>("Dust");

    public CubeSwarm Wind => GetNode<CubeSwarm>("Wind");

    public override void _Ready()
    {
        ProcessPriority = AfterTheAnimation;
        (_dust, _wind) = (Dust, Wind);
        _animator = GetNode<CharacterAnimator>(AnimatorPath);
        _body = _animator.GetNode<Node3D>(_animator.BodyPath);
        _skeleton = _body.GetNode<Skeleton3D>("Model/Skeleton3D");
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
            return;
        }

        var velocity = _animator.Velocity;
        if (motion.RunWeight > 0.5f && motion.Landed is { } landed)
        {
            RaiseDust(_skeleton.GlobalTransform * new Vector3(landed.X, landed.Y, landed.Z), velocity);
        }

        if (motion.RunShareOf(velocity.Length()) >= WindFromShare)
        {
            Blow(velocity, (float)delta);
        }
    }

    private void RaiseDust(Vector3 foot, Vector3 velocity)
    {
        if (FloorUnder(foot) is not { } ground)
        {
            return;
        }

        var (ahead, aside) = (velocity.Normalized(), velocity.Cross(Vector3.Up).Normalized());
        var speed = velocity.Length();
        for (var cube = 0; cube < Mathf.CeilToInt(DustPerStep * _dust.Share); cube++)
        {
            var throwing = (ahead * (-DustSpeed.X * (1f + (0.4f * _dust.Dice())))) + (Vector3.Up * (DustSpeed.Y * (1f + (0.4f * _dust.Dice())))) + (aside * (DustSpeed.Z * _dust.Dice()));
            var turned = ahead.Rotated(Vector3.Up, _dust.Dice());
            _dust.Emit(foot with { Y = ground + 0.03f } + (aside * (0.08f * _dust.Dice())), throwing * speed, turned, 0.8f + (0.3f * _dust.Dice()));
        }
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
