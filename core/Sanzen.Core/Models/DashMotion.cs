using System.Numerics;

namespace Sanzen.Core.Models;

/// <summary>
/// La posa di chi scatta (SNZ-113), per <see cref="CharacterMotion"/>: un affondo verso dove si va (<c>dash</c>), o un balzo indietro
/// (<c>dash_back</c>) se si va alle proprie spalle; di lato è l'affondo, coi piedi girati. Dura quanto il dash di quel personaggio. Davanti
/// va la gamba che c'era già: se è la destra, la posa è allo specchio.
/// </summary>
internal sealed class DashMotion(PoseRig rig, PoseClip? ahead, PoseClip? back, MotionSettings settings)
{
    private readonly int[] _twins = AirMotion.TwinsOf(rig);
    private readonly PoseClip? _back = back ?? ahead;

    private bool _wasDashing;
    private bool _isMirrored;
    private float _time;
    private float _linear;
    private float _ofBack;
    private float _inSeconds;

    /// <summary>Quanto conta, da 0 a 1; chi non ha l'animazione corre.</summary>
    public float Weight => ahead is null ? 0f : _linear * _linear * (3f - (2f * _linear));

    /// <param name="seconds">Quanto dura il passo.</param>
    /// <param name="isDashing">Sta scattando.</param>
    /// <param name="isBackward">Va alle proprie spalle.</param>
    /// <param name="isRightAhead">La coscia destra sta davanti alla sinistra.</param>
    /// <param name="lying">Quanto è disteso, da 0 a 1: chi scatta da una scivolata ha più strada da fare.</param>
    /// <param name="isFirst">È il primo passo di tutti: chi compare scattando è già nella posa.</param>
    public void Step(float seconds, bool isDashing, bool isBackward, bool isRightAhead, float lying, bool isFirst)
    {
        if (isDashing && !_wasDashing)
        {
            (_time, _isMirrored, _ofBack) = (0f, isRightAhead, isBackward ? 1f : 0f);
            _inSeconds = settings.DashInSeconds * (1f + (2f * lying));
        }
        else
        {
            _time += seconds;
        }

        // Da che parte va si sa un attimo dopo che è cominciato: la velocità a schermo si liscia.
        _ofBack += ((isBackward ? 1f : 0f) - _ofBack) * (isDashing ? 1f - MathF.Exp(-seconds / settings.DashInSeconds) : 0f);
        _linear = isFirst ? (isDashing ? 1f : 0f) : Math.Clamp(_linear + (isDashing ? seconds / _inSeconds : -seconds / settings.DashOutSeconds), 0f, 1f);
        _wasDashing = isDashing;
    }

    /// <summary>L'osso com'è in questo istante di un dash che dura <paramref name="dashSeconds"/>.</summary>
    public (Quaternion Rotation, Vector3 Position) Pose(int bone, float dashSeconds)
    {
        var share = dashSeconds > 0f ? Math.Min(1f, _time / dashSeconds) : 1f;
        var (turn, shift) = AirMotion.Of(ahead!, _twins, bone, share, _isMirrored);
        if (_ofBack <= 0.001f)
        {
            return (turn, shift);
        }

        var (backTurn, backShift) = AirMotion.Of(_back!, _twins, bone, share, _isMirrored);
        return (Quaternion.Slerp(turn, backTurn, _ofBack), Vector3.Lerp(shift, backShift, _ofBack));
    }
}
