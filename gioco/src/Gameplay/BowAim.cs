using System.Collections.Generic;
using Godot;
using Sanzen.World;

namespace Sanzen.Gameplay;

/// <summary>
/// DEMO del tiro con l'arco (SNZ-20), solo su questo PC e senza danno. Tenendo l'attacco l'arciere si mette di fianco, col braccio dell'arco teso verso la
/// mira e l'altro che tira la corda; rilasciando, la freccia parte. La posa si fa qui coi conti, sopra quella dell'animatore: le animazioni vere
/// sono ancora da fare. Le misure sono in unità del modello diviso 16, nello spazio dello scheletro: avanti è -Z.
/// </summary>
public partial class BowAim : Node
{
    private const float PoseSeconds = 0.18f;
    private const float ChargeSeconds = 0.8f;
    private const float LeastCharge = 0.2f;
    private const float FollowSeconds = 0.25f;
    private const float TorsoTurn = -60f;
    private const float MostBend = 0.6f;

    // La linea della freccia, dalla vita: a destra del viso, all'altezza della guancia. Più vicina o più bassa, il braccio che tira entra nel petto.
    private const float LineHeight = 10.5f / 16f;
    private const float LineSide = 5.75f / 16f;
    private const float GripAhead = 10.4f / 16f;
    private const float HandAhead = 2.5f / 16f;
    private const float HandBack = 6f / 16f;
    private const float GripLength = 2.5f / 16f;
    private const float SlowArrow = 18f;
    private const float FastArrow = 55f;
    private const float ArrowLength = 1.1f;
    private const float StuckSeconds = 6f;

    // Gli estremi della corda nello spazio dell'arco.
    private static readonly Vector3 LowTip = new(0f, 0.2408f, 0.688f);
    private static readonly Vector3 HighTip = new(0f, 0.2822f, -0.906f);

    private readonly List<(Node3D Arrow, Vector3 To, float Speed, double Left)> _flying = [];
    private PlayerController _player = null!;
    private Skeleton3D _skeleton = null!;
    private Node3D _arrow = null!;
    private MeshInstance3D _lowString = null!;
    private MeshInstance3D _highString = null!;
    private float _pose;
    private float _follow;
    private bool _wasHeld;

    /// <summary>Quanto è tesa la corda, da 0 a 1.</summary>
    public float Charge { get; private set; }

    /// <summary>Quante frecce sono partite.</summary>
    public int Shots { get; private set; }

    /// <summary>Vero mentre si tiene l'attacco.</summary>
    public bool IsHeld { get; set; }

    /// <summary>Vero mentre la camera sta accanto al busto: mirando, e un attimo dopo il tiro.</summary>
    public bool IsClose => IsHeld || _follow > 0f;

    public override void _Ready()
    {
        ProcessPriority = 112; // dopo l'animatore e ciò che lo segue
        _player = GetParent<PlayerController>();
        _skeleton = _player.GetNode<Skeleton3D>("Body/Model/Skeleton3D");
        _arrow = MakeArrow();
        (_lowString, _highString) = (Stick(0.012f, new Color("d8ccb0")), Stick(0.012f, new Color("d8ccb0")));
        foreach (var node in new[] { _arrow, _lowString, _highString })
        {
            node.TopLevel = true;
            node.Visible = false;
            AddChild(node);
        }
    }

    public override void _Process(double delta)
    {
        Fly(delta);
        var seconds = (float)delta;
        var outfit = (_player.GetNode("Body") as ModularRig)?.Outfit;
        var bow = outfit is { IsDrawn: true, IsTravelling: false, Weapons.Count: > 0 } ? outfit.Weapons[0].Piece : null;
        if (_wasHeld && !IsHeld)
        {
            if (Charge >= LeastCharge && bow is not null)
            {
                Shoot();
            }
            else
            {
                Charge = 0f;
            }
        }

        _wasHeld = IsHeld;
        _follow = Mathf.Max(0f, _follow - seconds);
        _pose = Mathf.MoveToward(_pose, bow is not null && IsClose ? 1f : 0f, seconds / PoseSeconds);
        Charge = IsHeld && _pose >= 1f ? Mathf.Min(1f, Charge + (seconds / ChargeSeconds)) : IsHeld ? Charge : 0f;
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
        var share = Mathf.SmoothStep(0f, 1f, _pose);
        var pitch = GetViewport().GetCamera3D() is ThirdPersonCamera camera ? camera.LookPitch : 0f;
        var aim = new Basis(Vector3.Right, pitch);

        // Mirando in alto o in basso si piega tutto il busto dalla vita, così le braccia restano alla stessa distanza dal petto.
        var upper = new Basis(Vector3.Right, Mathf.Clamp(pitch, -MostBend, MostBend));
        var pivot = At("torso") + (upper * new Vector3(LineSide, LineHeight, 0f));
        var grip = pivot + (aim * new Vector3(0f, 0f, -GripAhead));
        var rest = pivot + (aim * new Vector3(0f, 0f, -HandAhead));
        var full = pivot + (aim * new Vector3(0f, 0f, HandBack));
        var ease = _follow > 0f ? 1f : 1f - ((1f - Charge) * (1f - Charge));
        var fingers = rest.Lerp(full, ease);

        Turn("torso", (upper * new Basis(Vector3.Up, Mathf.DegToRad(TorsoTurn))).GetRotationQuaternion(), share);
        Turn("head", upper.GetRotationQuaternion(), share);
        Reach("l", grip, upper * new Vector3(0.2f, -1f, 0f), share);
        Reach("r", fingers, upper * new Vector3(0.5f, 0.3f, 1f), share);

        // L'arco in piedi nella mano, coi flettenti in su e in giù e la corda verso chi tira.
        var space = _skeleton.GlobalTransform;
        var hand = _skeleton.GetBoneGlobalPose(_skeleton.FindBone("hand_l"));
        var upright = new Transform3D(aim * new Basis(Vector3.Right, Vector3.Back, Vector3.Down), hand * new Vector3(0f, -GripLength, 0f));
        bow.GlobalTransform = bow.GlobalTransform.InterpolateWith(space * upright, share);

        var held = IsHeld ? space * fingers : bow.GlobalTransform * ((LowTip + HighTip) / 2f);
        Stretch(_lowString, bow.GlobalTransform * LowTip, held);
        Stretch(_highString, bow.GlobalTransform * HighTip, held);
        var way = (bow.GlobalPosition - held).Normalized();
        _arrow.GlobalTransform = new Transform3D(Basis.LookingAt(way, Vector3.Up), held);
    }

    private void Shoot()
    {
        var camera = GetViewport().GetCamera3D() as ThirdPersonCamera;
        var arrow = MakeArrow();
        arrow.TopLevel = true;
        _player.GetParent().AddChild(arrow);
        arrow.GlobalTransform = _arrow.GlobalTransform;
        var to = camera?.AimPoint() ?? arrow.GlobalPosition - (arrow.GlobalBasis.Z * 30f);
        if (arrow.GlobalPosition.DistanceTo(to) > 0.05f)
        {
            arrow.LookAt(to, Vector3.Up);
        }

        _flying.Add((arrow, to, Mathf.Lerp(SlowArrow, FastArrow, Charge), StuckSeconds));
        camera?.Kick(0.5f + (0.7f * Charge));
        (Charge, _follow) = (0f, FollowSeconds);
        Shots++;
    }

    // Dritta fino al punto sotto il mirino, e ci resta piantata un po'.
    private void Fly(double delta)
    {
        for (var index = _flying.Count - 1; index >= 0; index--)
        {
            var (arrow, to, speed, left) = _flying[index];
            var stop = to + (arrow.GlobalBasis.Z * (ArrowLength * 0.85f));
            if (arrow.GlobalPosition.DistanceTo(stop) > 0.01f && (stop - arrow.GlobalPosition).Dot(-arrow.GlobalBasis.Z) > 0f)
            {
                arrow.GlobalPosition = arrow.GlobalPosition.MoveToward(stop, speed * (float)delta);
            }
            else if ((left -= delta) <= 0)
            {
                arrow.QueueFree();
                _flying.RemoveAt(index);
                continue;
            }

            _flying[index] = (arrow, to, speed, left);
        }
    }

    private Vector3 At(string bone) => _skeleton.GetBoneGlobalPose(_skeleton.FindBone(bone)).Origin;

    private void Turn(string name, Quaternion to, float share)
    {
        var bone = _skeleton.FindBone(name);
        var now = _skeleton.GetBoneGlobalPose(bone).Basis.GetRotationQuaternion();
        var parent = _skeleton.GetBoneGlobalPose(_skeleton.GetBoneParent(bone)).Basis.GetRotationQuaternion();
        _skeleton.SetBonePoseRotation(bone, parent.Inverse() * now.Slerp(to, share));
    }

    // Il braccio dalla spalla a un punto, col gomito dalla parte di `pole`. Mano e avambraccio restano dritti.
    private void Reach(string side, Vector3 to, Vector3 pole, float share)
    {
        const float upper = 3.5f / 16f;
        const float lower = 7.5f / 16f;
        var shoulder = At($"upper_arm_{side}");
        var way = to - shoulder;
        var length = Mathf.Clamp(way.Length(), lower - upper + 0.001f, lower + upper - 0.001f);
        way = way.Normalized();
        var bend = (pole - (way * pole.Dot(way))).Normalized();
        var along = ((upper * upper) - (lower * lower) + (length * length)) / (2f * length);
        var elbow = shoulder + (way * along) + (bend * Mathf.Sqrt(Mathf.Max(0f, (upper * upper) - (along * along))));
        Turn($"upper_arm_{side}", new Quaternion(Vector3.Down, (elbow - shoulder).Normalized()), share);
        var fore = new Quaternion(Vector3.Down, (shoulder + (way * length) - elbow).Normalized());
        Turn($"forearm_{side}", fore, share);
        Turn($"hand_{side}", fore, share);
    }

    private static void Stretch(MeshInstance3D stick, Vector3 from, Vector3 to)
    {
        var way = to - from;
        var up = Mathf.Abs(way.Normalized().Y) > 0.99f ? Vector3.Right : Vector3.Up;
        stick.GlobalTransform = new Transform3D(Basis.LookingAt(way, up) * Basis.FromScale(new Vector3(1f, 1f, way.Length())), (from + to) / 2f);
    }

    private static MeshInstance3D Stick(float thick, Color color, float length = 1f) => new()
    {
        Mesh = new BoxMesh { Size = new Vector3(thick, thick, length), Material = new StandardMaterial3D { AlbedoColor = color, Roughness = 1f } },
    };

    // La cocca è nell'origine, la punta davanti.
    private static Node3D MakeArrow()
    {
        var arrow = new Node3D();
        var shaft = Stick(0.024f, new Color("8a6038"), ArrowLength);
        shaft.Position = new Vector3(0f, 0f, -ArrowLength / 2f);
        var head = Stick(0.05f, new Color("9aa0a8"), 0.07f);
        head.Position = new Vector3(0f, 0f, -ArrowLength);
        arrow.AddChild(shaft);
        arrow.AddChild(head);
        foreach (var size in new[] { new Vector3(0.09f, 0.012f, 0.13f), new Vector3(0.012f, 0.09f, 0.13f) })
        {
            arrow.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = size, Material = new StandardMaterial3D { AlbedoColor = new Color("d9d2c0"), Roughness = 1f } }, Position = new Vector3(0f, 0f, -0.1f) });
        }

        return arrow;
    }
}
