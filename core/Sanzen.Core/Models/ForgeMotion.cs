using System.Numerics;

namespace Sanzen.Core.Models;

/// <summary>
/// Le pose del lavoro a mano alla Fucina (SNZ-276, le clip <c>forge_</c> di <c>base_fucina.bbmodel</c>, SNZ-277), sopra la posa di chi sta fermo
/// o cammina (<see cref="CharacterMotion"/>): solo busto, testa e braccia, come la pergamena della mappa. Ogni gesto fa ripartire la sua clip
/// dall'inizio (<see cref="Play"/>), che si ferma sull'ultima posa finché non ne arriva un altro; la posa entra e, smesso il lavoro
/// (<see cref="Stop"/>), esce sfumando in <see cref="MotionSettings.BlendSeconds"/>. Una clip che non c'è non cambia niente, e chi non ha le
/// clip della Fucina non cambia posa.
/// <para>SNZ-284, il Laboratorio (le clip <c>alch_</c> di <c>base_laboratorio.bbmodel</c>, SNZ-285): una clip «sopra» (<see cref="PlayOver"/>: il soffietto della sinistra mentre la destra mescola) muove solo le ossa che ha,
/// una volta, sopra la clip che c'è.</para>
/// <para>SNZ-377: lo strumento si muove solo col comando del giocatore. Ogni gesto fa la sua clip una volta, anche se è in ciclo (un colpo del
/// pestello, un giro del mestolo), e arrivati alla postazione la posa è tenuta ferma sul primo fotogramma (<see cref="Hold"/>).</para>
/// </summary>
internal sealed class ForgeMotion(PoseRig rig, IReadOnlyDictionary<string, PoseClip> clips, MotionSettings settings)
{
    private readonly bool[] _isUpper = [.. rig.Names.Select(name => name is "torso" or "head" or "upper_arm_l" or "forearm_l" or "hand_l" or "upper_arm_r" or "forearm_r" or "hand_r")];
    private PoseClip? _playing;
    private PoseClip? _over;
    private float _overTime;
    private float _time;
    private bool _isOn;
    private bool _isHeld;

    /// <summary>Quanto contano le pose della Fucina sulla posa, da 0 a 1.</summary>
    public float Weight { get; private set; }

    /// <summary>La clip della Fucina che si vede adesso; <c>null</c> se non c'è.</summary>
    public string? Playing => Weight > 0f || _isOn ? _playing?.Name : null;

    /// <summary>A che punto è <see cref="Playing"/>, in secondi: al più la sua durata (una volta per gesto, SNZ-377).</summary>
    public float Time => _playing is { } playing ? Math.Min(_time, playing.Length) : 0f;

    /// <summary>Vero se non c'è un gesto in corso: la clip è finita, è tenuta ferma (<see cref="Hold"/>) o non c'è.</summary>
    public bool IsDone => _playing is not { } playing || _isHeld || _time >= playing.Length;

    /// <summary>La clip «sopra» che si vede adesso (<see cref="PlayOver"/>); <c>null</c> se non c'è o è finita.</summary>
    public string? Over => _over?.Name;

    /// <summary>Fa ripartire la clip <paramref name="clip"/> dall'inizio, se c'è.</summary>
    public void Play(string clip)
    {
        if (clips.GetValueOrDefault(clip) is { } found)
        {
            (_playing, _time, _isOn, _isHeld) = (found, 0f, true, false);
        }
    }

    /// <summary>La clip <paramref name="clip"/>, se c'è, ferma sul suo primo fotogramma: lo strumento in mano, pronto, finché non arriva un gesto.</summary>
    public void Hold(string clip)
    {
        if (clips.GetValueOrDefault(clip) is { } found)
        {
            (_playing, _time, _isOn, _isHeld) = (found, 0f, true, true);
        }
    }

    /// <summary>
    /// La clip <paramref name="clip"/>, se c'è, una volta sopra quella che c'è: solo le ossa che muove, dall'inizio alla fine; poi resta la clip
    /// di sotto.
    /// </summary>
    public void PlayOver(string clip)
    {
        if (clips.GetValueOrDefault(clip) is { } found)
        {
            (_over, _overTime) = (found, 0f);
        }
    }

    /// <summary>Smesso il lavoro: la posa esce sfumando.</summary>
    public void Stop() => (_isOn, _over) = (false, null);

    /// <param name="seconds">Quanto dura il passo.</param>
    /// <param name="isAllowed">Se adesso le pose possono vedersi (non da morti né a terra).</param>
    public void Step(float seconds, bool isAllowed)
    {
        _time += _isHeld ? 0f : seconds;
        _overTime += seconds;
        if (_over is { Loops: false } over && _overTime >= over.Length)
        {
            _over = null;
        }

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

        var posed = playing.Rotation(bone, Time) is { } wanted ? Quaternion.Slerp(rotation, wanted, Weight) : rotation;
        return _over is { } over && over.Rotation(bone, TimeIn(over, _overTime)) is { } above ? Quaternion.Slerp(posed, above, Weight) : posed;
    }

    /// <summary>Lo spostamento dell'osso con la posa della Fucina sopra <paramref name="position"/>.</summary>
    public Vector3 Shift(int bone, Vector3 position)
    {
        if (Weight <= 0f || !_isUpper[bone] || _playing is not { } playing)
        {
            return position;
        }

        var posed = playing.Position(bone, Time) is { } wanted ? Vector3.Lerp(position, wanted, Weight) : position;
        return _over is { } over && over.Position(bone, TimeIn(over, _overTime)) is { } above ? Vector3.Lerp(posed, above, Weight) : posed;
    }

    private static float TimeIn(PoseClip clip, float time) => clip.Loops && clip.Length > 0f ? time % clip.Length : Math.Min(time, clip.Length);
}
