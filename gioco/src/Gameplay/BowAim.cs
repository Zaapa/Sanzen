using System.Collections.Generic;
using Godot;
using Sanzen.World;

namespace Sanzen.Gameplay;

/// <summary>
/// Come si vede il tiro con l'arco (SNZ-20, SNZ-163), sul personaggio di questo PC: tenendo l'attacco l'arciere si mette di fianco e tende la corda
/// secondo la carica, che tiene <see cref="PlayerCombat"/>; rilasciando, scocca (<see cref="Loose"/>). Il tiro vero, la freccia che vola e che
/// colpisce, è l'abilità (<see cref="Targeting.ProjectileShot"/>). Dalla vita in su la posa viene dalle clip bow_, applicate qui sopra quella
/// dell'animatore; bacino e gambe li gira il passo (Stance). Le misure sono in metri, nello spazio dello scheletro: avanti è -Z. Sono di aspetto:
/// le misure del gioco stanno in <c>parametri.json</c> e <c>proiettili.json</c>. Incoccando una freccia speciale (SNZ-301) la freccia in cocca prende il suo
/// aspetto e, in posa, la mano va alla faretra e la rimette sulla corda (la clip <c>bow_nock</c>, se l'aspetto la ha).
/// </summary>
public partial class BowAim : Node
{
    private const float PoseSeconds = 0.8f; // quanto dura bow_ready
    private const float DrawClipSeconds = 0.8f; // quanto dura bow_draw
    private const float FollowSeconds = 0.25f;
    private const float TorsoTurn = -64f; // il bacino di bow_hold (SNZ-163)
    private const float MostBend = 0.6f;

    private const float GripLength = 2.5f / 16f;

    // Gli estremi della corda nello spazio dell'arco.
    private static readonly Vector3 LowTip = new(0f, 0.2408f, 0.688f);
    private static readonly Vector3 HighTip = new(0f, 0.2822f, -0.906f);

    // I flettenti dell'arco (SNZ-163): le ossa, e la punta dove si aggancia la corda, nel secondo segmento di ogni lato.
    private const float MostFlex = 15f;
    private const float FlexBackSeconds = 0.09f;
    private static readonly Vector3 HighTipInLimb = new(0f, 0.25098f, -0.375f);
    private static readonly Vector3 LowTipInLimb = new(0f, 0.20959f, 0.25006f);
    private float _flex;

    private PlayerController _player = null!;
    private Skeleton3D _skeleton = null!;
    private Node3D _arrow = null!;
    private MeshInstance3D _lowString = null!;
    private MeshInstance3D _highString = null!;
    private float _pose;
    private readonly Dictionary<string, Animation> _clips = [];
    private double _released = 99;
    private double _breath;
    private float _follow;

    /// <summary>Quanto è tesa la corda, da 0 a 1: la carica del tiro.</summary>
    public float Charge { get; set; }

    /// <summary>Vero mentre si tiene l'attacco.</summary>
    public bool IsHeld { get; set; }

    /// <summary>Vero quando l'arco è in mano e la posa è presa: da qui la corda si tende.</summary>
    public bool IsDrawing => IsHeld && _pose >= 1f && _hasBow;

    /// <summary>Vero quando l'arco è in mano e si può scoccare, anche prima che la posa sia presa (SNZ-224).</summary>
    public bool HasBow => _hasBow;

    /// <summary>Vero mentre la camera sta accanto al busto: mirando, e un attimo dopo il tiro.</summary>
    public bool IsClose => IsHeld || _follow > 0f;

    /// <summary>
    /// L'aspetto della freccia in cocca: quello del proiettile dell'abilità che partirà (<c>proiettili.json</c>). Cambiato dopo l'ingresso nella scena
    /// (SNZ-301, la freccia speciale incoccata), la freccia in cocca si rifà: una volta per cambio, non a ogni fotogramma.
    /// </summary>
    public PackedScene? Nocked
    {
        get => _nocked;
        set
        {
            if (value == _nocked)
            {
                return;
            }

            _nocked = value;
            if (IsNodeReady())
            {
                var old = _arrow;
                _arrow = Arrow();
                old.QueueFree();
            }
        }
    }

    private PackedScene? _nocked;

    // Da quanto si è incoccata una freccia speciale (SNZ-301): finché dura la clip bow_nock, in posa, la si vede incoccare.
    private double _nocking = 99;

    /// <summary>Si incocca una freccia speciale (SNZ-301): la mano va alla faretra e la rimette sulla corda, se l'aspetto ha la clip.</summary>
    public void Nock() => _nocking = 0;

    private bool _hasBow;

    /// <summary>Si scocca: la camera sobbalza secondo la carica, e parte la clip del rilascio.</summary>
    public void Loose(float charge)
    {
        (GetViewport().GetCamera3D() as ThirdPersonCamera)?.Kick(0.5f + (0.7f * charge));
        (_follow, _released) = (FollowSeconds, 0);
    }

    public override void _Ready()
    {
        ProcessPriority = 112; // dopo l'animatore e ciò che lo segue
        _player = GetParent<PlayerController>();
        _skeleton = _player.GetNode<Skeleton3D>("Body/Model/Skeleton3D");

        (_lowString, _highString) = (Stick(0.012f, new Color("d8ccb0")), Stick(0.012f, new Color("d8ccb0")));
        // Le animazioni disegnate del tiro (SNZ-163), lette dalla stessa scena da cui le prende l'animatore.
        if (_player.Animator.Animations?.Instantiate<Node3D>() is { } source)
        {
            if (source.GetNodeOrNull<AnimationPlayer>("AnimationPlayer") is { } player)
            {
                foreach (var name in new[] { "bow_ready", "bow_draw", "bow_hold", "bow_release", "bow_nock" })
                {
                    if (player.HasAnimation(name))
                    {
                        _clips[name] = (Animation)player.GetAnimation(name).Duplicate();
                    }
                }
            }

            source.Free();
        }

        foreach (var node in new[] { _lowString, _highString })
        {
            node.TopLevel = true;
            node.Visible = false;
            AddChild(node);
        }

        _arrow = Arrow();
    }

    // La freccia in cocca, con l'aspetto di adesso: fuori dall'albero dell'arco, nascosta finché non si mira.
    private Node3D Arrow()
    {
        var arrow = _nocked?.Instantiate() as Node3D ?? new Node3D();
        arrow.TopLevel = true;
        arrow.Visible = false;
        AddChild(arrow);
        return arrow;
    }

    public override void _Process(double delta)
    {
        (_released, _breath, _nocking) = (_released + delta, _breath + delta, _nocking + delta);
        var seconds = (float)delta;
        var outfit = (_player.GetNode("Body") as ModularRig)?.Outfit;
        var bow = outfit is { IsDrawn: true, IsTravelling: false, Weapons.Count: > 0 } ? outfit.Weapons[0].Piece : null;
        _hasBow = bow is not null;
        _follow = Mathf.Max(0f, _follow - seconds);
        _pose = Mathf.MoveToward(_pose, bow is not null && IsClose ? 1f : 0f, seconds / PoseSeconds);
        var shows = bow is not null && _pose > 0f;
        (_arrow.Visible, _lowString.Visible, _highString.Visible) = (shows && IsHeld, shows, shows);
        if (bow?.GetNodeOrNull<Node3D>("String") is { } straight)
        {
            straight.Visible = !shows;
        }

        if (_player.Animator.Motion is { } motion)
        {
            motion.Stance = bow is not null && IsClose ? Mathf.DegToRad(TorsoTurn) : null;
        }

        if (shows)
        {
            Stand(bow!);
        }
    }

    private void Stand(Node3D bow)
    {
        var share = Mathf.Clamp(_pose * 4f, 0f, 1f);
        var pitch = GetViewport().GetCamera3D() is ThirdPersonCamera camera ? camera.LookPitch : 0f;
        var aim = new Basis(Vector3.Right, pitch);

        // La clip del momento: mettersi in posa, tendere secondo la carica, tenere, e dopo il tiro scoccare.
        var (clip, time) = _released < 0.7 ? ("bow_release", _released)
            : _pose < 1f ? ("bow_ready", _pose * PoseSeconds)
            : _clips.TryGetValue("bow_nock", out var nock) && _nocking < nock.Length ? ("bow_nock", _nocking)
            : Charge < 1f ? ("bow_draw", Charge * DrawClipSeconds)
            : ("bow_hold", _breath % 2.4);
        if (_clips.TryGetValue(clip, out var animation))
        {
            Play(animation, time, share);
        }

        // Mirando in alto o in basso si piega il busto dalla vita.
        var upper = new Basis(Vector3.Right, Mathf.Clamp(pitch, -MostBend, MostBend));
        var torso = _skeleton.FindBone("torso");
        var parent = _skeleton.GetBoneGlobalPose(_skeleton.GetBoneParent(torso)).Basis.GetRotationQuaternion();
        var now = _skeleton.GetBoneGlobalPose(torso).Basis.GetRotationQuaternion();
        _skeleton.SetBonePoseRotation(torso, parent.Inverse() * (upper.GetRotationQuaternion() * now));

        // L'arco in piedi nella mano sinistra, la cocca nella mano destra.
        var space = _skeleton.GlobalTransform;
        var hand = _skeleton.GetBoneGlobalPose(_skeleton.FindBone("hand_l"));
        var upright = new Transform3D(aim * new Basis(Vector3.Right, Vector3.Back, Vector3.Down), hand * new Vector3(0f, -GripLength, 0f));
        bow.GlobalTransform = bow.GlobalTransform.InterpolateWith(space * upright, share);
        var fingers = _skeleton.GetBoneGlobalPose(_skeleton.FindBone("hand_r")) * new Vector3(0f, -GripLength, 0f);
        var (low, high) = Flex(bow);
        var held = IsHeld ? space * fingers : (low + high) / 2f;
        Stretch(_lowString, low, held);
        Stretch(_highString, high, held);
        var way = (bow.GlobalPosition - held).Normalized();
        _arrow.GlobalTransform = new Transform3D(Basis.LookingAt(way, Vector3.Up), held);
    }

    // Più la corda è tesa, più i flettenti si piegano verso chi tira; al rilascio tornano dritti di colpo.
    private (Vector3 Low, Vector3 High) Flex(Node3D bow)
    {
        var drawn = IsHeld ? 1f - ((1f - Charge) * (1f - Charge)) : 0f;
        _flex = drawn >= _flex ? drawn : Mathf.MoveToward(_flex, drawn, (float)GetProcessDeltaTime() / FlexBackSeconds);
        if (bow.FindChild("Skeleton3D", true, false) is not Skeleton3D wood)
        {
            return (bow.GlobalTransform * LowTip, bow.GlobalTransform * HighTip);
        }

        var angle = Mathf.DegToRad(MostFlex * _flex);
        foreach (var (name, sign) in new[] { ("flesso_alto_1", 1f), ("flesso_alto_2", 1f), ("flesso_basso_1", -1f), ("flesso_basso_2", -1f) })
        {
            if (wood.FindBone(name) is var bone and >= 0)
            {
                wood.SetBonePoseRotation(bone, new Quaternion(Vector3.Right, sign * angle));
            }
        }

        Vector3 Tip(string name, Vector3 local, Vector3 rest) =>
            wood.FindBone(name) is var bone and >= 0 ? wood.GlobalTransform * wood.GetBoneGlobalPose(bone) * local : bow.GlobalTransform * rest;
        return (Tip("flesso_basso_2", LowTipInLimb, LowTip), Tip("flesso_alto_2", HighTipInLimb, HighTip));
    }

    // Dalla vita in su la posa della clip; bacino e gambe li gira il passo (Stance), che cammina.
    private void Play(Animation animation, double time, float share)
    {
        for (var track = 0; track < animation.GetTrackCount(); track++)
        {
            var name = animation.TrackGetPath(track).GetConcatenatedSubNames();
            var bone = _skeleton.FindBone(name);
            if (bone < 0 || name.StartsWith("thigh", System.StringComparison.Ordinal) || name.StartsWith("shin", System.StringComparison.Ordinal) || name.StartsWith("foot", System.StringComparison.Ordinal) || name == "pelvis")
            {
                continue;
            }

            if (animation.TrackGetType(track) == Animation.TrackType.Rotation3D)
            {
                var now = _skeleton.GetBonePoseRotation(bone);
                _skeleton.SetBonePoseRotation(bone, now.Normalized().Slerp(animation.RotationTrackInterpolate(track, time).Normalized(), share));
            }
        }
    }

    private static void Stretch(MeshInstance3D stick, Vector3 from, Vector3 to)
    {
        var way = to - from;
        var up = Mathf.Abs(way.Normalized().Y) > 0.99f ? Vector3.Right : Vector3.Up;
        stick.GlobalTransform = new Transform3D(Basis.LookingAt(way, up) * Basis.FromScale(new Vector3(1f, 1f, way.Length())), (from + to) / 2f);
    }

    private static MeshInstance3D Stick(float thick, Color color) => new()
    {
        Mesh = new BoxMesh { Size = new Vector3(thick, thick, 1f), Material = new StandardMaterial3D { AlbedoColor = color, Roughness = 1f } },
    };
}
