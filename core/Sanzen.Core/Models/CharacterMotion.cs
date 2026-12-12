using System.Numerics;
using Sanzen.Core.Common;

namespace Sanzen.Core.Models;

/// <summary>
/// La posa di un personaggio mentre si gioca (ARCHITETTURA §7.4, «Le animazioni in gioco»): mischia le animazioni
/// secondo come si muove, coi passi al ritmo della velocità, e gira le gambe verso dove va lasciando busto e testa
/// verso la mira. Non decide niente del gioco: legge una velocità e dà delle rotazioni. Ogni osso resta nei
/// <see cref="BendLimits"/>.
/// </summary>
public sealed class CharacterMotion
{
    public const string Idle = "idle";
    public const string Walk = "walk";
    public const string WalkLeft = "walk_left";
    public const string WalkRight = "walk_right";
    public const string Attack = "attack";
    public const string Death = "death";

    // Sotto questa velocità, in metri al secondo, si sta fermi.
    private const float StillSpeed = 0.15f;

    // In metri del modello: un punto della suola così vicino al pavimento lo tocca.
    private const float ContactHeight = 0.25f / 16f;

    // Di lato esatto avanti e indietro si equivalgono: un margine, se no una direzione che trema li scambia.
    private const float BackwardFrom = 110f;
    private const float ForwardFrom = 95f;
    private const float ReverseMargin = 0.1f;

    private readonly PoseRig _rig;
    private readonly MotionSettings _settings;
    private readonly PoseClip _idle;
    private readonly PoseClip[] _steps;
    private readonly Vector2[] _strides;
    private readonly PoseClip _attack;
    private readonly PoseClip _death;
    private readonly (int Bone, IReadOnlyList<Vector3> Points)[] _soles;
    private readonly int _pelvis;
    private readonly int _torso;
    private readonly int _head;
    private readonly int[] _thighs;

    private readonly Quaternion[] _rotations;
    private readonly Vector3[] _positions;
    private readonly ModelPose[] _posed;

    // Il peso di walk, walk_left e walk_right; ciò che manca a 1 è di idle.
    private readonly float[] _weights = new float[3];
    private bool _backward;
    private bool _reversed;
    private float _idleTime;
    private float _attackTime = float.PositiveInfinity;
    private float _deathTime;
    private float _dying;

    private CharacterMotion(PoseRig rig, IReadOnlyDictionary<string, PoseClip> clips, (int Bone, IReadOnlyList<Vector3> Points)[] soles, float scale, MotionSettings settings)
    {
        _rig = rig;
        _settings = settings;
        _soles = soles;
        _idle = clips[Idle];
        _steps = [clips[Walk], clips[WalkLeft], clips[WalkRight]];
        _attack = clips[Attack];
        _death = clips[Death];
        _pelvis = rig.Find("pelvis");
        _torso = rig.Find("torso");
        _head = rig.Find("head");
        _thighs = [rig.Find("thigh_l"), rig.Find("thigh_r")];
        _rotations = [.. rig.Names.Select(_ => Quaternion.Identity)];
        _positions = new Vector3[rig.Names.Count];
        _posed = new ModelPose[rig.Names.Count];
        _strides = [.. _steps.Select(clip => GroundSpeed(clip) * clip.Length * scale)];

        // La misura ha lasciato l'ultima posa guardata: si comincia da fermo.
        Step(0f, 0f, 0f);
    }

    /// <summary>Per ogni osso, la rotazione dal riposo.</summary>
    public IReadOnlyList<Quaternion> Rotations => _rotations;

    /// <summary>Per ogni osso, lo spostamento dal riposo, in metri del modello.</summary>
    public IReadOnlyList<Vector3> Positions => _positions;

    /// <summary>Vero se il personaggio è morto: cade e resta a terra; tornato falso si rialza.</summary>
    public bool IsDead { get; set; }

    /// <summary>Vero mentre il colpo è in corso.</summary>
    public bool IsAttacking => _attackTime < _attack.Length;

    /// <summary>Quanto conta la camminata, da 0 (fermo) a 1.</summary>
    public float StepWeight => _weights.Sum();

    /// <summary>A che punto è il passo, da 0 a 1; a ritroso camminando all'indietro.</summary>
    public float Phase { get; private set; }

    /// <summary>Di quanto sono girate le gambe rispetto alla mira, in radianti, positivo a sinistra.</summary>
    public float LegTurn { get; private set; }

    /// <summary>Quanti metri si fanno in un ciclo di <c>walk</c>, <c>walk_left</c> e <c>walk_right</c>: in avanti (X) e a sinistra (Y).</summary>
    public IReadOnlyList<Vector2> Strides => _strides;

    /// <param name="rig">Lo scheletro del personaggio.</param>
    /// <param name="clips">Le animazioni, con le ossa nell'ordine di <paramref name="rig"/>.</param>
    /// <param name="vertices">I vertici della mesh a riposo, per trovare le suole.</param>
    /// <param name="bones">Le 4 ossa di ogni vertice.</param>
    /// <param name="weights">I 4 pesi di ogni vertice.</param>
    /// <param name="scale">La scala a cui il modello si vede.</param>
    /// <param name="settings">Le regolazioni.</param>
    /// <returns>Gli errori nominano ogni animazione e ogni osso che manca.</returns>
    public static Result<CharacterMotion> Create(
        PoseRig rig, IEnumerable<PoseClip> clips, IReadOnlyList<Vector3> vertices, IReadOnlyList<int> bones, IReadOnlyList<float> weights, float scale, MotionSettings settings)
    {
        ArgumentNullException.ThrowIfNull(rig);
        ArgumentNullException.ThrowIfNull(clips);
        ArgumentNullException.ThrowIfNull(settings);
        var byName = clips.ToDictionary(clip => clip.Name, StringComparer.Ordinal);
        List<Error> missing =
        [
            .. new[] { Idle, Walk, WalkLeft, WalkRight, Attack, Death }.Where(name => !byName.ContainsKey(name))
                .Select(name => new Error("animation_missing", $"manca l'animazione {name}")),
            .. new[] { "pelvis", "torso", "head", "thigh_l", "thigh_r", "foot_l", "foot_r" }.Where(name => rig.Find(name) < 0)
                .Select(name => new Error("bone_missing", $"manca l'osso {name}")),
        ];
        if (missing.Count > 0)
        {
            return Result<CharacterMotion>.Failure(missing);
        }

        var soles = new[] { rig.Find("foot_l"), rig.Find("foot_r") }
            .Select(foot => (foot, rig.PointsOf(foot, vertices, bones, weights))).ToArray();
        return Result<CharacterMotion>.Success(new CharacterMotion(rig, byName, soles, scale, settings));
    }

    /// <summary>Parte un colpo: lo fanno busto, testa e braccia, le gambe continuano.</summary>
    public void PlayAttack() => _attackTime = 0f;

    /// <summary>Un passo di tempo: <paramref name="forward"/> e <paramref name="left"/> sono la velocità rispetto a dove guarda il corpo.</summary>
    public void Step(float seconds, float forward, float left)
    {
        var velocity = IsDead ? Vector2.Zero : new Vector2(forward, left);
        StepLegs(seconds, velocity);
        _idleTime = (_idleTime + seconds) % _idle.Length;
        _attackTime += seconds;
        _deathTime = IsDead ? _deathTime + seconds : _dying > 0f ? _deathTime : 0f;
        _dying = Math.Clamp(_dying + ((IsDead ? seconds : -seconds) / _settings.BlendSeconds), 0f, 1f);

        BlendClips();
        TurnTowardsTheWay();
        Fall();
        StandOnTheSoles();
    }

    private void StepLegs(float seconds, Vector2 velocity)
    {
        var speed = velocity.Length();
        var isMoving = speed > StillSpeed;
        Span<float> wanted = [0f, 0f, 0f];
        var turn = 0f;
        if (isMoving)
        {
            turn = WantedTurn(velocity, speed);
        }

        LegTurn = float.Lerp(LegTurn, turn, Ease(seconds, _settings.TurnSeconds));

        // Ciò che resta da fare alle animazioni, visto dalle gambe.
        var (sin, cos) = MathF.SinCos(LegTurn);
        var way = new Vector2((velocity.X * cos) + (velocity.Y * sin), (velocity.Y * cos) - (velocity.X * sin));
        if (isMoving)
        {
            _reversed = _reversed ? way.X < ReverseMargin * speed : way.X < -ReverseMargin * speed;
            var ahead = Math.Max(0f, _reversed ? -way.X : way.X) / _strides[0].X;
            var isLeftClip = way.Y > 0f != _reversed;
            var aside = MathF.Abs(way.Y) / MathF.Abs(_strides[isLeftClip ? 1 : 2].Y);
            var cycles = ahead + aside;
            var size = Math.Min(1f, cycles * _steps[0].Length / _settings.MinPace);
            wanted[0] = size * ahead / cycles;
            wanted[isLeftClip ? 1 : 2] = size * aside / cycles;
        }
        else
        {
            _reversed = _backward = false;
        }

        var ease = Ease(seconds, _settings.BlendSeconds);
        var stride = Vector2.Zero;
        for (var clip = 0; clip < _weights.Length; clip++)
        {
            _weights[clip] = float.Lerp(_weights[clip], wanted[clip], ease);
            stride += _strides[clip] * _weights[clip];
        }

        // Il ritmo che fa scorrere il piede a terra all'indietro quanto il corpo va avanti; negativo all'indietro.
        if (isMoving && stride.LengthSquared() > 1e-6f)
        {
            var pace = Vector2.Dot(way, stride) / stride.LengthSquared() * _steps[0].Length;
            Phase += Math.Clamp(pace, -_settings.MaxPace, _settings.MaxPace) / _steps[0].Length * seconds;
            Phase -= MathF.Floor(Phase);
        }
    }

    // Verso dove si va, o verso il contrario se si va indietro: così il giro non passa mai di molto i 90°.
    private float WantedTurn(Vector2 velocity, float speed)
    {
        var way = MathF.Atan2(velocity.Y, velocity.X);
        _backward = MathF.Abs(way) > float.DegreesToRadians(_backward ? ForwardFrom : BackwardFrom);
        var share = Math.Clamp((speed - _settings.TurnFromSpeed) / (_settings.TurnFullSpeed - _settings.TurnFromSpeed), 0f, 1f);
        return share * (_backward ? way - MathF.CopySign(MathF.PI, way) : way);
    }

    private void BlendClips()
    {
        var still = 1f - StepWeight;
        var attack = AttackWeight();
        for (var bone = 0; bone < _rotations.Length; bone++)
        {
            var rotation = Scaled(_idle.Rotation(bone, _idleTime), still);
            var position = (_idle.Position(bone, _idleTime) ?? Vector3.Zero) * still;
            for (var clip = 0; clip < _steps.Length; clip++)
            {
                var time = Phase * _steps[clip].Length;
                rotation += Scaled(_steps[clip].Rotation(bone, time), _weights[clip]);
                position += (_steps[clip].Position(bone, time) ?? Vector3.Zero) * _weights[clip];
            }

            rotation = Quaternion.Normalize(rotation);
            _rotations[bone] = attack > 0f && _attack.Rotation(bone, _attackTime) is { } hit ? Quaternion.Slerp(rotation, hit, attack) : rotation;
            _positions[bone] = position;
        }
    }

    private float AttackWeight() => IsAttacking
        ? Math.Clamp(Math.Min(_attackTime / _settings.AttackFadeInSeconds, (_attack.Length - _attackTime) / _settings.AttackFadeOutSeconds), 0f, 1f)
        : 0f;

    // Le gambe verso il cammino: quasi tutto il giro lo fa il bacino, le cosce ciò che manca. Busto e testa disfano il giro del bacino, il
    // busto quanto può e la testa il resto.
    private void TurnTowardsTheWay()
    {
        var most = float.DegreesToRadians(_settings.PelvisMaxDegrees);
        var ofPelvis = Math.Clamp(LegTurn * _settings.PelvisShare, -most, most);
        var pelvis = _rotations[_pelvis];
        var torso = pelvis * _rotations[_torso];
        var head = torso * _rotations[_head];

        var turned = Around(ofPelvis) * pelvis;
        _rotations[_pelvis] = turned;
        _positions[_pelvis] = Vector3.Transform(_positions[_pelvis], Around(LegTurn));
        _rotations[_torso] = Limited(_torso, Quaternion.Conjugate(turned) * torso);
        _rotations[_head] = Limited(_head, Quaternion.Conjugate(turned * _rotations[_torso]) * head);
        foreach (var thigh in _thighs)
        {
            _rotations[thigh] = Limited(thigh, Around(LegTurn - ofPelvis) * _rotations[thigh]);
        }
    }

    private void Fall()
    {
        if (_dying <= 0f)
        {
            return;
        }

        var time = Math.Min(_deathTime, _death.Length);
        for (var bone = 0; bone < _rotations.Length; bone++)
        {
            _rotations[bone] = Quaternion.Slerp(_rotations[bone], _death.Rotation(bone, time) ?? Quaternion.Identity, _dying);
            _positions[bone] = Vector3.Lerp(_positions[bone], _death.Position(bone, time) ?? Vector3.Zero, _dying);
        }
    }

    // Mischiando le pose la gamba d'appoggio può finire sotto il pavimento: si alza il corpo sul punto più basso.
    private void StandOnTheSoles()
    {
        _rig.Pose(_rotations, _positions, _posed);
        var lowest = 0f;
        foreach (var (bone, points) in _soles)
        {
            foreach (var point in points)
            {
                lowest = Math.Min(lowest, _posed[bone].Apply(point).Y);
            }
        }

        _positions[_pelvis].Y -= lowest;
    }

    // Quanto va il corpo con questi passi, in metri del modello al secondo: i punti della suola che toccano terra in
    // due campioni di fila scorrono dalla parte opposta. Si misura, così vale anche per un'animazione nuova.
    private Vector2 GroundSpeed(PoseClip clip)
    {
        var (sum, count) = (Vector2.Zero, 0);
        var before = new List<Vector3>();
        for (var frame = 0; frame < PoseClip.FrameCount(clip.Length); frame++)
        {
            var time = PoseClip.TimeOf(frame, clip.Length);
            for (var bone = 0; bone < _rotations.Length; bone++)
            {
                _rotations[bone] = clip.Rotation(bone, time) ?? Quaternion.Identity;
                _positions[bone] = clip.Position(bone, time) ?? Vector3.Zero;
            }

            _rig.Pose(_rotations, _positions, _posed);
            var now = _soles.SelectMany(sole => sole.Points.Select(point => _posed[sole.Bone].Apply(point))).ToList();
            foreach (var (from, to) in before.Zip(now).Where(pair => pair.First.Y < ContactHeight && pair.Second.Y < ContactHeight))
            {
                // Il davanti è −Z e la sinistra −X: il piede che va verso +Z porta avanti, verso +X a sinistra.
                sum += new Vector2(to.Z - from.Z, to.X - from.X);
                count++;
            }

            before = now;
        }

        return count == 0 ? Vector2.Zero : sum / count * PoseClip.FramesPerSecond;
    }

    private Quaternion Limited(int bone, Quaternion rotation) => BendLimits.Clamp(rotation, BendLimits.Of(_rig.Names[bone]));

    private static Quaternion Around(float yaw) => Quaternion.CreateFromAxisAngle(Vector3.UnitY, yaw);

    private static float Ease(float seconds, float time) => 1f - MathF.Exp(-seconds / time);

    // Entro i limiti di piega ogni rotazione sta nella stessa metà della sfera (W positivo), quindi si possono sommare.
    private static Quaternion Scaled(Quaternion? rotation, float weight)
    {
        var value = rotation ?? Quaternion.Identity;
        return value * (value.W < 0f ? -weight : weight);
    }
}
