using System.Numerics;

namespace Sanzen.Core.Models;

/// <summary>
/// La pergamena della mappa del dungeon tenuta con due mani (SNZ-243), sopra la posa di chi sta fermo o cammina (<see cref="CharacterMotion"/>):
/// solo busto, testa e braccia, con l'animazione <c>map_hold</c> di <c>base_animazioni.bbmodel</c>, che entra ed esce sfumando in
/// <see cref="MotionSettings.BlendSeconds"/>. Chi non ha <c>map_hold</c> (finché la posa non c'è) non cambia posa: la pergamena la tiene
/// lo stesso il segnaposto del gioco.
/// </summary>
internal sealed class MapMotion(PoseRig rig, IReadOnlyDictionary<string, PoseClip> clips, MotionSettings settings)
{
    public const string Hold = "map_hold";

    private readonly PoseClip? _hold = clips.GetValueOrDefault(Hold);
    private readonly bool[] _isUpper = [.. rig.Names.Select(name => name is "torso" or "head" or "upper_arm_l" or "forearm_l" or "hand_l" or "upper_arm_r" or "forearm_r" or "hand_r")];
    private float _time;

    /// <summary>Quanto conta la pergamena sulla posa, da 0 a 1.</summary>
    public float Weight { get; private set; }

    /// <param name="seconds">Quanto dura il passo.</param>
    /// <param name="isHeld">Se la pergamena è in mano.</param>
    public void Step(float seconds, bool isHeld)
    {
        if (_hold is null)
        {
            return;
        }

        _time = _hold.Loops ? (_time + seconds) % _hold.Length : Math.Min(_time + seconds, _hold.Length);
        var step = settings.BlendSeconds > 0f ? seconds / settings.BlendSeconds : 1f;
        Weight = Math.Clamp(Weight + (isHeld ? step : -step), 0f, 1f);
        _time = Weight <= 0f ? 0f : _time;
    }

    /// <summary>La rotazione dell'osso <paramref name="bone"/> con la pergamena sopra <paramref name="rotation"/>.</summary>
    public Quaternion Pose(int bone, Quaternion rotation) =>
        Weight > 0f && _isUpper[bone] && _hold!.Rotation(bone, _time) is { } wanted ? Quaternion.Slerp(rotation, wanted, Weight) : rotation;

    /// <summary>Lo spostamento dell'osso con la pergamena sopra <paramref name="position"/>.</summary>
    public Vector3 Shift(int bone, Vector3 position) =>
        Weight > 0f && _isUpper[bone] && _hold!.Position(bone, _time) is { } wanted ? Vector3.Lerp(position, wanted, Weight) : position;
}
