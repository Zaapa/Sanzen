using System.Numerics;

namespace Sanzen.Core.Models;

/// <summary>
/// Le pose del lavoro a mano alla Fucina (SNZ-276, le clip <c>forge_</c> di <c>base_fucina.bbmodel</c>, SNZ-277), sopra la posa di chi sta fermo
/// o cammina (<see cref="CharacterMotion"/>): solo busto, testa e braccia, come la pergamena della mappa. Ogni gesto fa ripartire la sua clip
/// dall'inizio (<see cref="Play"/>), che si ferma sull'ultima posa finché non ne arriva un altro; la posa entra e, smesso il lavoro
/// (<see cref="Stop"/>), esce sfumando in <see cref="MotionSettings.BlendSeconds"/>. Una clip che non c'è non cambia niente, e chi non ha le
/// clip della Fucina non cambia posa.
/// </summary>
internal sealed class ForgeMotion(PoseRig rig, IReadOnlyDictionary<string, PoseClip> clips, MotionSettings settings)
{
    private readonly bool[] _isUpper = [.. rig.Names.Select(name => name is "torso" or "head" or "upper_arm_l" or "forearm_l" or "hand_l" or "upper_arm_r" or "forearm_r" or "hand_r")];
    private PoseClip? _playing;
    private float _time;
    private bool _isOn;

    /// <summary>Quanto contano le pose della Fucina sulla posa, da 0 a 1.</summary>
    public float Weight { get; private set; }

    /// <summary>La clip della Fucina che si vede adesso; <c>null</c> se non c'è.</summary>
    public string? Playing => Weight > 0f || _isOn ? _playing?.Name : null;

    /// <summary>A che punto è <see cref="Playing"/>, in secondi, al più la sua durata.</summary>
    public float Time => _playing is { } playing ? Math.Min(_time, playing.Length) : 0f;

    /// <summary>Fa ripartire la clip <paramref name="clip"/> dall'inizio, se c'è.</summary>
    public void Play(string clip)
    {
        if (clips.GetValueOrDefault(clip) is { } found)
        {
            (_playing, _time, _isOn) = (found, 0f, true);
        }
    }

    /// <summary>Smesso il lavoro: la posa esce sfumando.</summary>
    public void Stop() => _isOn = false;

    /// <param name="seconds">Quanto dura il passo.</param>
    /// <param name="isAllowed">Se adesso le pose possono vedersi (non da morti né a terra).</param>
    public void Step(float seconds, bool isAllowed)
    {
        _time += seconds;
        var step = settings.BlendSeconds > 0f ? seconds / settings.BlendSeconds : 1f;
        Weight = Math.Clamp(Weight + (_isOn && isAllowed && _playing is not null ? step : -step), 0f, 1f);
        if (!_isOn && Weight <= 0f)
        {
            (_playing, _time) = (null, 0f);
        }
    }

    /// <summary>La rotazione dell'osso <paramref name="bone"/> con la posa della Fucina sopra <paramref name="rotation"/>.</summary>
    public Quaternion Pose(int bone, Quaternion rotation)
    {
        if (Weight <= 0f || !_isUpper[bone] || _playing is not { } playing)
        {
            return rotation;
        }

        return playing.Rotation(bone, Time) is { } wanted ? Quaternion.Slerp(rotation, wanted, Weight) : rotation;
    }

    /// <summary>Lo spostamento dell'osso con la posa della Fucina sopra <paramref name="position"/>.</summary>
    public Vector3 Shift(int bone, Vector3 position)
    {
        if (Weight <= 0f || !_isUpper[bone] || _playing is not { } playing)
        {
            return position;
        }

        return playing.Position(bone, Time) is { } wanted ? Vector3.Lerp(position, wanted, Weight) : position;
    }
}
