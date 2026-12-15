using System.Collections.Generic;
using Godot;
using Sanzen.Core.Rules.Combat;
using Sanzen.World;

namespace Sanzen.Gameplay;

/// <summary>
/// DEMO del tiro con l'arco (SNZ-20), solo su questo PC e senza danno. Tenendo l'attacco l'arciere si mette di fianco, col braccio dell'arco teso verso la
/// mira e l'altro che tira la corda; rilasciando, la freccia parte. La posa si fa qui coi conti, sopra quella dell'animatore: le animazioni vere
/// sono ancora da fare. Le misure sono in unità del modello diviso 16, nello spazio dello scheletro: avanti è -Z.
/// </summary>
public partial class BowAim : Node
{
    private const float PoseSeconds = 0.8f; // quanto dura bow_ready
    private const float ChargeSeconds = 0.8f;
    private const float LeastCharge = 0.2f;
    private const float FollowSeconds = 0.25f;
    private const float TorsoTurn = -64f; // il bacino di bow_hold (SNZ-163)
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
    private const float StuckSeconds = 10f;
    private const float LostSeconds = 8f;
    private const float Gravity = 9.8f;
    private const float Bite = 0.12f;

    // Gli estremi della corda nello spazio dell'arco.
    private static readonly Vector3 LowTip = new(0f, 0.2408f, 0.688f);
    private static readonly Vector3 HighTip = new(0f, 0.2822f, -0.906f);

    // I flettenti dell'arco (SNZ-163): le ossa, e la punta dove si aggancia la corda, nel secondo segmento di ogni lato.
    private const float MostFlex = 15f;
    private const float FlexBackSeconds = 0.09f;
    private static readonly Vector3 HighTipInLimb = new(0f, 0.25098f, -0.375f);
    private static readonly Vector3 LowTipInLimb = new(0f, 0.20959f, 0.25006f);
    private float _flex;

    private readonly List<Flight> _flying = [];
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
        // Le animazioni disegnate del tiro (SNZ-163), lette dalla stessa scena da cui le prende l'animatore.
        if (_player.Animator.Animations?.Instantiate<Node3D>() is { } source)
        {
            if (source.GetNodeOrNull<AnimationPlayer>("AnimationPlayer") is { } player)
            {
                foreach (var name in new[] { "bow_ready", "bow_draw", "bow_hold", "bow_release" })
                {
                    if (player.HasAnimation(name))
                    {
                        _clips[name] = (Animation)player.GetAnimation(name).Duplicate();
                    }
                }
            }

            source.Free();
        }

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
        (_released, _breath) = (_released + delta, _breath + delta);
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
        var share = Mathf.Clamp(_pose * 4f, 0f, 1f);
        var pitch = GetViewport().GetCamera3D() is ThirdPersonCamera camera ? camera.LookPitch : 0f;
        var aim = new Basis(Vector3.Right, pitch);

        // La clip del momento: mettersi in posa, tendere secondo la carica, tenere, e dopo il tiro scoccare.
        var (clip, time) = _released < 0.7 ? ("bow_release", _released)
            : _pose < 1f ? ("bow_ready", _pose * PoseSeconds)
            : Charge < 1f ? ("bow_draw", Charge * 0.8)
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

        _flying.Add(new Flight(arrow, -arrow.GlobalBasis.Z * Mathf.Lerp(SlowArrow, FastArrow, Charge)));
        camera?.Kick(0.5f + (0.7f * Charge));
        (Charge, _follow, _released) = (0f, FollowSeconds, 0);
        Shots++;
    }

    // Parte verso il punto sotto il mirino e cade per gravità, con la punta lungo la traiettoria. Si pianta in ciò che trova la punta, e segue il
    // nemico che ha colpito; se non trova niente sparisce dopo un po'.
    private void Fly(double delta)
    {
        for (var index = _flying.Count - 1; index >= 0; index--)
        {
            var flight = _flying[index];
            flight.Left -= delta;
            if (!IsInstanceValid(flight.Arrow) || flight.Left <= 0)
            {
                if (IsInstanceValid(flight.Arrow))
                {
                    flight.Arrow.QueueFree();
                }

                _flying.RemoveAt(index);
                continue;
            }

            if (!flight.IsStuck)
            {
                Step(flight, (float)delta);
            }
        }
    }

    private void Step(Flight flight, float seconds)
    {
        var arrow = flight.Arrow;
        var nock = arrow.GlobalPosition;

        // Al primo passo si guarda anche il tratto occupato dalla freccia stessa: chi tira può essere addosso a un muro.
        var from = flight.HasMoved ? nock - (arrow.GlobalBasis.Z * ArrowLength) : nock;
        nock += (flight.Velocity * seconds) + (Vector3.Down * (Gravity * seconds * seconds / 2f));
        flight.Velocity += Vector3.Down * (Gravity * seconds);
        flight.HasMoved = true;
        var way = flight.Velocity.Normalized();
        arrow.LookAtFromPosition(nock, nock + way, Mathf.Abs(way.Y) > 0.99f ? Vector3.Right : Vector3.Up);
        if (Hit(from, nock + (way * ArrowLength)) is not { } hit)
        {
            return;
        }

        (flight.IsStuck, flight.Left) = (true, StuckSeconds);
        arrow.GlobalPosition = hit.Point - (way * (ArrowLength - Bite));
        if (hit.Enemy is not null)
        {
            var place = arrow.GlobalTransform;
            arrow.Reparent(hit.Enemy);
            arrow.TopLevel = false;
            arrow.GlobalTransform = place;
        }
    }

    // Come il mirino (ThirdPersonCamera.AimPoint): fermano la freccia i nemici e le cose solide, non chi l'ha tirata né le altre aree.
    private (Vector3 Point, Node3D? Enemy)? Hit(Vector3 from, Vector3 to)
    {
        using var query = PhysicsRayQueryParameters3D.Create(from, to, ThirdPersonCamera.BodiesLayer | ThirdPersonCamera.CameraLayer);
        query.CollideWithAreas = true;
        query.HitFromInside = true;
        var crossed = new Godot.Collections.Array<Rid> { _player.GetRid() };
        while (true)
        {
            query.Exclude = crossed;
            var hit = _player.GetWorld3D().DirectSpaceState.IntersectRay(query);
            if (hit.Count == 0)
            {
                return null;
            }

            var collider = hit["collider"].AsGodotObject();
            if (collider is Hurtbox { Combatant.Team: CombatTeam.Enemies } enemy)
            {
                return (hit["position"].AsVector3(), enemy);
            }

            if (collider is not Area3D)
            {
                return (hit["position"].AsVector3(), null);
            }

            crossed.Add(hit["rid"].AsRid());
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

    private sealed class Flight(Node3D arrow, Vector3 velocity)
    {
        public Node3D Arrow { get; } = arrow;

        public Vector3 Velocity { get; set; } = velocity;

        public bool HasMoved { get; set; }

        public bool IsStuck { get; set; }

        public double Left { get; set; } = LostSeconds;
    }
}
