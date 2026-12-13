using System.Numerics;
using Sanzen.Core.Common;

namespace Sanzen.Core.Rules.Characters;

/// <summary>
/// Il comando del dash (SNZ-113): uno <see cref="Impulse"/> breve verso dove ci si sta muovendo, o in avanti da fermi. Parte in
/// piedi: chi è accovacciato si rialza, se c'è posto, e una scivolata finisce lì; senza posto non succede niente. Parte anche in volo, una volta
/// sola fino a terra: lì la quota la tiene <see cref="Jump.Hold"/>, e il fiato manca da quando si atterra.
/// Vale anche premuto un attimo prima di potere, come il salto. Finché dura non si salta, non ci si accovaccia e non si colpisce.
/// </summary>
public sealed class Dash(Posture posture, Impulse impulse, Slide slide)
{
    private const float Epsilon = 0.0001f;

    private float _asked;
    private bool _wasDashing;

    /// <summary>Vero finché dura.</summary>
    public bool IsDashing => impulse.Kind == ImpulseKind.Dash;

    /// <summary>Vero da quando si è scattato in volo, o oltre un bordo, finché non si tocca terra: un altro non parte, e il salto non ha più il suo attimo dopo il bordo.</summary>
    public bool IsSpent { get; private set; }

    /// <summary>Il comando è stato premuto, o un'abilità lo chiede.</summary>
    public void Press(MovementParameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        _asked = parameters.Jump.EarlySeconds;
    }

    /// <summary>Prima di ogni passo, anche del salto, dice se i piedi sono a terra. Vero se ci sono tornati adesso, dopo uno scatto in volo.</summary>
    public bool Lands(bool isSupported)
    {
        var was = IsSpent;
        IsSpent = !isSupported && (IsSpent || _wasDashing);
        _wasDashing = IsDashing;
        return was && !IsSpent;
    }

    /// <summary>Un passo, prima di <see cref="Slide.Step"/>: vero se parte adesso.</summary>
    /// <param name="way">Verso dove, sul piano del mondo.</param>
    /// <param name="canStart">In piedi lì ci si sta, e non si sta saltando proprio ora.</param>
    /// <param name="isAirborne">È per aria da abbastanza: dal piano a una rampa per un passo non lo è.</param>
    /// <param name="parameters">I parametri del movimento.</param>
    /// <param name="seconds">Quanto dura il passo.</param>
    public bool Step(Vector2 way, bool canStart, bool isAirborne, MovementParameters parameters, float seconds)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        var shape = parameters.Dash;
        if (_asked <= Epsilon || !canStart || (isAirborne && IsSpent) || !impulse.TryStart(ImpulseKind.Dash, shape, way, shape.StartShare * parameters.RunSpeed))
        {
            _asked = MathF.Max(0f, _asked - seconds);
            return false;
        }

        (_asked, IsSpent, _wasDashing) = (0f, isAirborne, true);
        slide.Interrupt();
        posture.Rise();
        return true;
    }

    /// <summary>È morto: ciò che era chiesto non vale più.</summary>
    public void Forget() => _asked = 0f;
}
