using System.Numerics;

namespace Sanzen.Core.Models;

/// <summary>
/// Il gesto di estrarre e di riporre l'arma, sopra la posa di chi sta fermo, cammina, corre o è in volo (<see cref="CharacterMotion"/>): solo
/// busto e braccia, mentre la testa resta alla mira. È un'animazione sola: a metà la mano è sull'arma, e riporre è la stessa all'indietro. Così
/// si può cambiare idea in ogni momento, e l'arma è sempre da una parte o dall'altra.
/// </summary>
internal sealed class DrawMotion
{
    // Quanta parte del gesto serve per entrarci, e per uscirne.
    private const float EaseShare = 0.35f;

    // In quanto un colpo toglie il gesto che era a metà, in secondi: quanto ci mette il colpo a prendere il corpo.
    private const float CutSeconds = 0.05f;

    // Per quanto chi è morto tiene l'arma dov'era prima di crederla dove dice chi decide: una pedina fa il gesto in ritardo, e può essere
    // morta da un'altra parte del gesto. Meno, e cambierebbe posto due volte aspettando lo stato in viaggio.
    private const float DeadLagSeconds = 0.5f;

    private readonly bool[] _isOfArms;
    private readonly int _torso;
    private readonly int _head;
    private PoseClip? _clip;
    private float _seconds;
    private float _gripShare = 0.5f;
    private bool _strikesWithIt;
    private bool _isSettled;
    private bool _wasDead;
    private float _progress;
    private float _shown;
    private float _linear;
    private float _disagrees;

    public DrawMotion(PoseRig rig)
    {
        (_torso, _head) = (rig.Find("torso"), rig.Find("head"));
        _isOfArms = [.. rig.Names.Select(name => name is "upper_arm_l" or "upper_arm_r" or "forearm_l" or "forearm_r" or "hand_l" or "hand_r")];
    }

    /// <summary>Vero se l'arma è in mano, falso se è riposta.</summary>
    public bool IsInHand => _progress >= _gripShare;

    /// <summary>Quanto conta il gesto, da 0 a 1.</summary>
    public float Weight => _linear * _linear * (3f - (2f * _linear));

    /// <summary>L'arma è un'altra, o non ce n'è: col suo gesto, e senza farlo adesso.</summary>
    public void Carry(PoseClip? clip, float seconds, float gripShare, bool strikesWithIt) =>
        (_clip, _seconds, _gripShare, _strikesWithIt, _isSettled, _wasDead, _linear) = (clip, seconds, gripShare, strikesWithIt, false, false, 0f);

    public void Step(float seconds, bool isDrawn, bool isHitting, bool isDead)
    {
        if (isDead)
        {
            // Chi muore a metà del gesto ha l'arma da una parte o dall'altra; tornato in vita è com'è, senza gesto.
            var isInHand = _isSettled || _wasDead ? IsInHand : isDrawn;
            _disagrees = isInHand == isDrawn ? 0f : _disagrees + seconds;
            _progress = (_disagrees < DeadLagSeconds ? isInHand : isDrawn) ? 1f : 0f;
            _isSettled = false;
        }
        else if (isHitting)
        {
            // Il colpo non aspetta: l'arma è già dove serve.
            (_progress, _isSettled) = (_strikesWithIt ? 1f : 0f, true);
        }
        else if (!_isSettled || _seconds <= 0f)
        {
            (_progress, _isSettled) = (isDrawn ? 1f : 0f, true);
        }
        else
        {
            _progress = Math.Clamp(_progress + ((isDrawn ? seconds : -seconds) / _seconds), 0f, 1f);
        }

        _disagrees = isDead ? _disagrees : 0f;
        _wasDead = isDead;
        var wanted = _clip is null ? 0f : Math.Min(1f, Math.Min(_progress, 1f - _progress) / EaseShare);
        _shown = wanted > 0f ? _progress : _shown;
        _linear = Math.Max(wanted, _linear - (seconds / CutSeconds));
    }

    /// <summary>La posa dell'osso <paramref name="bone"/> col gesto sopra <paramref name="rotation"/>.</summary>
    public Quaternion Pose(int bone, Quaternion rotation)
    {
        var weight = Weight;
        if (weight <= 0f || _clip is null)
        {
            return rotation;
        }

        var time = _shown * _clip.Length;
        if (_isOfArms[bone])
        {
            // Un braccio che il gesto non usa fa ciò che stava facendo.
            return _clip.Rotation(bone, time) is { } wanted ? Quaternion.Slerp(rotation, wanted, weight) : rotation;
        }

        // Il busto si gira in più di com'è, e la testa lo disfa.
        if (bone == _torso || bone == _head)
        {
            var turn = Quaternion.Slerp(Quaternion.Identity, _clip.Rotation(_torso, time) ?? Quaternion.Identity, weight);
            return bone == _torso ? rotation * turn : Quaternion.Conjugate(turn) * rotation;
        }

        return rotation;
    }
}
