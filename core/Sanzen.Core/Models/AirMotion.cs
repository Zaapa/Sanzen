using System.Numerics;

namespace Sanzen.Core.Models;

/// <summary>
/// La posa di chi non ha un pavimento sotto i piedi (SNZ-118), per <see cref="CharacterMotion"/>: stacco, volo e atterraggio. A che punto è il
/// volo lo dice la velocità verticale, non il tempo: chi batte la testa, o cade dal soppalco, ha la posa di ciò che gli sta succedendo.
/// Da fermi il salto è a gambe unite (<c>jump</c>), in corsa è una falcata (<c>leap</c>), con davanti la gamba che c'era già; e
/// a terra le ginocchia si piegano (<c>land</c>), tanto quanto si arrivava forte, e meno correndo.
/// </summary>
internal sealed class AirMotion
{
    // Di quanto, in parte del volo, la velocità vista può discostarsi dal tempo passato dallo stacco: quella degli altri arriva in ritardo.
    private const float MostDrift = 0.25f;

    // Al più quanta parte del volo passa in un secondo: chi cade senza aver saltato arriva alla posa senza scatti.
    private const float MostPace = 5f;

    // Sotto questa parte della velocità di un salto, arrivando a terra non ci si piega.
    private const float SoftLanding = 0.25f;

    // In secondi: quanto a lungo conta la velocità di prima, per chi è visto da lontano e nell'ultimo tratto sembra rallentare.
    private const float FallSeconds = 0.2f;

    // Di corsa quanto resta del piegarsi, e quanta parte dell'animazione passa prima che cominci a sparire.
    private const float RunningShare = 0.4f;
    private const float FadeFrom = 0.3f;

    private readonly PoseRig _rig;
    private readonly MotionSettings _settings;
    private readonly PoseClip? _jump;
    private readonly PoseClip? _leap;
    private readonly PoseClip? _land;
    private readonly int[] _twins;

    private bool _wasAirborne;
    private bool _isMirrored;

    // Saltando di fila il volo di prima finisce mentre comincia quello nuovo: com'era rimasto, e quanto conta ancora.
    private (float Phase, float Share, bool IsMirrored) _last;
    private float _ofLast;

    private float _sinceJump = float.PositiveInfinity;
    private float _linear;
    private float _phase;
    private float _share;
    private float _falling;
    private float _landTime;
    private float _landing;

    /// <summary>Chi non ha le animazioni del salto resta in piedi anche per aria.</summary>
    public AirMotion(PoseRig rig, PoseClip? jump, PoseClip? leap, PoseClip? land, MotionSettings settings)
    {
        (_rig, _jump, _leap, _land, _settings) = (rig, jump, leap ?? jump, land, settings);
        _twins = TwinsOf(rig);
    }

    /// <summary>Per ogni osso, quello dell'altra parte; chi sta in mezzo è il suo.</summary>
    public static int[] TwinsOf(PoseRig rig) => [.. rig.Names.Select(name => name[^2..] switch
    {
        "_l" => rig.Find(name[..^2] + "_r"),
        "_r" => rig.Find(name[..^2] + "_l"),
        _ => rig.Find(name),
    })];

    /// <summary>Quanto conta il volo, da 0 a 1.</summary>
    public float Weight => _jump is null ? 0f : _linear * _linear * (3f - (2f * _linear));

    /// <summary>A che punto è il volo: 0 lo stacco, mezzo la cima, 1 l'arrivo.</summary>
    public float Phase => _phase;

    /// <summary>Quanto è una falcata, da 0 (a gambe unite) a 1.</summary>
    public float LeapShare => _share;

    /// <summary>Quanto conta l'atterraggio, da 0 a 1.</summary>
    public float LandWeight { get; private set; }

    /// <summary>Quanto forte si è arrivati a terra in questo passo, dove 1 è un salto; 0 se non si è arrivati.</summary>
    public float Touchdown { get; private set; }

    /// <summary>Ci si stacca adesso, saltando.</summary>
    public void Jump() => _sinceJump = 0f;

    /// <param name="seconds">Quanto dura il passo.</param>
    /// <param name="isAirborne">Non c'è un pavimento sotto i piedi.</param>
    /// <param name="vertical">La velocità verticale.</param>
    /// <param name="takeOff">Quella con cui questo personaggio si stacca.</param>
    /// <param name="flightSeconds">Quanto dura un suo salto sul piano.</param>
    /// <param name="share">Quanto va forte in avanti, da 0 (fermo, o all'indietro) a 1 (di corsa).</param>
    /// <param name="isRightAhead">La coscia destra sta davanti alla sinistra.</param>
    /// <param name="lying">Quanto è disteso, da 0 a 1: chi salta da una scivolata ha più strada da fare.</param>
    /// <param name="isFirst">È il primo passo di tutti: chi compare per aria è già in volo.</param>
    public void Step(float seconds, bool isAirborne, float vertical, float takeOff, float flightSeconds, float share, bool isRightAhead, float lying, bool isFirst)
    {
        Touchdown = 0f;
        if (isAirborne && (!_wasAirborne || _sinceJump == 0f))
        {
            (_last, _ofLast) = ((_phase, _share, _isMirrored), _linear > 0f ? 1f : 0f);
            (_phase, _share, _isMirrored) = (_sinceJump == 0f ? 0f : 0.5f, share, isRightAhead);
        }

        if (isAirborne)
        {
            var now = takeOff > 0f ? Math.Clamp((takeOff - vertical) / (2f * takeOff), 0f, 1f) : 0.5f;
            if (float.IsFinite(_sinceJump) && flightSeconds > 0f)
            {
                var expected = _sinceJump / flightSeconds;
                now = Math.Clamp(now, Math.Min(1f, expected - MostDrift), expected + MostDrift);
            }

            // Solo avanti: le posizioni che arrivano dalla rete tremano.
            _phase = Math.Clamp(now, _phase, _phase + (MostPace * seconds));
            _share += (share - _share) * (1f - MathF.Exp(-seconds / _settings.TurnSeconds));
            _falling = Math.Max(-vertical, _falling * MathF.Exp(-seconds / FallSeconds));
            _sinceJump += seconds;
        }
        else if (_wasAirborne)
        {
            Touchdown = takeOff > 0f ? _falling / takeOff : 0f;
            _landing = Touchdown > SoftLanding ? Math.Min(1f, Touchdown) : 0f;
            (_landTime, _falling, _sinceJump) = (0f, 0f, float.PositiveInfinity);
        }
        else
        {
            _landTime += seconds;
            _sinceJump = float.PositiveInfinity;
        }

        _linear = isFirst ? (isAirborne ? 1f : 0f)
            : Math.Clamp(_linear + (isAirborne ? seconds / (_settings.AirInSeconds * (1f + (2f * lying))) : -seconds / _settings.AirOutSeconds), 0f, 1f);
        _ofLast = Math.Max(0f, _ofLast - (seconds / _settings.AirInSeconds));
        _wasAirborne = isAirborne;
        var left = _land is null ? 0f : 1f - Math.Clamp(((_landTime / _land.Length) - FadeFrom) / (1f - FadeFrom), 0f, 1f);
        LandWeight = _landing * left * left * (3f - (2f * left)) * float.Lerp(1f, RunningShare, isAirborne ? _share : share);
    }

    /// <summary>L'osso in piedi, com'è nel volo e nell'atterraggio di adesso.</summary>
    public (Quaternion Rotation, Vector3 Position) Pose(int bone, Quaternion rotation, Vector3 position)
    {
        if (LandWeight > 0f)
        {
            rotation = Quaternion.Slerp(rotation, _land!.Rotation(bone, _landTime) ?? Quaternion.Identity, LandWeight);
            position = Vector3.Lerp(position, _land.Position(bone, _landTime) ?? Vector3.Zero, LandWeight);
        }

        if (Weight is > 0f and var weight)
        {
            var (turn, shift) = Flight(bone, _phase, _share, _isMirrored);
            if (_ofLast > 0f)
            {
                var (lastTurn, lastShift) = Flight(bone, _last.Phase, _last.Share, _last.IsMirrored);
                var last = _ofLast * _ofLast * (3f - (2f * _ofLast));
                (turn, shift) = (Quaternion.Slerp(turn, lastTurn, last), Vector3.Lerp(shift, lastShift, last));
            }

            (rotation, position) = (Quaternion.Slerp(rotation, turn, weight), Vector3.Lerp(position, shift, weight));
        }

        return (rotation, position);
    }

    private (Quaternion Rotation, Vector3 Position) Flight(int bone, float phase, float share, bool isMirrored)
    {
        var (jump, leap) = (Of(_jump!, _twins, bone, phase, false), Of(_leap!, _twins, bone, phase, isMirrored));
        return (Quaternion.Slerp(jump.Rotation, leap.Rotation, share), Vector3.Lerp(jump.Position, leap.Position, share));
    }

    /// <summary>Un osso di una posa, anche allo specchio: l'osso dell'altra parte, con destra e sinistra scambiate. A riposo le ossa non sono girate.</summary>
    public static (Quaternion Rotation, Vector3 Position) Of(PoseClip clip, int[] twins, int bone, float phase, bool isMirrored)
    {
        var from = isMirrored ? twins[bone] : bone;
        var (rotation, position) = (clip.Rotation(from, phase * clip.Length) ?? Quaternion.Identity, clip.Position(from, phase * clip.Length) ?? Vector3.Zero);
        return isMirrored ? (new Quaternion(rotation.X, -rotation.Y, -rotation.Z, rotation.W), position with { X = -position.X }) : (rotation, position);
    }
}
