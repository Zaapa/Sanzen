using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Sanzen.Gameplay;

/// <summary>
/// I capelli lunghi che cadono (SNZ-145, ARCHITETTURA §7.4): le molle sono quelle di Godot (<see cref="SpringBoneSimulator3D"/>), con
/// le capsule del corpo nella scena <c>hair_motion.tscn</c>, dove stanno anche tutte le regolazioni. Solo aspetto, uguale per ogni
/// personaggio e senza rete; la mette <see cref="Wardrobe"/> sullo scheletro di chi ha una capigliatura con le ossa sue.
/// <para>Anche una barba lunga cade (SNZ-151), con le ossa <c>hair_beard_‹n›</c>: sta davanti, e si appoggia al petto invece che alla schiena.</para>
/// <para>Qui c'è solo ciò che le molle non sanno: verso dove cadono (a piombo, come sono disegnati, comunque si pieghi la testa), che
/// velocità sentono (mai più di <see cref="MostSpeed"/>, e nessuna in uno spostamento), e quando si fermano.</para>
/// </summary>
public partial class HairMotion : SpringBoneSimulator3D
{
    /// <summary>Il nome del nodo sotto lo scheletro del corpo.</summary>
    public const string NodeName = "HairMotion";

    /// <summary>Con che cosa comincia il nome delle ossa dei capelli: <c>hair_‹pezzo›_‹n›</c>, la prima figlia della testa.</summary>
    public const string BonePrefix = "hair_";

    /// <summary>Con che cosa comincia il nome delle ossa di una barba, che cade davanti.</summary>
    public const string BeardPrefix = BonePrefix + "beard_";

    // Dopo l'animatore, che mette in posa la testa.
    private const int AfterTheAnimator = 101;

    // Più veloce di così, in metri al secondo, non è un movimento: è un viaggio, una rinascita o una correzione.
    private const float JumpSpeed = 40f;

    // Dietro la camera di più di tanto, in metri, non se ne vede neanche un pezzo.
    private const float BehindCamera = 2f;

    // L'orlo più sporgente sul bacino, dal suo perno: la falda della tunica (§7.4, «Misure»), in metri del modello.
    private static readonly Vector3 SkirtEdge = new(0f, 4f / 16f, 3f / 16f);

    private readonly List<Root> _roots = [];
    private readonly List<(SpringBoneCollision3D Shape, Transform3D OnBone)> _shapes = [];
    private readonly List<(SpringBoneCollision3D Shape, Transform3D OnBone)> _ofClass = [];
    private readonly List<SpringBoneCollision3D> _felt = [];
    private Skeleton3D _skeleton = null!;
    private PackedScene? _supports;
    private IReadOnlyDictionary<int, HairShape> _bones = new Dictionary<int, HairShape>();
    private Node3D _center = null!;
    private Node3D _trunk = null!;
    private int _head;
    private int _torso;
    private int _pelvis;
    private float _visibleDistance;
    private float _backDepth;
    private float _chestDepth;
    private Vector3 _lastPosition;
    private bool _isFresh = true;

    /// <summary>Quanto forte tornano a piombo, in metri al secondo.</summary>
    [Export]
    public float Stiffness { get; set; }

    /// <summary>Quanto l'aria li frena, da 0 a 1: di più, e restano più indietro.</summary>
    [Export]
    public float Drag { get; set; }

    /// <summary>La velocità più alta che sentono, in metri al secondo: in un dash non partono per aria.</summary>
    [Export]
    public float MostSpeed { get; set; }

    /// <summary>Quanto posto lasciano fra loro e la schiena, in metri del modello.</summary>
    [Export]
    public float Margin { get; set; }

    /// <summary>Di quanto si aprono sopra la schiena di chi si china, in parte dell'angolo a cui si china.</summary>
    [Export]
    public float OpenShare { get; set; }

    /// <summary>Quanto sopra il pavimento stanno almeno l'attaccatura e la punta, in metri del modello: conta per chi è a terra.</summary>
    [Export]
    public float AboveFloor { get; set; }

    /// <summary>
    /// Da ora muove le ossa dei capelli di <paramref name="skeleton"/>, che è il suo genitore: solo quelle di <paramref name="bones"/>,
    /// ognuna con la misura del suo pezzo.
    /// </summary>
    public void Wear(Skeleton3D skeleton, IReadOnlyDictionary<int, HairShape> bones, float visibleDistance)
    {
        ArgumentNullException.ThrowIfNull(skeleton);
        ArgumentNullException.ThrowIfNull(bones);
        (_skeleton, _visibleDistance, _head) = (skeleton, visibleDistance, skeleton.FindBone("head"));
        (_torso, _pelvis) = (skeleton.FindBone("torso"), skeleton.FindBone("pelvis"));
        _bones = bones;
        Active = false; // finché _Process non ha messo il centro al suo posto
        PutOnBones(_shapes);
        PutOnBones(_ofClass);
        _roots.Clear();
        _roots.AddRange(bones.Keys.Where(bone => skeleton.GetBoneParent(bone) == _head).Select(bone => new Root(bone, skeleton.GetBoneRest(bone).Origin, 0f, 0f, 0f, skeleton.GetBoneName(bone).StartsWith(BeardPrefix, StringComparison.Ordinal))));
        SettingCount = 0;
        SettingCount = _roots.Count;
        for (var chain = 0; chain < _roots.Count; chain++)
        {
            var end = _roots[chain].Bone;
            for (var next = true; next;)
            {
                next = false;
                foreach (var bone in bones.Keys)
                {
                    if (skeleton.GetBoneParent(bone) == end)
                    {
                        (end, next) = (bone, true);
                        break;
                    }
                }
            }

            var drawn = skeleton.GetBoneGlobalRest(end).Origin - skeleton.GetBoneGlobalRest(_roots[chain].Bone).Origin;
            var (isBeard, most) = (_roots[chain].IsBeard, 0f);
            SetRootBone(chain, _roots[chain].Bone);
            SetEndBone(chain, end);
            SetIndividualConfig(chain, true);
            for (var joint = 0; joint < GetJointCount(chain); joint++)
            {
                // La punta di ogni osso sta discosta quanto è spesso il pezzo; ma non più di com'è disegnata, se no da fermi si sposterebbe.
                var tip = joint + 1 < GetJointCount(chain) ? GetJointBone(chain, joint + 1) : end;
                var room = Room(tip, isBeard);
                SetJointStiffness(chain, joint, Stiffness);
                SetJointDrag(chain, joint, Drag);
                var thickness = Mathf.Min(bones[GetJointBone(chain, joint)].Thickness + Margin, room);
                SetJointRadius(chain, joint, thickness);
                most = Mathf.Max(most, thickness);
                SetJointGravity(chain, joint, 0f);
            }

            _roots[chain] = _roots[chain] with { Length = drawn.Length(), Slope = Mathf.Atan2(isBeard ? -drawn.Z : drawn.Z, -drawn.Y), Thickness = Mathf.Min(most, Room(end, isBeard)) };
            SetEnableAllChildCollisions(chain, false);
            SetCenterFrom(chain, CenterFrom.Node);
            SetCenterNode(chain, "Center");
        }

        LeanOnlyOnWhatIsThere();
        _isFresh = true;

        float Room(int bone, bool isBeard) => isBeard ? _chestDepth - skeleton.GetBoneGlobalRest(bone).Origin.Z : skeleton.GetBoneGlobalRest(bone).Origin.Z - _backDepth;
    }

    /// <summary>
    /// Da ora i capelli si appoggiano anche a <paramref name="supports"/>, le forme dei pezzi della classe (SNZ-153), al posto di quelle
    /// della classe di prima; <c>null</c> se non ne ha. Le dà <see cref="ClassOutfits"/>. Si chiama dopo <see cref="Wear"/>.
    /// </summary>
    public void LeanOn(PackedScene? supports)
    {
        if (supports == _supports)
        {
            return;
        }

        _supports = supports;
        foreach (var (shape, _) in _ofClass)
        {
            RemoveChild(shape);
            shape.QueueFree();
        }

        _ofClass.Clear();
        if (supports?.Instantiate() is { } source)
        {
            foreach (var shape in source.GetChildren().OfType<SpringBoneCollision3D>())
            {
                source.RemoveChild(shape);
                shape.Owner = null;
                _ofClass.Add((shape, shape.Transform));
                AddChild(shape);
                MoveChild(shape, _trunk.GetIndex()); // se non c'è posto per tutte vince l'ultima: il tronco, poi i pezzi della classe, poi le braccia
            }

            source.Free();
        }

        PutOnBones(_ofClass);
        LeanOnlyOnWhatIsThere();
        _isFresh = true;
    }

    /// <summary>Quante forme della classe ha adesso.</summary>
    public int ClassShapes => _ofClass.Count;

    /// <summary>
    /// Le forme che le molle non vedono dove la scena le mette sul loro osso, per posto o per verso. Si chiede quando lo scheletro è
    /// aggiornato (<c>SkeletonUpdated</c>), dopo che le molle hanno girato.
    /// </summary>
    public IEnumerable<string> LostShapes() => _shapes.Concat(_ofClass)
        .Where(one => one.OnBone.IsEqualApprox(Transform3D.Identity) || !IsNear(_skeleton.GetBoneGlobalPose(_skeleton.FindBone(one.Shape.BoneName)).AffineInverse() * one.Shape.Transform, one.OnBone))
        .Select(one => one.Shape.Name.ToString());

    // Un HairPress tiene giù solo le ciocche che gli passano sotto: le altre non lo sentono. E un piano non ha fine: chi cade dietro non
    // sente quelli voltati in avanti, che sono il petto, e una barba non sente quelli voltati indietro, che sono la schiena.
    private void LeanOnlyOnWhatIsThere()
    {
        for (var chain = 0; chain < SettingCount; chain++)
        {
            var (left, right) = (float.PositiveInfinity, float.NegativeInfinity);
            for (var joint = 0; joint < GetJointCount(chain); joint++)
            {
                if (_bones.TryGetValue(GetJointBone(chain, joint), out var shape))
                {
                    (left, right) = (Mathf.Min(left, shape.Left), Mathf.Max(right, shape.Right));
                }
            }

            var isBeard = _roots[chain].IsBeard;
            _felt.Clear();
            foreach (var shape in GetChildren().OfType<SpringBoneCollision3D>())
            {
                var isFelt = shape switch
                {
                    HairPress press => !isBeard && right > press.Left && left < press.Right,
                    SpringBoneCollisionPlane3D => Facing(shape) == 0 || Facing(shape) < 0 == isBeard,
                    _ => true,
                };
                if (isFelt)
                {
                    _felt.Add(shape);
                }
            }

            // Quelle che sente, una per una, nell'ordine dei figli: di più esclusioni Godot ne segue una sola.
            SetCollisionCount(chain, 0);
            SetCollisionCount(chain, _felt.Count);
            for (var index = 0; index < _felt.Count; index++)
            {
                SetCollisionPath(chain, index, GetPathTo(_felt[index]));
            }
        }

        // Verso dove guarda un piano: 1 indietro, -1 in avanti, 0 né l'uno né l'altro, come il pavimento.
        int Facing(SpringBoneCollision3D plane) => Mathf.RoundToInt(_shapes.Concat(_ofClass).FirstOrDefault(one => one.Shape == plane).OnBone.Basis.Y.Z);
    }

    // Dello spostamento di una forma Godot toglie la scala dello scheletro, e dei raggi no.
    private void PutOnBones(List<(SpringBoneCollision3D Shape, Transform3D OnBone)> shapes)
    {
        foreach (var (shape, onBone) in shapes)
        {
            shape.PositionOffset = onBone.Origin * _skeleton.Transform.Basis.Scale * _skeleton.GetParentNode3D().Transform.Basis.Scale;
            shape.RotationOffset = onBone.Basis.GetRotationQuaternion();
        }
    }

    private static bool IsNear(Transform3D one, Transform3D other) =>
        one.Origin.DistanceTo(other.Origin) < 0.01f && one.Basis.X.DistanceTo(other.Basis.X) + one.Basis.Y.DistanceTo(other.Basis.Y) < 0.05f;

    public override void _Notification(int what)
    {
        if (what != NotificationSceneInstantiated)
        {
            return;
        }

        // Dove sta ogni forma sul suo osso lo dice la sua trasformata nella scena. position_offset e rotation_offset no: finché non c'è uno
        // scheletro Godot non li salva, e nel gioco esportato le forme starebbero tutte sui perni (SNZ-145).
        foreach (var shape in GetChildren().OfType<SpringBoneCollision3D>().Where(shape => shape.BoneName != string.Empty))
        {
            _shapes.Add((shape, shape.Transform));
            if (shape.Transform.IsEqualApprox(Transform3D.Identity))
            {
                GD.PushError($"[capelli] {shape.Name} non dice dove sta su {shape.BoneName}: i capelli entrerebbero nel corpo");
            }
        }

        _trunk = GetNode<Node3D>("Pelvis");
        _backDepth = GetNode<Node3D>("Back").Transform.Origin.Z;
        _chestDepth = GetNode<Node3D>("Chest").Transform.Origin.Z;
    }

    public override void _Ready()
    {
        ProcessPriority = AfterTheAnimator;
        _center = GetNode<Node3D>("Center");
        _isFresh = true;
    }

    public override void _Process(double delta)
    {
        if (_roots.Count == 0 || delta <= 0 || GetViewport().GetCamera3D() is not { } camera)
        {
            Active = false;
            return;
        }

        // Lontano restano a piombo, senza molle; dietro la camera niente.
        var (position, eye) = (_skeleton.GlobalPosition, camera.GlobalTransform);
        var away = position - eye.Origin;
        if (!_skeleton.IsVisibleInTree() || away.Dot(eye.Basis.Z) > BehindCamera)
        {
            Active = false;
            return;
        }

        Hang();
        var isNear = away.LengthSquared() <= _visibleDistance * _visibleDistance;
        var step = position - _lastPosition;
        var speed = step.Length() / (float)delta;
        _lastPosition = position;
        if (!isNear)
        {
            Active = false;
            return;
        }

        if (_isFresh || !Active || speed > JumpSpeed)
        {
            // Come se fosse fermo lì da sempre. Il centro ha la scala dello scheletro: le molle contano in unità del modello.
            (_isFresh, Active) = (false, true);
            _center.GlobalTransform = new Transform3D(Basis.FromScale(_skeleton.GlobalBasis.Scale), position);
            Reset();
            return;
        }

        // Il centro va via col corpo per la parte di velocità che i capelli non devono sentire: quella oltre il massimo, quella che li
        // butterebbe contro la schiena (andando all'indietro) e due terzi di quella di lato, che li butterebbe sulle braccia.
        var (back, side) = (_skeleton.GlobalBasis.Z.Normalized(), _skeleton.GlobalBasis.X.Normalized());
        var felt = step - (back * Mathf.Max(0f, step.Dot(back))) - (side * step.Dot(side) * 2f / 3f);
        _center.GlobalPosition += step - felt.LimitLength(MostSpeed * (float)delta);
    }

    // A riposo ogni pezzo è a piombo; la testa che si piega sposta l'attaccatura, non il verso in cui cadono. Stanno girati come la schiena su cui si appoggiano.
    // Con la testa vicina al pavimento non c'è posto: si stendono, indietro se è supino e in avanti se è prono.
    private void Hang()
    {
        var head = _skeleton.GetBoneGlobalPose(_head);
        var (turn, toHead) = (head.Basis.GetRotationQuaternion(), head.AffineInverse());
        var torso = _skeleton.GetBoneGlobalPose(_torso);
        var back = torso.Basis.GetRotationQuaternion();
        var upright = new Quaternion(0f, back.Y, 0f, back.W);
        upright = upright.LengthSquared() < 0.01f ? Quaternion.Identity : upright.Normalized();
        var inHead = turn.Inverse();
        var aside = (upright * Vector3.Back).Dot(head.Basis.Y) < 0f ? Vector3.Right : Vector3.Left;

        // La schiena, di quanto si china, e l'orlo di ciò che sta sul bacino: chi si piega in avanti ha i capelli stesi sopra, non a piombo.
        var (behind, onBack) = (torso.Basis.Z, torso * new Vector3(0f, 0f, _backDepth));
        var bow = Mathf.Atan2(behind.Y, new Vector2(behind.X, behind.Z).Length());
        var skirt = _skeleton.GetBoneGlobalPose(_pelvis) * SkirtEdge;
        foreach (var (bone, place, length, slope, thickness, isBeard) in _roots)
        {
            var root = head * place;
            if (isBeard)
            {
                // Come i capelli, a specchio: è chi si piega indietro che ha la barba stesa sul petto.
                var chest = torso * new Vector3(0f, 0f, _chestDepth);
                HangAt(bone, root, length, -bow - Mathf.Asin(Mathf.Clamp(((chest - root).Dot(behind) - thickness) / length, -1f, 1f)) + (Mathf.Max(0f, -bow) * OpenShare), slope, Vector3.Right, Vector3.Right);
                continue;
            }

            var lean = bow - Mathf.Asin(Mathf.Clamp(((root - onBack).Dot(behind) - thickness) / length, -1f, 1f));
            var (down, aft) = (root.Y - skirt.Y, (skirt - root).Dot(upright * Vector3.Back));
            var far = Mathf.Sqrt((down * down) + (aft * aft));
            if (down > 0f && far < length)
            {
                lean = Mathf.Max(lean, Mathf.Atan2(aft, down) + Mathf.Asin(Mathf.Min(1f, thickness / far)));
            }

            HangAt(bone, root, length, lean + (Mathf.Max(0f, bow) * OpenShare), slope, Vector3.Left, aside);
        }

        void HangAt(int bone, Vector3 root, float length, float lean, float slope, Vector3 away, Vector3 alongFloor)
        {
            var opened = lean > slope ? upright * new Quaternion(away, lean - slope) : upright;
            root.Y = Mathf.Max(root.Y, AboveFloor);
            _skeleton.SetBonePosePosition(bone, toHead * root);
            var room = (root.Y - AboveFloor) / length;
            var hung = room < 1f ? upright * new Quaternion(alongFloor, Mathf.Acos(Mathf.Max(0f, room))) : opened;
            _skeleton.SetBonePoseRotation(bone, inHead * hung);
        }
    }

    // Un pezzo che cade: l'osso da cui pende, dove sta sulla testa, quanto è lungo, di quanto è disegnato in fuori, quanto è spesso, e se è una barba.
    private readonly record struct Root(int Bone, Vector3 InHead, float Length, float Slope, float Thickness, bool IsBeard);
}

/// <summary>La misura del pezzo di capelli di un osso, letta dalla sua mesh, in metri del modello.</summary>
/// <param name="Thickness">Quanto sporge dal perno verso il corpo.</param>
/// <param name="Left">Da dove comincia, lungo x, com'è disegnato.</param>
/// <param name="Right">Dove finisce.</param>
public readonly record struct HairShape(float Thickness, float Left, float Right);
