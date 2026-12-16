using System.Numerics;

namespace Sanzen.Core.Models;

/// <summary>
/// Lo scudo alzato (SNZ-190), sopra la posa di chi sta fermo, cammina o colpisce (<see cref="CharacterMotion"/>): solo busto, testa e braccia, con le
/// animazioni <c>shield_</c> di <c>base_animazioni.bbmodel</c> (SNZ-191). Si alza con <c>shield_raise</c>, si tiene con <c>shield_hold</c>, si
/// abbassa con <c>shield_lower</c>; un colpo parato fa <c>shield_block</c> e la parata perfetta <c>shield_parry</c>, e poi si torna in guardia.
/// Chi non ha <c>shield_hold</c> non mostra lo scudo. Mentre colpisce, il braccio dello scudo resta in guardia e l'altro colpisce.
/// </summary>
internal sealed class ShieldMotion
{
    public const string Raise = "shield_raise";
    public const string Hold = "shield_hold";
    public const string Block = "shield_block";
    public const string Parry = "shield_parry";
    public const string Lower = "shield_lower";

    private readonly PoseClip? _hold;
    private readonly PoseClip? _raise;
    private readonly PoseClip? _block;
    private readonly PoseClip? _parry;
    private readonly PoseClip? _lower;
    private readonly bool[] _isUpper;
    private readonly bool[] _isOfShield;
    private PoseClip? _playing;
    private float _time;
    private float _holdTime;
    private bool _isUp;

    public ShieldMotion(PoseRig rig, IReadOnlyDictionary<string, PoseClip> clips)
    {
        _hold = clips.GetValueOrDefault(Hold);
        _raise = clips.GetValueOrDefault(Raise);
        _block = clips.GetValueOrDefault(Block);
        _parry = clips.GetValueOrDefault(Parry);
        _lower = clips.GetValueOrDefault(Lower);
        _isUpper = [.. rig.Names.Select(name => name is "torso" or "head" or "upper_arm_l" or "forearm_l" or "hand_l" or "upper_arm_r" or "forearm_r" or "hand_r")];
        _isOfShield = [.. rig.Names.Select(name => name is "upper_arm_l" or "forearm_l" or "hand_l")];
    }

    /// <summary>Quanto conta lo scudo sulla posa, da 0 a 1.</summary>
    public float Weight { get; private set; }

    /// <summary>L'animazione dello scudo che si vede adesso; <c>null</c> se è giù.</summary>
    public string? Playing => Weight > 0f ? (_playing ?? _hold)?.Name : null;

    /// <summary>Un colpo parato: lo scudo cede e torna in guardia. Con lo scudo giù non fa niente.</summary>
    public void PlayBlock() => Strike(_block);

    /// <summary>La parata perfetta: lo scudo spinge avanti e torna in guardia. Con lo scudo giù non fa niente.</summary>
    public void PlayParry() => Strike(_parry);

    /// <param name="seconds">Quanto dura il passo.</param>
    /// <param name="isUp">Se lo scudo va alzato.</param>
    public void Step(float seconds, bool isUp)
    {
        if (_hold is null)
        {
            return;
        }

        if (isUp != _isUp)
        {
            _isUp = isUp;
            (_playing, _time) = (isUp ? _raise : _lower, 0f);
        }

        _time += seconds;
        _holdTime = (_holdTime + seconds) % _hold.Length;
        if (_playing is { } playing && _time >= playing.Length)
        {
            _playing = null;
        }

        // Su: entra con la sua animazione, o subito. Giù: esce con la sua, che finisce nella posa di chi sta fermo, o in un attimo.
        var fade = _isUp ? _raise?.Length ?? 0f : _lower?.Length ?? 0f;
        var step = fade > 0f ? seconds / fade : 1f;
        Weight = Math.Clamp(Weight + (_isUp ? step : -step), 0f, 1f);
        if (!_isUp && Weight <= 0f)
        {
            _playing = null;
        }
    }

    /// <summary>La rotazione dell'osso <paramref name="bone"/> con lo scudo sopra <paramref name="rotation"/>.</summary>
    public Quaternion Pose(int bone, Quaternion rotation) =>
        Weight > 0f && _isUpper[bone] && Now(bone) is { } wanted ? Quaternion.Slerp(rotation, wanted, Weight) : rotation;

    /// <summary>Il braccio dello scudo sopra un colpo: resta in guardia.</summary>
    public Quaternion PoseOfShield(int bone, Quaternion rotation) => _isOfShield[bone] ? Pose(bone, rotation) : rotation;

    /// <summary>Lo spostamento dell'osso: la spalla dello scudo che viene avanti.</summary>
    public Vector3 Shift(int bone, Vector3 position)
    {
        if (Weight <= 0f || !_isUpper[bone])
        {
            return position;
        }

        var (clip, time) = Current;
        return clip?.Position(bone, time) is { } wanted ? Vector3.Lerp(position, wanted, Weight) : position;
    }

    private Quaternion? Now(int bone)
    {
        var (clip, time) = Current;
        return clip?.Rotation(bone, time);
    }

    private (PoseClip? Clip, float Time) Current => _playing is { } playing ? (playing, Math.Min(_time, playing.Length)) : (_hold, _holdTime);

    private void Strike(PoseClip? clip)
    {
        if (_isUp && clip is not null)
        {
            (_playing, _time) = (clip, 0f);
        }
    }
}
