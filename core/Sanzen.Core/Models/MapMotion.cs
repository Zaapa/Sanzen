using System.Numerics;

namespace Sanzen.Core.Models;

/// <summary>
/// La pergamena della mappa del dungeon tenuta con due mani (SNZ-243), sopra la posa di chi sta fermo o cammina (<see cref="CharacterMotion"/>):
/// solo busto, testa e braccia, con le animazioni <c>map_</c> di <c>base_animazioni.bbmodel</c>. Si estrae con <c>map_draw</c>, si tiene con
/// <c>map_hold</c>, si ripone con <c>map_stow</c>, che finisce nella posa di chi sta fermo; da lì la posa del passo torna sfumando in
/// <see cref="MotionSettings.BlendSeconds"/>, come entra. Ripensandoci a metà, il gesto contrario riparte dalla stessa posa: <c>map_stow</c> è
/// <c>map_draw</c> al contrario. Chi non ha <c>map_hold</c> non cambia posa; senza <c>map_draw</c> o <c>map_stow</c> la posa entra o esce sfumando.
/// Che cosa fa la pergamena in ogni istante (se si vede, quanto è aperta) lo dice <see cref="MapScrollOpening"/>.
/// </summary>
internal sealed class MapMotion(PoseRig rig, IReadOnlyDictionary<string, PoseClip> clips, MotionSettings settings)
{
    public const string Draw = "map_draw";
    public const string Hold = "map_hold";
    public const string Stow = "map_stow";

    private readonly PoseClip? _draw = clips.GetValueOrDefault(Draw);
    private readonly PoseClip? _hold = clips.GetValueOrDefault(Hold);
    private readonly PoseClip? _stow = clips.GetValueOrDefault(Stow);
    private readonly bool[] _isUpper = [.. rig.Names.Select(name => name is "torso" or "head" or "upper_arm_l" or "forearm_l" or "hand_l" or "upper_arm_r" or "forearm_r" or "hand_r")];
    private PoseClip? _playing;
    private float _time;
    private float _holdTime;
    private bool _isHeld;

    /// <summary>Quanto conta la pergamena sulla posa, da 0 a 1.</summary>
    public float Weight { get; private set; }

    /// <summary>L'animazione della pergamena che si vede adesso; <c>null</c> se non c'è.</summary>
    public string? Playing => Weight > 0f || _isHeld ? Current.Clip?.Name : null;

    /// <summary>A che punto è <see cref="Playing"/>, in secondi.</summary>
    public float Time => Current.Time;

    /// <param name="seconds">Quanto dura il passo.</param>
    /// <param name="isHeld">Se la pergamena è in mano.</param>
    public void Step(float seconds, bool isHeld)
    {
        if (_hold is null)
        {
            return;
        }

        if (isHeld != _isHeld)
        {
            Turn(isHeld);
        }

        _time += seconds;
        _holdTime = (_holdTime + seconds) % _hold.Length;
        if (_playing is { } drawing && ReferenceEquals(drawing, _draw) && _time >= drawing.Length)
        {
            (_playing, _holdTime) = (null, 0f);
        }

        // Riponendola, la posa resta finché la pergamena non è via e le braccia non sono giù; poi la lascia.
        var stays = _isHeld || (_playing is { } stowing && ReferenceEquals(stowing, _stow) && _time < stowing.Length);
        var step = settings.BlendSeconds > 0f ? seconds / settings.BlendSeconds : 1f;
        Weight = Math.Clamp(Weight + (stays ? step : -step), 0f, 1f);
        if (!_isHeld && Weight <= 0f)
        {
            (_playing, _time, _holdTime) = (null, 0f, 0f);
        }
    }

    /// <summary>La rotazione dell'osso <paramref name="bone"/> con la pergamena sopra <paramref name="rotation"/>.</summary>
    public Quaternion Pose(int bone, Quaternion rotation)
    {
        if (Weight <= 0f || !_isUpper[bone])
        {
            return rotation;
        }

        var (clip, time) = Current;
        return clip?.Rotation(bone, time) is { } wanted ? Quaternion.Slerp(rotation, wanted, Weight) : rotation;
    }

    /// <summary>Lo spostamento dell'osso con la pergamena sopra <paramref name="position"/>.</summary>
    public Vector3 Shift(int bone, Vector3 position)
    {
        if (Weight <= 0f || !_isUpper[bone])
        {
            return position;
        }

        var (clip, time) = Current;
        return clip?.Position(bone, time) is { } wanted ? Vector3.Lerp(position, wanted, Weight) : position;
    }

    // Senza un gesto in corso: map_hold, in mano o mentre svanisce; finito map_stow, la sua ultima posa (quella di chi sta fermo).
    private (PoseClip? Clip, float Time) Current => _playing is { } playing ? (playing, Math.Min(_time, playing.Length)) : (_hold, _holdTime);

    private void Turn(bool isHeld)
    {
        var (from, elapsed) = (_playing, Math.Min(_time, _playing?.Length ?? 0f));
        _isHeld = isHeld;
        var next = isHeld ? _draw : _stow;
        if (next is null)
        {
            (_playing, _time) = (null, 0f);
            return;
        }

        // Dal gesto contrario a metà si riparte dalla stessa posa; da fermi o con la pergamena in mano, dall'inizio.
        var mirrored = from is not null && !ReferenceEquals(from, next) ? Math.Max(0f, next.Length - elapsed) : 0f;
        (_playing, _time) = (next, Weight > 0f ? mirrored : 0f);
    }
}
