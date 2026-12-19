using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Sanzen.Core.Common;
using Sanzen.Core.Models;
using Sanzen.Core.Rules.Characters;
using CoreQuaternion = System.Numerics.Quaternion;
using CoreVector3 = System.Numerics.Vector3;

namespace Sanzen.Gameplay;

/// <summary>
/// Anima il corpo di un personaggio (SNZ-88, ARCHITETTURA §7.4 «Le animazioni in gioco»), quello di questo PC e quelli
/// degli altri: guarda di quanto si sposta il corpo a schermo, lo dice a <see cref="CharacterMotion"/> di Sanzen.Core e
/// mette sulle ossa la posa che ne esce. Solo presentazione: non muove il personaggio e non decide colpi né morti, glieli
/// dice chi li sa, con <see cref="PlayAttack"/>, <see cref="IsArmed"/> e <see cref="IsDead"/>. Le regolazioni stanno tutte in
/// <c>character_animator.tscn</c>.
/// </summary>
public partial class CharacterAnimator : Node
{
    /// <summary>Il nome del nodo sotto la radice di un personaggio.</summary>
    public const string NodeName = "CharacterAnimator";

    // Dopo chi sposta il corpo a schermo (la camera, la rete): prima, si vedrebbe a metà strada fra due passi della fisica.
    private const int AfterTheBodyMoves = 100;

    // Più veloce di così, in metri al secondo, è uno spostamento (una rinascita, una correzione dell'ospite), non un passo. Chi scatta
    // (SNZ-113) può di più: di tanto oltre la velocità del suo dash, perché le posizioni degli altri arrivano a scatti.
    private const float JumpSpeed = 15f;
    private const float DashMargin = 1.5f;

    // Le posizioni degli altri arrivano a scatti di un millisecondo: si liscia la velocità su questo tempo.
    private const float SpeedSeconds = 0.04f;

    private Node3D _body = null!;
    private Skeleton3D _skeleton = null!;
    private CharacterFace? _face;
    private float _frozen;
    private Transform3D[] _rests = [];
    private Vector3 _lastPosition;
    private Vector3 _velocity;
    private bool _isDead;
    private bool _isDown;
    private bool _isReviving;
    private bool _isArmed;
    private bool _isWeaponDrawn;
    private bool _isGuarding;
    private bool _isHoldingMap;
    private MapScroll? _scroll;
    private bool _isDrinking;
    private Node3D? _vial;
    private WornOutfit? _outfit;
    private bool _isLow;
    private float _walkSpeed;
    private float _runSpeed;
    private float _slideSeconds;
    private float _dashSeconds;
    private float _dashSpeed;
    private float _sinceDash = float.PositiveInfinity;
    private float _takeOffSpeed;
    private float _flightSeconds;
    private bool _isSliding;
    private bool _isDashing;
    private bool _isAirborne;

    /// <summary>Il corpo da animare, una scena <c>visual</c> col modello nel figlio <c>Model</c>.</summary>
    [Export]
    public NodePath BodyPath { get; set; } = new();

    /// <summary>Il modello con le animazioni: lo stesso scheletro del corpo.</summary>
    [Export]
    public PackedScene? Animations { get; set; }

    /// <summary>Le pose del lavoro a mano (SNZ-276, <c>base_fucina.bbmodel</c> di SNZ-277): lo stesso scheletro, in un file a sé.</summary>
    [Export]
    public PackedScene? ForgeAnimations { get; set; }

    /// <summary>Le pose del lavoro a mano nel Laboratorio (SNZ-284, <c>base_laboratorio.bbmodel</c> di SNZ-285): lo stesso scheletro, in un file a sé.</summary>
    [Export]
    public PackedScene? LaboratoryAnimations { get; set; }

    /// <inheritdoc cref="MotionSettings" path="/param[@name='TurnFromSpeed']"/>
    [Export]
    public float TurnFromSpeed { get; set; }

    /// <inheritdoc cref="MotionSettings" path="/param[@name='TurnFullSpeed']"/>
    [Export]
    public float TurnFullSpeed { get; set; }

    /// <inheritdoc cref="MotionSettings" path="/param[@name='TurnSeconds']"/>
    [Export]
    public float TurnSeconds { get; set; }

    /// <inheritdoc cref="MotionSettings" path="/param[@name='PelvisShare']"/>
    [Export]
    public float PelvisShare { get; set; }

    /// <inheritdoc cref="MotionSettings" path="/param[@name='PelvisMaxDegrees']"/>
    [Export]
    public float PelvisMaxDegrees { get; set; }

    /// <inheritdoc cref="MotionSettings" path="/param[@name='BlendSeconds']"/>
    [Export]
    public float BlendSeconds { get; set; }

    /// <inheritdoc cref="MotionSettings" path="/param[@name='CrouchSeconds']"/>
    [Export]
    public float CrouchSeconds { get; set; }

    /// <inheritdoc cref="MotionSettings" path="/param[@name='SlideInSeconds']"/>
    [Export]
    public float SlideInSeconds { get; set; }

    /// <inheritdoc cref="MotionSettings" path="/param[@name='SlideOutSeconds']"/>
    [Export]
    public float SlideOutSeconds { get; set; }

    /// <inheritdoc cref="MotionSettings" path="/param[@name='DashInSeconds']"/>
    [Export]
    public float DashInSeconds { get; set; }

    /// <inheritdoc cref="MotionSettings" path="/param[@name='DashOutSeconds']"/>
    [Export]
    public float DashOutSeconds { get; set; }

    /// <inheritdoc cref="MotionSettings" path="/param[@name='AirInSeconds']"/>
    [Export]
    public float AirInSeconds { get; set; }

    /// <inheritdoc cref="MotionSettings" path="/param[@name='AirOutSeconds']"/>
    [Export]
    public float AirOutSeconds { get; set; }

    /// <inheritdoc cref="MotionSettings" path="/param[@name='RunAboveShare']"/>
    [Export]
    public float RunAboveShare { get; set; }

    /// <inheritdoc cref="MotionSettings" path="/param[@name='WalkBelowShare']"/>
    [Export]
    public float WalkBelowShare { get; set; }

    /// <inheritdoc cref="MotionSettings" path="/param[@name='MinPace']"/>
    [Export]
    public float MinPace { get; set; }

    /// <inheritdoc cref="MotionSettings" path="/param[@name='MaxPace']"/>
    [Export]
    public float MaxPace { get; set; }

    /// <inheritdoc cref="MotionSettings" path="/param[@name='AttackFadeInSeconds']"/>
    [Export]
    public float AttackFadeInSeconds { get; set; }

    /// <inheritdoc cref="MotionSettings" path="/param[@name='AttackFadeOutSeconds']"/>
    [Export]
    public float AttackFadeOutSeconds { get; set; }

    /// <inheritdoc cref="MotionSettings" path="/param[@name='ComboSeconds']"/>
    [Export]
    public float ComboSeconds { get; set; }

    /// <inheritdoc cref="MotionSettings" path="/param[@name='GuardSeconds']"/>
    [Export]
    public float GuardSeconds { get; set; }

    /// <inheritdoc cref="MotionSettings" path="/param[@name='GuardFadeOutSeconds']"/>
    [Export]
    public float GuardFadeOutSeconds { get; set; }

    /// <inheritdoc cref="MotionSettings" path="/param[@name='JabPelvisShare']"/>
    [Export]
    public float JabPelvisShare { get; set; }

    /// <summary>Ciò che il corpo sta facendo; <c>null</c> se le animazioni o il corpo non vanno bene (l'errore è nel registro).</summary>
    public CharacterMotion? Motion { get; private set; }

    /// <summary>Di quanto si sposta il corpo a schermo, in metri al secondo, lisciato.</summary>
    public Vector3 Velocity => _velocity;

    /// <summary>Vero se il personaggio è morto: cade e resta a terra; tornato falso si rialza.</summary>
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

            if (_face is not null)
            {
                _face.IsDead = value;
            }
        }
    }

    /// <summary>Vero se il personaggio è KO (SNZ-203): cade come da morto e resta a terra, e muovendosi striscia; tornato falso si rialza.</summary>
    public bool IsDown
    {
        get => _isDown;
        set
        {
            _isDown = value;
            if (Motion is not null)
            {
                Motion.IsDown = value;
            }
        }
    }

    /// <summary>Vero se ha un'arma indossata: senza, i colpi sono pugni. Chi non lo sa lo lascia falso.</summary>
    public bool IsArmed
    {
        get => _isArmed;
        set
        {
            _isArmed = value;
            if (Motion is not null)
            {
                Motion.IsArmed = value;
            }
        }
    }

    /// <summary>Vero se le armi della classe vanno in mano, falso se vanno riposte (ARCHITETTURA §7.4 «Le armi riposte»): ci arrivano col loro gesto, o subito se parte un colpo.</summary>
    public bool IsWeaponDrawn
    {
        get => _isWeaponDrawn;
        set
        {
            _isWeaponDrawn = value;
            if (Motion is not null)
            {
                Motion.IsWeaponDrawn = value;
            }
        }
    }

    /// <summary>Vero mentre rianima un compagno KO (SNZ-203): in ginocchio, le mani sulla sua schiena.</summary>
    public bool IsReviving
    {
        get => _isReviving;
        set
        {
            _isReviving = value;
            if (Motion is not null)
            {
                Motion.IsReviving = value;
            }
        }
    }

    /// <summary>Vero se tiene lo scudo alzato (SNZ-190): busto e braccia in guardia, sopra il passo.</summary>
    public bool IsGuarding
    {
        get => _isGuarding;
        set
        {
            _isGuarding = value;
            if (Motion is not null)
            {
                Motion.IsGuarding = value;
            }
        }
    }

    /// <summary>
    /// Vero se tiene in mano la pergamena con la mappa del dungeon (SNZ-243): busto e braccia la estraggono, la tengono e la ripongono
    /// (<see cref="CharacterMotion.IsHoldingMap"/>), e la pergamena (<see cref="MapScroll"/>), nella mano destra, compare, si apre, si chiude e
    /// sparisce coi loro gesti.
    /// </summary>
    public bool IsHoldingMap
    {
        get => _isHoldingMap;
        set
        {
            if (value == _isHoldingMap)
            {
                return;
            }

            _isHoldingMap = value;
            if (Motion is not null)
            {
                Motion.IsHoldingMap = value;
            }

            if (value && _scroll is null && _skeleton is not null)
            {
                _scroll = MapScroll.Attach(_body);
            }

            if (Motion is null)
            {
                _scroll?.Follow(value ? CharacterMotion.MapHold : null, 0f);
            }
        }
    }

    /// <summary>La fialetta che si porta alla bocca bevendo (SNZ-383): il modello della pozione, con la sua posa nella mano.</summary>
    [Export]
    public PackedScene? PotionVial { get; set; }

    /// <summary>L'osso della mano che tiene la fialetta.</summary>
    [Export]
    public string PotionBone { get; set; } = string.Empty;

    /// <summary>
    /// Vero mentre beve una pozione (SNZ-383, <see cref="Sanzen.Core.Rules.Combat.CombatStatuses.IsDrinking"/>): busto e braccia fanno la clip
    /// <see cref="CharacterMotion.PotionDrink"/>, le gambe restano quelle del passo, e la fialetta (<see cref="PotionVial"/>) compare nella mano finché
    /// beve. Lo dice il personaggio di questo PC per sé, e per gli altri gli stati detti dall'ospite.
    /// </summary>
    public bool IsDrinking
    {
        get => _isDrinking;
        set
        {
            if (value == _isDrinking)
            {
                return;
            }

            _isDrinking = value;
            if (value && _vial is null && PotionVial is not null && _skeleton is not null)
            {
                var mount = new BoneAttachment3D { Name = "AttachPotion", BoneName = PotionBone };
                _skeleton.AddChild(mount);
                _vial = PotionVial.Instantiate<Node3D>();
                mount.AddChild(_vial);
            }

            if (_vial is not null)
            {
                _vial.Visible = value;
            }

            if (value)
            {
                Motion?.PlayForge(CharacterMotion.PotionDrink);
            }
            else
            {
                Motion?.StopForge();
            }
        }
    }

    /// <summary>
    /// Lo scudo ha parato un colpo (SNZ-190): cede e torna in guardia, o con la parata perfetta spinge avanti. Lo dice il colpo arrivato a schermo,
    /// su ogni PC (<see cref="World.BlowShow"/>).
    /// </summary>
    public void ShowGuard(GuardOutcome outcome)
    {
        if (outcome == GuardOutcome.Parried)
        {
            Motion?.PlayParry();
        }
        else if (outcome == GuardOutcome.Blocked)
        {
            Motion?.PlayBlock();
        }
    }

    /// <summary>Vero se il corpo è basso, accovacciato (SNZ-112).</summary>
    public bool IsLow
    {
        get => _isLow;
        set
        {
            _isLow = value;
            if (Motion is not null)
            {
                Motion.IsLow = value;
            }
        }
    }

    /// <summary>Vero se sta scivolando (SNZ-119).</summary>
    public bool IsSliding
    {
        get => _isSliding;
        set
        {
            _isSliding = value;
            if (Motion is not null)
            {
                Motion.IsSliding = value;
            }
        }
    }

    /// <summary>Vero se sta scattando (SNZ-113).</summary>
    public bool IsDashing
    {
        get => _isDashing;
        set
        {
            _isDashing = value;
            if (Motion is not null)
            {
                Motion.IsDashing = value;
            }
        }
    }

    /// <summary>Vero se non ha un pavimento sotto i piedi (SNZ-118): salta o cade.</summary>
    public bool IsAirborne
    {
        get => _isAirborne;
        set
        {
            _isAirborne = value;
            if (Motion is not null)
            {
                Motion.IsAirborne = value;
            }
        }
    }

    public override void _Ready()
    {
        ProcessPriority = AfterTheBodyMoves;
        _body = GetNode<Node3D>(BodyPath);
        _skeleton = _body.GetNode<Skeleton3D>("Model/Skeleton3D");
        _face = CharacterFace.Of(_body);
        if (_face is not null)
        {
            _face.IsDead = _isDead;
        }

        // Le ossa dei capelli vengono dopo quelle del corpo, e le muove HairMotion.
        _rests = [.. Enumerable.Range(0, _skeleton.GetBoneCount()).TakeWhile(bone => !_skeleton.GetBoneName(bone).StartsWith(HairMotion.BonePrefix, StringComparison.Ordinal)).Select(_skeleton.GetBoneRest)];
        _lastPosition = _body.GlobalPosition;
        var rig = new PoseRig(
            [.. Enumerable.Range(0, _rests.Length).Select(_skeleton.GetBoneName)],
            [.. Enumerable.Range(0, _rests.Length).Select(_skeleton.GetBoneParent)],
            [.. _rests.Select(rest => new ModelPose(ToCore(rest.Basis.GetRotationQuaternion()), ToCore(rest.Origin)))]);
        var (vertices, bones, weights) = ReadMesh(_skeleton.GetNode<MeshInstance3D>("Mesh").Mesh);
        var settings = new MotionSettings(
            TurnFromSpeed, TurnFullSpeed, TurnSeconds, PelvisShare, PelvisMaxDegrees, BlendSeconds, CrouchSeconds, SlideInSeconds, SlideOutSeconds, DashInSeconds, DashOutSeconds, AirInSeconds, AirOutSeconds, RunAboveShare, WalkBelowShare, MinPace, MaxPace,
            AttackFadeInSeconds, AttackFadeOutSeconds, ComboSeconds, GuardSeconds, GuardFadeOutSeconds, JabPelvisShare);
        var created = CharacterMotion.Create(rig, ReadClips(rig), vertices, bones, weights, _skeleton.GlobalBasis.Scale.Y, settings);
        if (created.IsSuccess)
        {
            Motion = created.Value;
            Motion.IsDead = _isDead;
            Motion.IsDown = _isDown;
            Motion.IsReviving = _isReviving;
            Motion.IsArmed = _isArmed;
            Motion.IsWeaponDrawn = _isWeaponDrawn;
            Motion.IsGuarding = _isGuarding;
            Motion.IsHoldingMap = _isHoldingMap;
            if (_isHoldingMap)
            {
                _scroll = MapScroll.Attach(_body);
            }
            Motion.IsLow = _isLow;
            Motion.IsSliding = _isSliding;
            Motion.IsDashing = _isDashing;
            Motion.IsAirborne = _isAirborne;
            ShowSpeeds(Motion);
            return;
        }

        foreach (var error in created.Errors)
        {
            GD.PushError($"[modelli] animazioni di {GetParent().Name}: {error}");
        }

        SetProcess(false);
    }

    public override void _Process(double delta)
    {
        if (Motion is null || delta <= 0)
        {
            return;
        }

        var seconds = (float)delta;
        var position = _body.GlobalPosition;
        var velocity = (position - _lastPosition) / seconds;
        _lastPosition = position;
        _sinceDash = _isDashing ? 0f : _sinceDash + seconds;
        var most = _sinceDash < SpeedSeconds ? Mathf.Max(JumpSpeed, _dashSpeed * DashMargin) : JumpSpeed;
        _velocity = velocity.Length() > most ? Vector3.Zero : _velocity.Lerp(velocity, 1f - Mathf.Exp(-seconds / SpeedSeconds));

        _face?.Actions?.Body(_isDashing, _isAirborne, position.Y);

        var basis = _body.GlobalBasis.Orthonormalized();
        Motion.Incline = Mathf.Atan2(_velocity.Y, new Vector2(_velocity.X, _velocity.Z).Length());
        Motion.VerticalSpeed = _velocity.Y;
        var outfit = (_body as ModularRig)?.Outfit;
        if (outfit != (object?)_outfit)
        {
            _outfit = outfit;
            Motion.CarryWeapon(outfit?.Draw.Gesture, outfit?.Draw.Seconds ?? 0f, outfit?.Draw.GripShare ?? 0.5f, outfit?.Draw.ClearShare ?? 0.6f, outfit?.Draw.StrikesWithWeapon ?? false,
                outfit?.Weapons.Select(weapon => weapon.Path).ToArray() ?? []);
        }

        var frozen = Mathf.Min(_frozen, seconds);
        _frozen -= frozen;
        if (seconds > frozen)
        {
            Motion.Step(seconds - frozen, -_velocity.Dot(basis.Z), -_velocity.Dot(basis.X));
        }

        for (var bone = 0; bone < _rests.Length; bone++)
        {
            _skeleton.SetBonePoseRotation(bone, _rests[bone].Basis.GetRotationQuaternion() * ToGodot(Motion.Rotations[bone]));
            _skeleton.SetBonePosePosition(bone, _rests[bone].Origin + ToGodot(Motion.Positions[bone]));
        }

        outfit?.Show(_skeleton, Motion);
        _scroll?.Follow(Motion.MapGesture, Motion.MapTime);
    }

    /// <summary>
    /// A quanto cammina e a quanto corre questo personaggio (SNZ-111), quanto durano una sua scivolata e un suo dash, e com'è un suo salto: da lì si capisce quando corre. Lo
    /// dice chi ne sa le regole; finché nessuno lo dice, va solo al passo.
    /// </summary>
    public void SetSpeeds(MovementParameters movement)
    {
        (_walkSpeed, _runSpeed, _slideSeconds) = (movement.MoveSpeed, movement.RunSpeed, movement.Slide.Seconds);
        (_dashSeconds, _dashSpeed) = (movement.Dash.Seconds, movement.Dash.StartShare * movement.RunSpeed);
        (_takeOffSpeed, _flightSeconds) = (movement.Jump.SpeedUnder(movement.Gravity), 2f * movement.Jump.SecondsUp(movement.Gravity));
        if (Motion is not null)
        {
            ShowSpeeds(Motion);
        }
    }

    private void ShowSpeeds(CharacterMotion motion)
    {
        (motion.WalkSpeed, motion.RunSpeed, motion.SlideSeconds) = (_walkSpeed, _runSpeed, _slideSeconds);
        motion.DashSeconds = _dashSeconds;
        (motion.TakeOffSpeed, motion.FlightSeconds) = (_takeOffSpeed, _flightSeconds);
    }

    /// <summary>Si stacca da terra adesso, con un salto (SNZ-118).</summary>
    public void PlayJump()
    {
        Motion?.PlayJump();
        _face?.Actions?.Jump(new Vector2(_velocity.X, _velocity.Z).Length(), _walkSpeed, _runSpeed);
    }

    /// <summary>Quanta vita ha il personaggio, a ogni passo: lo sa la faccia (SNZ-152).</summary>
    public void ShowHealth(int health, int most) => _face?.Actions?.Life(health, most);

    /// <summary>È stato colpito: tutta la posa si ferma per <paramref name="seconds"/> secondi. Il corpo si sposta lo stesso.</summary>
    public void Freeze(float seconds) => _frozen = seconds;

    /// <summary>È già morto quando compare: è a terra dal primo fotogramma, senza cadere.</summary>
    public void LieDown() => LieDown(isDown: false);

    /// <summary>Come <see cref="LieDown()"/>: KO (SNZ-203) se <paramref name="isDown"/>, se no morto.</summary>
    public void LieDown(bool isDown)
    {
        (IsDead, IsDown) = (!isDown, isDown);
        Motion?.LieDown(isDown);
    }

    /// <summary>
    /// Mostra un colpo, con l'arma o un pugno secondo <see cref="IsArmed"/> e l'arma della classe (SNZ-5), che se è riposta esce tagliando; i tre colpi con l'arma si seguono, e i pugni si alternano da sé. Per il personaggio di questo PC lo chiama <see cref="PlayerCombat"/>; per gli altri la loro
    /// pedina, <see cref="PlayerAvatar"/>.
    /// </summary>
    /// <summary>
    /// Un gesto del lavoro a mano (SNZ-276): la clip <paramref name="clip"/> di <see cref="ForgeAnimations"/> riparte dall'inizio sul busto e sulle
    /// braccia (<see cref="CharacterMotion.PlayForge"/>). Per il personaggio di questo PC lo chiama il minigioco, per gli altri i loro gesti.
    /// </summary>
    public void PlayForge(string clip) => Motion?.PlayForge(clip);

    /// <summary>Un gesto del lavoro a mano sopra quello che c'è (SNZ-284, <see cref="CharacterMotion.PlayForgeOver"/>): il soffietto mentre si mescola.</summary>
    public void PlayForgeOver(string clip) => Motion?.PlayForgeOver(clip);

    /// <summary>La clip del lavoro a mano che si vede adesso; <c>null</c> se non c'è.</summary>
    public string? ForgeGesture => Motion?.ForgeGesture;

    /// <summary>Lo strumento in mano fermo sulla prima posa del gesto (SNZ-377, <see cref="CharacterMotion.HoldForge"/>): si muove solo col comando.</summary>
    public void HoldForge(string clip) => Motion?.HoldForge(clip);

    /// <summary>Vero se non c'è un gesto del lavoro a mano in corso.</summary>
    public bool IsForgeDone => Motion?.IsForgeDone ?? true;

    /// <summary>A che punto è la clip del lavoro a mano, in secondi.</summary>
    public float ForgeTime => Motion?.ForgeTime ?? 0f;

    /// <summary>Smesso il lavoro a mano, la posa della Fucina esce sfumando.</summary>
    public void StopForge() => Motion?.StopForge();

    public void PlayAttack()
    {
        _face?.Actions?.Attack();
        if (Motion is not null)
        {
            Motion.IsArmed = _isArmed || _body is ModularRig { Outfit.Draw.StrikesWithWeapon: true };
            Motion.PlayAttack();
        }
    }

    /// <summary>
    /// Mostra il gesto di un'abilità (SNZ-299), l'animazione <paramref name="gesture"/> dei dati, con l'arma; chi non la ha mostra il colpo di sempre
    /// (<see cref="PlayAttack()"/>).
    /// </summary>
    public void PlayAttack(string gesture)
    {
        _face?.Actions?.Attack();
        if (Motion is not null)
        {
            Motion.IsArmed = true;
            Motion.PlayGesture(gesture);
        }
    }

    // Gli scarti dal riposo dello scheletro delle animazioni, sulle ossa di questo corpo che hanno lo stesso nome.
    private List<PoseClip> ReadClips(PoseRig rig)
    {
        var clips = new List<PoseClip>();
        ReadClips(Animations, rig, clips);
        ReadClips(ForgeAnimations, rig, clips);
        ReadClips(LaboratoryAnimations, rig, clips);
        return clips;
    }

    private static void ReadClips(PackedScene? scene, PoseRig rig, List<PoseClip> clips)
    {
        var source = scene?.Instantiate<Node3D>();
        if (source?.GetNodeOrNull<Skeleton3D>("Skeleton3D") is { } skeleton && source.GetNodeOrNull<AnimationPlayer>("AnimationPlayer") is { } player)
        {
            foreach (var name in player.GetAnimationList())
            {
                clips.Add(ReadClip(name, player.GetAnimation(name), skeleton, rig));
            }
        }

        source?.Free();
    }

    private static PoseClip ReadClip(string name, Animation animation, Skeleton3D skeleton, PoseRig rig)
    {
        var length = (float)animation.Length;
        var times = Enumerable.Range(0, PoseClip.FrameCount(length)).Select(frame => PoseClip.TimeOf(frame, length)).ToArray();
        var rotations = new CoreQuaternion[]?[rig.Names.Count];
        var positions = new CoreVector3[]?[rig.Names.Count];
        for (var track = 0; track < animation.GetTrackCount(); track++)
        {
            string boneName = animation.TrackGetPath(track).GetConcatenatedSubNames();
            var bone = rig.Find(boneName);
            if (bone < 0)
            {
                continue;
            }

            var rest = skeleton.GetBoneRest(skeleton.FindBone(boneName));
            switch (animation.TrackGetType(track))
            {
                case Animation.TrackType.Rotation3D:
                    var fromRest = rest.Basis.GetRotationQuaternion().Inverse();
                    rotations[bone] = [.. times.Select(time => ToCore(fromRest * animation.RotationTrackInterpolate(track, time)))];
                    break;
                case Animation.TrackType.Position3D:
                    positions[bone] = [.. times.Select(time => ToCore(animation.PositionTrackInterpolate(track, time) - rest.Origin))];
                    break;
            }
        }

        return new PoseClip(name, length, animation.LoopMode != Animation.LoopModeEnum.None, rotations, positions);
    }

    private static (List<CoreVector3> Vertices, List<int> Bones, List<float> Weights) ReadMesh(Mesh mesh)
    {
        var (vertices, bones, weights) = (new List<CoreVector3>(), new List<int>(), new List<float>());
        for (var surface = 0; surface < mesh.GetSurfaceCount(); surface++)
        {
            var arrays = mesh.SurfaceGetArrays(surface);
            vertices.AddRange(arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array().Select(ToCore));
            bones.AddRange(arrays[(int)Mesh.ArrayType.Bones].AsInt32Array());
            weights.AddRange(arrays[(int)Mesh.ArrayType.Weights].AsFloat32Array());
        }

        return (vertices, bones, weights);
    }

    private static CoreVector3 ToCore(Vector3 value) => new(value.X, value.Y, value.Z);

    private static CoreQuaternion ToCore(Quaternion value) => new(value.X, value.Y, value.Z, value.W);

    private static Vector3 ToGodot(CoreVector3 value) => new(value.X, value.Y, value.Z);

    private static Quaternion ToGodot(CoreQuaternion value) => new(value.X, value.Y, value.Z, value.W);
}
