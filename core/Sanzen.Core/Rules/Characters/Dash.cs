using System.Numerics;
using Sanzen.Core.Common;

namespace Sanzen.Core.Rules.Characters;

/// <summary>
/// Il comando del dash (SNZ-113): uno <see cref="Impulse"/> breve verso dove ci si sta muovendo, o in avanti da fermi. Parte coi piedi a
/// terra e in piedi: chi è accovacciato si rialza, se c'è posto, e una scivolata finisce lì; per aria e senza posto non succede niente.
/// Vale anche premuto un attimo prima di potere, come il salto. Finché dura non si salta, non ci si accovaccia e non si colpisce.
/// </summary>
public sealed class Dash(Posture posture, Impulse impulse, Slide slide)
{
    private const float Epsilon = 0.0001f;

    private float _asked;

    /// <summary>Vero finché dura.</summary>
    public bool IsDashing => impulse.Kind == ImpulseKind.Dash;

    /// <summary>Il comando è stato premuto, o un'abilità lo chiede.</summary>
    public void Press(MovementParameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        _asked = parameters.Jump.EarlySeconds;
    }

    /// <summary>Un passo, prima di <see cref="Slide.Step"/>: vero se parte adesso.</summary>
    /// <param name="way">Verso dove, sul piano del mondo.</param>
    /// <param name="canStart">I piedi sono a terra, e in piedi lì ci si sta.</param>
    /// <param name="parameters">I parametri del movimento.</param>
    /// <param name="seconds">Quanto dura il passo.</param>
    public bool Step(Vector2 way, bool canStart, MovementParameters parameters, float seconds)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        var shape = parameters.Dash;
        if (_asked <= Epsilon || !canStart || !impulse.TryStart(ImpulseKind.Dash, shape, way, shape.StartShare * parameters.RunSpeed))
        {
            _asked = MathF.Max(0f, _asked - seconds);
            return false;
        }

        _asked = 0f;
        slide.Interrupt();
        posture.Rise();
        return true;
    }

    /// <summary>È morto: ciò che era chiesto non vale più.</summary>
    public void Forget() => _asked = 0f;
}
