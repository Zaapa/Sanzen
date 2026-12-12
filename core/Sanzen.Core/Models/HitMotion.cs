using System.Numerics;

namespace Sanzen.Core.Models;

/// <summary>
/// La posa dei colpi, sopra quella di chi cammina o sta fermo (<see cref="CharacterMotion"/>). Con un'arma è
/// <c>attack</c>; a mani nude i pugni si alternano, il primo è il destro, e fra l'uno e l'altro si resta in guardia.
/// Un colpo che comincia prima della fine dell'altro parte dalla posa in cui si è.
/// </summary>
internal sealed class HitMotion
{
    private readonly MotionSettings _settings;
    private readonly PoseClip _attack;
    private readonly PoseClip _guard;
    private readonly PoseClip _jabRight;
    private readonly PoseClip _jabLeft;
    private readonly int _pelvis;
    private readonly Quaternion[] _rotations;
    private readonly Quaternion[] _from;
    private PoseClip? _hit;
    private bool _leftIsNext;
    private bool _usesLegs;
    private float _time;

    // Da 0, la posa in cui si era, a 1, quella del colpo.
    private float _entered;
    private Vector3 _fromPelvis;

    public HitMotion(PoseClip attack, PoseClip guard, PoseClip jabRight, PoseClip jabLeft, int pelvis, MotionSettings settings)
    {
        (_attack, _guard, _jabRight, _jabLeft, _pelvis, _settings) = (attack, guard, jabRight, jabLeft, pelvis, settings);
        _rotations = [.. attack.Rotations.Select(_ => Quaternion.Identity)];
        _from = [.. _rotations];
    }

    /// <summary>Quanto conta, da 0 a 1.</summary>
    public float Weight { get; private set; }

    /// <summary>Quanto la posa riguarda anche bacino e gambe, da 0 a 1: i pugni sì, il colpo con l'arma no.</summary>
    public float OfLegs { get; private set; }

    public IReadOnlyList<Quaternion> Rotations => _rotations;

    /// <summary>Lo spostamento del bacino.</summary>
    public Vector3 Pelvis { get; private set; }

    /// <summary>Il colpo in corso; <c>null</c> in guardia e quando non si colpisce.</summary>
    public string? Playing => _hit is not null && _time < _hit.Length ? _hit.Name : null;

    public void Play(bool armed)
    {
        Array.Copy(_rotations, _from, _from.Length);
        _fromPelvis = Pelvis;
        _hit = armed ? _attack : _leftIsNext ? _jabLeft : _jabRight;
        _leftIsNext = !armed && !_leftIsNext;
        _usesLegs = _hit.Rotations[_pelvis] is not null;
        _time = 0f;
        _entered = 0f;
        if (Weight <= 0f)
        {
            // Da fermi o camminando entra col suo peso, e basta.
            _entered = 1f;
            OfLegs = _usesLegs ? 1f : 0f;
        }
    }

    public void Step(float seconds)
    {
        if (_hit is null)
        {
            return;
        }

        _time += seconds;
        var isArmed = _hit == _attack;
        var leavesAt = isArmed ? _hit.Length - _settings.AttackFadeOutSeconds : _hit.Length + _settings.GuardSeconds;
        Weight = Math.Clamp(
            Weight + (_time < leavesAt
                ? seconds / _settings.AttackFadeInSeconds
                : -seconds / (isArmed ? _settings.AttackFadeOutSeconds : _settings.GuardFadeOutSeconds)),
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

        _entered = Math.Min(1f, _entered + (seconds / _settings.AttackFadeInSeconds));
        OfLegs = Math.Clamp(OfLegs + ((_usesLegs ? seconds : -seconds) / _settings.AttackFadeInSeconds), 0f, 1f);
        var inGuard = !isArmed && _time >= _hit.Length;
        var (clip, time) = inGuard ? (_guard, (_time - _hit.Length) % _guard.Length) : (_hit, _time);
        for (var bone = 0; bone < _rotations.Length; bone++)
        {
            if (clip.Rotation(bone, time) is { } rotation)
            {
                _rotations[bone] = _entered < 1f ? Quaternion.Slerp(_from[bone], rotation, _entered) : rotation;
            }
        }

        if (clip.Position(_pelvis, time) is { } position)
        {
            Pelvis = Vector3.Lerp(_fromPelvis, position, _entered);
        }
    }
}
