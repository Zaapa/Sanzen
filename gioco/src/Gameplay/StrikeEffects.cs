using Godot;
using Sanzen.World;

namespace Sanzen.Gameplay;

/// <summary>
/// Che cosa si vede di un colpo con la spada: la scia della lama, una fascia di cubetti nell'arco vero del taglio che sparisce in fretta, e le schegge dove
/// il colpo arriva (<see cref="Splinter"/>, che chiama chi sa se è andato a segno). Sta sotto il personaggio di questo PC e sotto la pedina di ogni altro,
/// e guarda solo il suo <see cref="CharacterAnimator"/>: vale uguale per tutti, senza messaggi. I valori stanno in <c>strike_effects.tscn</c>.
/// </summary>
public partial class StrikeEffects : Node3D
{
    public const string NodeName = "StrikeEffects";

    // Dopo chi mette la posa sulle ossa.
    private const int AfterTheAnimation = 110;

    private CharacterAnimator _animator = null!;
    private Skeleton3D _skeleton = null!;
    private CubeSwarm _trail = null!;
    private CubeSwarm _splinters = null!;
    private Transform3D _last;
    private bool _wasCutting;

    [Export]
    public NodePath AnimatorPath { get; set; } = new();

    /// <summary>Il pezzo di lama che lascia la scia, dal pugno: da e a, in metri del modello.</summary>
    [Export]
    public Vector2 Blade { get; set; }

    /// <summary>Ogni quanti metri di strada della punta una fila di cubetti.</summary>
    [Export]
    public float TrailEveryMeters { get; set; }

    /// <summary>Quanti cubetti in una fila, dal mezzo della lama alla punta.</summary>
    [Export]
    public int TrailAcross { get; set; }

    /// <summary>A quanto vanno nel verso del taglio, in metri al secondo.</summary>
    [Export]
    public float TrailSpeed { get; set; }

    /// <summary>Quante schegge, al livello Alta.</summary>
    [Export]
    public int Splinters { get; set; }

    /// <summary>E nel terzo colpo della fila.</summary>
    [Export]
    public int HeavySplinters { get; set; }

    /// <summary>A quanto schizzano, in metri al secondo: nel verso del taglio e tutto attorno.</summary>
    [Export]
    public Vector2 SplinterSpeed { get; set; }

    public CubeSwarm Trail => GetNode<CubeSwarm>("Trail");

    public CubeSwarm Shards => GetNode<CubeSwarm>("Shards");

    /// <summary>Quanti colpi andati a segno ha mostrato.</summary>
    public int Landed { get; private set; }

    public override void _Ready()
    {
        ProcessPriority = AfterTheAnimation;
        (_trail, _splinters) = (Trail, Shards);
        _animator = GetNode<CharacterAnimator>(AnimatorPath);
        _skeleton = _animator.GetNode<Node3D>(_animator.BodyPath).GetNode<Skeleton3D>("Model/Skeleton3D");
    }

    public override void _Process(double delta)
    {
        if (_animator.Motion is not { WeaponCount: > 0 } motion)
        {
            return;
        }

        var blade = BladeNow(motion);
        if (motion.IsCutting && _wasCutting)
        {
            Sweep(_last, blade);
        }

        (_last, _wasCutting) = (blade, motion.IsCutting);
    }

    /// <summary>Il colpo è andato a segno in <paramref name="at"/>: schegge nel verso in cui va la lama.</summary>
    public void Splinter(Vector3 at, bool isHeavy)
    {
        Landed++;
        if (_animator.Motion is not { WeaponCount: > 0 } motion)
        {
            return;
        }

        var blade = BladeNow(motion);
        var way = (blade * Tip) - (_last * Tip);
        way = way.IsZeroApprox() ? -_skeleton.GlobalBasis.Z.Normalized() : way.Normalized();
        for (var left = Mathf.RoundToInt((isHeavy ? HeavySplinters : Splinters) * _splinters.Share); left > 0; left--)
        {
            var around = new Vector3(_splinters.Dice(), _splinters.Dice(), _splinters.Dice());
            var velocity = (way * (SplinterSpeed.X * (0.6f + (0.4f * _splinters.Dice())))) + (around * SplinterSpeed.Y);
            _splinters.Emit(at + (around * 0.08f), velocity, velocity, 0.75f + (0.5f * _splinters.Dice()));
        }
    }

    /// <summary>A che altezza del mondo è la punta della lama: lì arriva il colpo.</summary>
    public float TipHeight => _animator.Motion is { WeaponCount: > 0 } motion ? (BladeNow(motion) * Tip).Y : GlobalPosition.Y;

    private Vector3 Tip => new(0f, 0f, -Blade.Y);

    // L'arco fra i due fotogrammi, girando e non in linea retta: anche a pochi fotogrammi la fascia è tonda.
    private void Sweep(Transform3D from, Transform3D to)
    {
        var (turnFrom, turnTo) = (from.Basis.GetRotationQuaternion(), to.Basis.GetRotationQuaternion());
        var scale = to.Basis.Scale.X;
        var length = (Blade.Y * scale * turnFrom.AngleTo(turnTo)) + from.Origin.DistanceTo(to.Origin);
        var rows = Mathf.CeilToInt(length / TrailEveryMeters);
        var before = from * Tip;
        for (var row = 1; row <= rows; row++)
        {
            var share = (float)row / rows;
            var turn = turnFrom.Slerp(turnTo, share);
            var hilt = from.Origin.Lerp(to.Origin, share);
            var way = turn * Vector3.Forward;
            var tip = hilt + (way * (Blade.Y * scale));
            var along = tip - before;
            before = tip;
            if (along.IsZeroApprox())
            {
                continue;
            }

            for (var across = 0; across < TrailAcross; across++)
            {
                // Più grandi verso la punta, dove la lama va più in fretta.
                var outward = TrailAcross > 1 ? (float)across / (TrailAcross - 1) : 1f;
                if (_trail.Share >= 1f || (_trail.Dice() + 1f) / 2f < _trail.Share)
                {
                    _trail.Emit(hilt + (way * (Mathf.Lerp(Blade.X, Blade.Y, outward) * scale)), along.Normalized() * TrailSpeed, along, 0.45f + (0.55f * outward));
                }
            }
        }
    }

    private Transform3D BladeNow(Core.Models.CharacterMotion motion)
    {
        var pose = motion.WeaponInModel(0);
        return _skeleton.GlobalTransform * new Transform3D(
            new Basis(new Quaternion(pose.Rotation.X, pose.Rotation.Y, pose.Rotation.Z, pose.Rotation.W)), new Vector3(pose.Position.X, pose.Position.Y, pose.Position.Z));
    }
}
