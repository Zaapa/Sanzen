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

    private readonly List<(int Bone, Vector3 InHead, float Length)> _roots = [];
    private Skeleton3D _skeleton = null!;
    private Node3D _center = null!;
    private int _head;
    private float _visibleDistance;
    private Vector3 _lastPosition;
    private bool _isFresh = true;

    /// <summary>Quanto forte tornano a piombo, in metri al secondo.</summary>
    [Export]
    public float Stiffness { get; set; }

    /// <summary>Quanto l'aria li frena, da 0 a 1: di più, e restano più indietro.</summary>
    [Export]
    public float Drag { get; set; }

    /// <summary>Quanto è grosso un pezzo contro il corpo, in metri del modello.</summary>
    [Export]
    public float Radius { get; set; }

    /// <summary>La velocità più alta che sentono, in metri al secondo: in un dash non partono per aria.</summary>
    [Export]
    public float MostSpeed { get; set; }

    /// <summary>Quanto sopra il pavimento stanno almeno l'attaccatura e la punta, in metri del modello: conta per chi è a terra.</summary>
    [Export]
    public float AboveFloor { get; set; }

    /// <summary>
    /// Da ora muove le ossa dei capelli di <paramref name="skeleton"/>, che è il suo genitore: solo quelle di <paramref name="bones"/>.
    /// </summary>
    public void Wear(Skeleton3D skeleton, IReadOnlyCollection<int> bones, float visibleDistance)
    {
        ArgumentNullException.ThrowIfNull(skeleton);
        ArgumentNullException.ThrowIfNull(bones);
        (_skeleton, _visibleDistance, _head) = (skeleton, visibleDistance, skeleton.FindBone("head"));
        _roots.Clear();
        _roots.AddRange(bones.Where(bone => skeleton.GetBoneParent(bone) == _head).Select(bone => (bone, skeleton.GetBoneRest(bone).Origin, 0f)));
        SettingCount = 0;
        SettingCount = _roots.Count;
        for (var chain = 0; chain < _roots.Count; chain++)
        {
            var end = _roots[chain].Bone;
            for (var next = true; next;)
            {
                next = false;
                foreach (var bone in bones)
                {
                    if (skeleton.GetBoneParent(bone) == end)
                    {
                        (end, next) = (bone, true);
                        break;
                    }
                }
            }

            _roots[chain] = _roots[chain] with { Length = skeleton.GetBoneGlobalRest(end).Origin.DistanceTo(skeleton.GetBoneGlobalRest(_roots[chain].Bone).Origin) };
            SetRootBone(chain, _roots[chain].Bone);
            SetEndBone(chain, end);
            SetStiffness(chain, Stiffness);
            SetDrag(chain, Drag);
            SetRadius(chain, Radius);
            SetGravity(chain, 0f);
            SetEnableAllChildCollisions(chain, true);
            SetCenterFrom(chain, CenterFrom.Node);
            SetCenterNode(chain, "Center");
        }

        _isFresh = true;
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

        // Il centro va via col corpo per la parte di velocità che i capelli non devono sentire.
        if (speed > MostSpeed)
        {
            _center.GlobalPosition += step * (1f - (MostSpeed / speed));
        }
    }

    // A riposo ogni pezzo è a piombo; la testa che si piega sposta l'attaccatura, non il verso in cui cadono. Girando, girano con lei.
    // Con la testa vicina al pavimento non c'è posto: si stendono, indietro se è supino e in avanti se è prono.
    private void Hang()
    {
        var head = _skeleton.GetBoneGlobalPose(_head);
        var (turn, toHead) = (head.Basis.GetRotationQuaternion(), head.AffineInverse());
        var upright = new Quaternion(0f, turn.Y, 0f, turn.W);
        upright = upright.LengthSquared() < 0.01f ? Quaternion.Identity : upright.Normalized();
        var inHead = turn.Inverse();
        var aside = (upright * Vector3.Back).Dot(head.Basis.Y) < 0f ? Vector3.Right : Vector3.Left;
        foreach (var (bone, place, length) in _roots)
        {
            var root = head * place;
            root.Y = Mathf.Max(root.Y, AboveFloor);
            _skeleton.SetBonePosePosition(bone, toHead * root);
            var room = (root.Y - AboveFloor) / length;
            var hung = room < 1f ? upright * new Quaternion(aside, Mathf.Acos(Mathf.Max(0f, room))) : upright;
            _skeleton.SetBonePoseRotation(bone, inHead * hung);
        }
    }
}
