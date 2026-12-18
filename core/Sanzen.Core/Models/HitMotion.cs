using System.Numerics;

namespace Sanzen.Core.Models;

/// <summary>
/// La posa dei colpi, sopra quella di chi cammina o sta fermo (<see cref="CharacterMotion"/>). Con un'arma sono tre in fila, <c>attack</c>,
/// <c>attack_2</c> e <c>attack_3</c>, e dopo <see cref="MotionSettings.ComboSeconds"/> senza colpire si riparte dal primo; se l'arma è ancora nel fodero
/// il colpo la estrae (<c>attack_draw</c>), e la fila comincia dopo. A mani nude i pugni si alternano, il primo è il destro, e fra l'uno e l'altro si
/// resta in guardia. Un colpo che comincia prima della fine dell'altro parte dalla posa in cui si è.
/// </summary>
internal sealed class HitMotion
{
    // In quanta parte della caricata un colpo entra dalla posa in cui si è: il resto è la lama che si ferma prima del taglio.
    private const float EnterShare = 0.7f;

    private readonly MotionSettings _settings;
    private readonly PoseClip[] _attacks;
    private readonly SwordCut[] _cuts;
    private readonly PoseClip? _drawing;
    private readonly SwordCut _drawingCut;
    private readonly PoseClip _guard;
    private readonly PoseClip _jabRight;
    private readonly PoseClip _jabLeft;
    private readonly int _pelvis;
    private readonly PoseRig _rig;
    private readonly Dictionary<PoseClip, SwordCut> _gestureCuts = [];
    private readonly Quaternion[] _rotations;
    private readonly Quaternion[] _from;
    private readonly Vector3[] _positions;
    private readonly Vector3[] _fromPositions;
    private PoseClip? _hit;
    private SwordCut _cut;
    private bool _isArmed;
    private bool _leftIsNext;
    private int _next;
    private bool _usesLegs;
    private float _time;
    private float _held;
    private float _sinceStrike = float.PositiveInfinity;

    // Da 0, la posa in cui si era, a 1, quella del colpo.
    private float _entered;

    public HitMotion(PoseRig rig, PoseClip[] attacks, PoseClip? drawing, PoseClip guard, PoseClip jabRight, PoseClip jabLeft, int pelvis, MotionSettings settings)
    {
        (_attacks, _drawing, _guard, _jabRight, _jabLeft, _pelvis, _settings, _rig) = (attacks, drawing, guard, jabRight, jabLeft, pelvis, settings, rig);
        _cuts = [.. attacks.Select(clip => SwordCut.Of(clip, rig))];
        _drawingCut = drawing is null ? default : SwordCut.Of(drawing, rig);
        _rotations = [.. attacks[0].Rotations.Select(_ => Quaternion.Identity)];
        _from = [.. _rotations];
        _positions = new Vector3[_rotations.Length];
        _fromPositions = new Vector3[_rotations.Length];
    }

    /// <summary>Quanto conta, da 0 a 1.</summary>
    public float Weight { get; private set; }

    /// <summary>Quanto la posa riguarda anche bacino e gambe, da 0 a 1.</summary>
    public float OfLegs { get; private set; }

    public IReadOnlyList<Quaternion> Rotations => _rotations;

    /// <summary>Gli spostamenti: il bacino, e la spalla che rientra.</summary>
    public IReadOnlyList<Vector3> Positions => _positions;

    /// <summary>Il colpo in corso; <c>null</c> in guardia e quando non si colpisce.</summary>
    public string? Playing => _hit is not null && _time < _hit.Length ? _hit.Name : null;

    /// <summary>Se il colpo in corso è con l'arma, il suo taglio; a che punto è lo dice <see cref="Time"/>.</summary>
    public SwordCut? Cut => _isArmed && Playing is not null ? _cut : null;

    /// <summary>Da quanto dura il colpo, senza le fermate.</summary>
    public float Time => _time;

    /// <summary>Vero se il colpo in corso chiude la fila.</summary>
    public bool IsLast => _isArmed && _attacks.Length > 1 && _hit == _attacks[^1];

    /// <summary>Da quanto dura il fendente d'estrazione, o <c>null</c>.</summary>
    public float? Drawing => _drawing is not null && _hit == _drawing && Playing is not null ? _time : null;

    /// <summary>Vero in un passo in cui la posa è ferma sul colpo andato a segno.</summary>
    public bool IsHeld => _held > 0f;

    /// <summary>
    /// Parte il gesto di un'abilità (SNZ-299), <paramref name="gesture"/>, con l'arma: come un colpo, dalla posa in cui si è, ma fuori dalla fila dei
    /// tre; il prossimo colpo ricomincia la fila.
    /// </summary>
    public void PlayGesture(PoseClip gesture)
    {
        if (!_gestureCuts.TryGetValue(gesture, out var cut))
        {
            cut = SwordCut.Of(gesture, _rig);
            _gestureCuts[gesture] = cut;
        }

        Begin(gesture, cut, armed: true);
        (_next, _sinceStrike) = (0, 0f);
    }

    public void Play(bool armed, bool isStowed)
    {
        Array.Copy(_rotations, _from, _from.Length);
        Array.Copy(_positions, _fromPositions, _positions.Length);
        _isArmed = armed;
        if (armed)
        {
            // Dall'ultimo colpo di arma, qualunque fosse: ognuno comincia da dove finisce quello prima.
            var isDrawing = isStowed && _drawing is not null;
            _next = isDrawing || _sinceStrike > _settings.ComboSeconds ? 0 : _next;
            (_hit, _cut) = isDrawing ? (_drawing!, _drawingCut) : (_attacks[_next], _cuts[_next]);
            _next = isDrawing ? 0 : (_next + 1) % _attacks.Length;
            _sinceStrike = 0f;
        }
        else
        {
            _hit = _leftIsNext ? _jabLeft : _jabRight;
        }

        _leftIsNext = !armed && !_leftIsNext;
        Enter();
    }

    private void Begin(PoseClip clip, SwordCut cut, bool armed)
    {
        Array.Copy(_rotations, _from, _from.Length);
        Array.Copy(_positions, _fromPositions, _positions.Length);
        (_isArmed, _hit, _cut, _leftIsNext) = (armed, clip, cut, false);
        Enter();
    }

    private void Enter()
    {
        _usesLegs = _hit!.Rotations[_pelvis] is not null;
        (_time, _entered, _held) = (0f, 0f, 0f);
        if (Weight <= 0f)
        {
            // Da fermi o camminando entra col suo peso, e basta.
            _entered = 1f;
            OfLegs = _usesLegs ? 1f : 0f;
        }
    }

    /// <summary>La lama ha colpito: la posa si ferma per <paramref name="seconds"/> secondi.</summary>
    public void Hold(float seconds) => _held = Cut is null ? 0f : seconds;

    public void Step(float seconds)
    {
        _sinceStrike += seconds;
        if (_hit is null)
        {
            return;
        }

        var held = Math.Min(_held, seconds);
        _held -= held;
        seconds -= held;
        _time += seconds;
        var leavesAt = _isArmed ? _hit.Length - _settings.AttackFadeOutSeconds : _hit.Length + _settings.GuardSeconds;
        Weight = Math.Clamp(
            Weight + (_time < leavesAt
                ? seconds / _settings.AttackFadeInSeconds
                : -seconds / (_isArmed ? _settings.AttackFadeOutSeconds : _settings.GuardFadeOutSeconds)),
            0f,
            1f);
        if (_time >= leavesAt)
        {
            _leftIsNext = false;
            if (Weight <= 0f)
            {
                _hit = null;
                return;
            }
        }

        // Il colpo che segue un altro usa buona parte della sua caricata per arrivare alla sua posa: la lama non salta da dov'era.
        _entered = Math.Min(1f, _entered + (seconds / (_isArmed ? Math.Max(_settings.AttackFadeInSeconds, _cut.From * EnterShare) : _settings.AttackFadeInSeconds)));
        OfLegs = Math.Clamp(OfLegs + ((_usesLegs ? seconds : -seconds) / _settings.AttackFadeInSeconds), 0f, 1f);
        var inGuard = !_isArmed && _time >= _hit.Length;
        var (clip, time) = inGuard ? (_guard, (_time - _hit.Length) % _guard.Length) : (_hit, _time);
        for (var bone = 0; bone < _rotations.Length; bone++)
        {
            if (clip.Rotation(bone, time) is { } rotation)
            {
                _rotations[bone] = _entered < 1f ? Quaternion.Slerp(_from[bone], rotation, _entered) : rotation;
            }

            if (bone != _pelvis)
            {
                _positions[bone] = Vector3.Lerp(_fromPositions[bone], clip.Position(bone, time) ?? Vector3.Zero, _entered);
            }
            else if (clip.Position(bone, time) is { } position)
            {
                _positions[bone] = Vector3.Lerp(_fromPositions[bone], position, _entered);
            }
        }
    }
}
