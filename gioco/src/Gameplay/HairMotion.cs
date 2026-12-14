using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Sanzen.Gameplay;

/// <summary>
/// I capelli lunghi che cadono (SNZ-145, ARCHITETTURA §7.4): le molle sono quelle di Godot (<see cref="SpringBoneSimulator3D"/>), con
/// le capsule del corpo nella scena <c>hair_motion.tscn</c>, dove stanno anche tutte le regolazioni. Solo aspetto, uguale per ogni
/// personaggio e senza rete; la mette <see cref="Wardrobe"/> sullo scheletro di chi ha una capigliatura con le ossa sue.
/// <para>Qui c'è solo ciò che le molle non sanno: verso dove cadono (a piombo, come sono disegnati, comunque si pieghi la testa), che
/// velocità sentono (mai più di <see cref="MostSpeed"/>, e nessuna in uno spostamento), e quando si fermano.</para>
/// </summary>
public partial class HairMotion : SpringBoneSimulator3D
{
    /// <summary>Il nome del nodo sotto lo scheletro del corpo.</summary>
    public const string NodeName = "HairMotion";

    /// <summary>Con che cosa comincia il nome delle ossa dei capelli: <c>hair_‹pezzo›_‹n›</c>, la prima figlia della testa.</summary>
    public const string BonePrefix = "hair_";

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
    private Skeleton3D _skeleton = null!;
    private Node3D _center = null!;
    private int _head;
    private int _torso;
    private int _pelvis;
    private float _visibleDistance;
    private float _backDepth;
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
    /// ognuna con quanto è spesso il suo pezzo dalla parte del corpo, in metri del modello.
    /// </summary>
    public void Wear(Skeleton3D skeleton, IReadOnlyDictionary<int, float> bones, float visibleDistance)
    {
        ArgumentNullException.ThrowIfNull(skeleton);
        ArgumentNullException.ThrowIfNull(bones);
        (_skeleton, _visibleDistance, _head) = (skeleton, visibleDistance, skeleton.FindBone("head"));
        (_torso, _pelvis) = (skeleton.FindBone("torso"), skeleton.FindBone("pelvis"));
        Active = false; // finché _Process non ha messo il centro al suo posto

        // Dello spostamento di una forma Godot toglie la scala dello scheletro, e dei raggi no.
        foreach (var (shape, onBone) in _shapes)
        {
            shape.PositionOffset = onBone.Origin * skeleton.Transform.Basis.Scale * skeleton.GetParentNode3D().Transform.Basis.Scale;
            shape.RotationOffset = onBone.Basis.GetRotationQuaternion();
        }

        _roots.Clear();
        _roots.AddRange(bones.Keys.Where(bone => skeleton.GetBoneParent(bone) == _head).Select(bone => new Root(bone, skeleton.GetBoneRest(bone).Origin, 0f, 0f, 0f)));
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
            var most = 0f;
            SetRootBone(chain, _roots[chain].Bone);
            SetEndBone(chain, end);
            SetIndividualConfig(chain, true);
            for (var joint = 0; joint < GetJointCount(chain); joint++)
            {
                // La punta di ogni osso sta discosta quanto è spesso il pezzo; ma non più di com'è disegnata, se no da fermi si sposterebbe.
                var tip = joint + 1 < GetJointCount(chain) ? GetJointBone(chain, joint + 1) : end;
                var room = skeleton.GetBoneGlobalRest(tip).Origin.Z - _backDepth;
                SetJointStiffness(chain, joint, Stiffness);
                SetJointDrag(chain, joint, Drag);
                var thickness = Mathf.Min(bones[GetJointBone(chain, joint)] + Margin, room);
                SetJointRadius(chain, joint, thickness);
                most = Mathf.Max(most, thickness);
                SetJointGravity(chain, joint, 0f);
            }

            _roots[chain] = _roots[chain] with { Length = drawn.Length(), Slope = Mathf.Atan2(drawn.Z, -drawn.Y), Thickness = Mathf.Min(most, skeleton.GetBoneGlobalRest(end).Origin.Z - _backDepth) };
            SetEnableAllChildCollisions(chain, true);
            SetCenterFrom(chain, CenterFrom.Node);
            SetCenterNode(chain, "Center");
        }

        _isFresh = true;
    }

    /// <summary>
    /// Le forme che le molle non vedono dove la scena le mette sul loro osso, per posto o per verso. Si chiede quando lo scheletro è
    /// aggiornato (<c>SkeletonUpdated</c>), dopo che le molle hanno girato.
    /// </summary>
    public IEnumerable<string> LostShapes() => _shapes
        .Where(one => one.OnBone.IsEqualApprox(Transform3D.Identity) || !IsNear(_skeleton.GetBoneGlobalPose(_skeleton.FindBone(one.Shape.BoneName)).AffineInverse() * one.Shape.Transform, one.OnBone))
        .Select(one => one.Shape.Name.ToString());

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

        _backDepth = GetNode<Node3D>("Back").Transform.Origin.Z;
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
        foreach (var (bone, place, length, slope, thickness) in _roots)
        {
            var root = head * place;
            var lean = bow - Mathf.Asin(Mathf.Clamp(((root - onBack).Dot(behind) - thickness) / length, -1f, 1f));
            var (down, aft) = (root.Y - skirt.Y, (skirt - root).Dot(upright * Vector3.Back));
            var far = Mathf.Sqrt((down * down) + (aft * aft));
            if (down > 0f && far < length)
            {
                lean = Mathf.Max(lean, Mathf.Atan2(aft, down) + Mathf.Asin(Mathf.Min(1f, thickness / far)));
            }

            lean += Mathf.Max(0f, bow) * OpenShare;
            var opened = lean > slope ? upright * new Quaternion(Vector3.Left, lean - slope) : upright;
            root.Y = Mathf.Max(root.Y, AboveFloor);
            _skeleton.SetBonePosePosition(bone, toHead * root);
            var room = (root.Y - AboveFloor) / length;
            var hung = room < 1f ? upright * new Quaternion(aside, Mathf.Acos(Mathf.Max(0f, room))) : opened;
            _skeleton.SetBonePoseRotation(bone, inHead * hung);
        }
    }

    // Un pezzo che cade: l'osso da cui pende, dove sta sulla testa, quanto è lungo, di quanto è disegnato in fuori e quanto è spesso.
    private readonly record struct Root(int Bone, Vector3 InHead, float Length, float Slope, float Thickness);
}
