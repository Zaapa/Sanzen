using System;
using System.Collections.Generic;
using Godot;
using Sanzen.Core.Common;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Rules.Characters;
using BonePose = Sanzen.Gameplay.FacePoses.BonePose;

namespace Sanzen.Gameplay;

/// <summary>
/// La faccia di un personaggio (SNZ-147, ARCHITETTURA §7.4 «La faccia»): giocatore, NPC o nemico, la stessa per tutti. Da codice o
/// da una traccia di metodo di un <c>AnimationPlayer</c> si chiamano <see cref="ShowExpression"/> e <see cref="Talk"/>; da una traccia
/// di proprietà si cambiano <see cref="Expression"/> e <see cref="Look"/>, l'espressione e lo sguardo di fondo. Vale solo su questo
/// PC: una scena che tutti guardano gira su ogni PC; ciò che decide uno solo lo dice a tutti <c>MatchFaces</c>.
/// <para>Nodo sottile: che faccia è, e quando, lo dice <see cref="FaceMotion"/>; qui le sue pose vanno sulle ossa del modulo. Chi non
/// ha il modulo della faccia accetta tutto e non fa niente. Oltre <c>face.visibleDistance</c> dalla camera, o se il corpo non si
/// vede, le ossa restano ferme e il tempo continua.</para>
/// </summary>
public partial class CharacterFace : Node
{
    /// <summary>Il nome del nodo sotto il corpo.</summary>
    public const string NodeName = "Face";

    // Di quanto si sposta la pupilla, in metri del modulo: un texel (§7.4). Di più esce dall'occhio.
    private const float LookStep = 0.03125f;

    private static readonly NodePath InBody = NodeName;
    private static readonly NodePath InCharacter = $"Body/{NodeName}";

    private FacePoses? _poses;
    private Skeleton3D? _skeleton;
    private float _visibleDistance;
    private float _browSeconds;
    private string _expression = FaceMotion.Neutral.Value;
    private FaceLook _look;
    private bool _isDead;

    // Ciò che c'è sulle ossa adesso.
    private string? _brows;
    private string? _eyes;
    private string? _mouth;
    private FaceLook _eyesLook;
    private BonePose[] _browsFrom = [];
    private BonePose[] _browsTo = [];
    private float _browsLeft;

    /// <summary>L'espressione di fondo, un ID di <c>espressioni.json</c>: quella a cui si torna. Cambiarla la mostra subito.</summary>
    [Export]
    public string Expression
    {
        get => _expression;
        set => SetResting(value, _look);
    }

    /// <summary>Dove guarda con l'espressione di fondo.</summary>
    [Export]
    public FaceLook Look
    {
        get => _look;
        set => SetResting(_expression, value);
    }

    /// <summary>Vero se è morto: occhi chiusi.</summary>
    public bool IsDead
    {
        get => _isDead;
        set
        {
            _isDead = value;
            if (Motion is not null)
            {
                Motion.IsDead = value;
            }
        }
    }

    /// <summary>Che faccia ha e per quanto; <c>null</c> finché non ha il modulo della faccia.</summary>
    public FaceMotion? Motion { get; private set; }

    /// <summary>Le azioni che le cambiano la faccia (SNZ-152); <c>null</c> finché non ha il modulo della faccia.</summary>
    public FaceActions? Actions { get; private set; }

    /// <summary>
    /// La faccia di <paramref name="character"/>: il nodo stesso, o quello del suo corpo, sia il corpo o la radice del personaggio.
    /// <c>null</c> se non ne ha una.
    /// </summary>
    public static CharacterFace? Of(Node character)
    {
        ArgumentNullException.ThrowIfNull(character);
        return character as CharacterFace ?? character.GetNodeOrNull(InBody) as CharacterFace ?? character.GetNodeOrNull(InCharacter) as CharacterFace;
    }

    /// <summary>
    /// Mostra un'espressione per <paramref name="seconds"/> secondi, e poi torna quella di prima; con 0 resta, e diventa quella di
    /// fondo. Falso se l'espressione non c'è, o se il personaggio non ha il modulo della faccia.
    /// </summary>
    public bool ShowExpression(string expression, double seconds, FaceLook look)
    {
        if (Motion is null)
        {
            return false;
        }

        if (!Motion.Show(new ExpressionId(expression), seconds, look))
        {
            GD.PushWarning($"[facce] {GetParent()?.Name}: «{expression}» per {seconds} s non si può mostrare");
            return false;
        }

        if (seconds <= 0)
        {
            (_expression, _look) = (expression, look);
        }

        return true;
    }

    /// <summary>Muove la bocca per <paramref name="seconds"/> secondi da adesso; con 0 smette.</summary>
    public void Talk(double seconds) => Motion?.Talk(seconds);

    /// <summary>È stato colpito: la faccia di dolore.</summary>
    public void Hurt() => Motion?.Hurt();

    /// <summary>Da ora muove il modulo <paramref name="module"/>, appena montato: ciò che stava facendo continua.</summary>
    public void Wear(Node3D module, FacePoses poses, ContentDb content)
    {
        ArgumentNullException.ThrowIfNull(module);
        ArgumentNullException.ThrowIfNull(content);
        _poses = poses;
        _skeleton = module.GetNode<Skeleton3D>("Skeleton3D");
        (_visibleDistance, _browSeconds) = ((float)content.Parameters.Face.VisibleDistance, (float)content.Parameters.Face.BrowSeconds);
        (_brows, _eyes, _mouth) = (null, null, null);
        if (Motion is null)
        {
            Motion = new FaceMotion(content, Random.Shared.NextDouble) { IsDead = _isDead };
            Motion.Show(new ExpressionId(_expression), 0, _look);
            Actions = new FaceActions(Motion, content.Parameters.Face);
        }

        Pose(0f);
    }

    /// <summary>
    /// Muove il modulo della faccia che la scena del corpo porta con sé su <c>socket_bocca</c> (<see cref="ModularRig.Modules"/>): i mercanti e i
    /// goblin (SNZ-150), che non si vestono. Lo monta, se non c'è ancora. Falso se il corpo non ne ha uno, o se il modulo non ha le pose.
    /// </summary>
    public bool WearOwn(ContentDb content)
    {
        ArgumentNullException.ThrowIfNull(content);
        if (GetParent() is not ModularRig body || !body.Modules.TryGetValue(Wardrobe.FaceSocket, out var scene) || scene is null)
        {
            return false;
        }

        if (body.Mounted(Wardrobe.FaceSocket) is null && body.Mount(Wardrobe.FaceSocket, scene) is { } error)
        {
            GD.PushError($"[facce] {error}");
            return false;
        }

        if (body.Mounted(Wardrobe.FaceSocket) is not { } module || FacePoses.Read(scene) is not { } poses)
        {
            return false;
        }

        Wear(module, poses, content);
        return true;
    }

    public override void _Process(double delta)
    {
        if (Motion is null)
        {
            return;
        }

        Motion.Step(delta);
        if (IsSeen())
        {
            Pose((float)delta);
        }
    }

    // Una traccia di proprietà può riscrivere lo stesso valore a ogni fotogramma: non toglie ciò che è in corso.
    private void SetResting(string expression, FaceLook look)
    {
        if (expression == _expression && look == _look)
        {
            return;
        }

        if (Motion is null)
        {
            (_expression, _look) = (expression, look);
        }
        else
        {
            ShowExpression(expression, 0, look);
        }
    }

    private bool IsSeen() =>
        _skeleton is { } skeleton && IsInstanceValid(skeleton) && skeleton.IsVisibleInTree() && GetViewport().GetCamera3D() is { } camera
        && camera.GlobalPosition.DistanceSquaredTo(skeleton.GlobalPosition) <= _visibleDistance * _visibleDistance;

    private void Pose(float seconds)
    {
        var (motion, skeleton, poses) = (Motion!, _skeleton!, _poses!);
        if (motion.Brows != _brows && poses.Brows.TryGetValue(motion.Brows, out var brows))
        {
            StartBrows(skeleton, brows, isFirst: _brows is null);
            _brows = motion.Brows;
        }

        if (_browsLeft > 0f)
        {
            MoveBrows(skeleton, seconds);
        }

        if ((motion.Eyes != _eyes || motion.Look != _eyesLook) && poses.Eyes.TryGetValue(motion.Eyes, out var eyes))
        {
            (_eyes, _eyesLook) = (motion.Eyes, motion.Look);
            Put(skeleton, eyes, motion.Look switch { FaceLook.Left => -LookStep, FaceLook.Right => LookStep, _ => 0f });
        }

        if (motion.Mouth != _mouth && poses.Mouths.TryGetValue(motion.Mouth, out var mouth))
        {
            _mouth = motion.Mouth;
            Put(skeleton, mouth, 0f);
        }
    }

    private static void Put(Skeleton3D skeleton, BonePose[] poses, float look)
    {
        foreach (var pose in poses)
        {
            skeleton.SetBonePosePosition(pose.Bone, pose.IsPupil ? pose.Position + new Vector3(look, 0f, 0f) : pose.Position);
            skeleton.SetBonePoseRotation(pose.Bone, pose.Rotation);
        }
    }

    private void StartBrows(Skeleton3D skeleton, BonePose[] target, bool isFirst)
    {
        _browsTo = target;
        if (isFirst)
        {
            _browsLeft = 0f;
            _browsFrom = new BonePose[target.Length];
            Put(skeleton, target, 0f);
            return;
        }

        _browsLeft = _browSeconds;
        for (var index = 0; index < target.Length; index++)
        {
            var bone = target[index].Bone;
            _browsFrom[index] = new BonePose(bone, skeleton.GetBonePosePosition(bone), skeleton.GetBonePoseRotation(bone), false);
        }
    }

    private void MoveBrows(Skeleton3D skeleton, float seconds)
    {
        _browsLeft = Mathf.Max(0f, _browsLeft - seconds);
        var share = 1f - (_browsLeft / _browSeconds);
        for (var index = 0; index < _browsTo.Length; index++)
        {
            skeleton.SetBonePosePosition(_browsTo[index].Bone, _browsFrom[index].Position.Lerp(_browsTo[index].Position, share));
            skeleton.SetBonePoseRotation(_browsTo[index].Bone, _browsFrom[index].Rotation.Slerp(_browsTo[index].Rotation, share));
        }
    }
}
