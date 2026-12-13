using System.Numerics;
using Sanzen.Core.Common;

namespace Sanzen.Core.Rules.Characters;

/// <summary>
/// Che cosa fa il comando di chi si accovaccia (SNZ-112, SNZ-119): di corsa fa scivolare, se no abbassa e rialza
/// (<see cref="Posture"/>). Se l'ultima scivolata è appena finita aspetta, finché il comando è giù; lasciato prima, non fa
/// niente. In fondo alla scivolata chi lo tiene ancora resta accovacciato, chi l'ha lasciato si rialza, se c'è spazio.
/// </summary>
public sealed class Slide(Posture posture, Impulse impulse)
{
    private bool _isAsked;
    private bool _wasSliding;

    /// <summary>Vero mentre si scivola.</summary>
    public bool IsSliding => impulse.Kind == ImpulseKind.Slide;

    /// <summary>Il comando è stato premuto.</summary>
    /// <param name="isRunning">Si sta correndo davvero, coi piedi a terra.</param>
    public void Press(bool isRunning)
    {
        if (IsSliding)
        {
            return; // conta se è giù alla fine
        }

        if (isRunning)
        {
            _isAsked = true;
        }
        else
        {
            posture.Toggle();
        }
    }

    /// <summary>Un passo, prima di <see cref="Posture.Step"/>.</summary>
    /// <param name="holds">Il comando è giù.</param>
    /// <param name="isRunning">Si sta correndo davvero, coi piedi a terra.</param>
    /// <param name="way">Verso dove, sul piano del mondo.</param>
    /// <param name="speed">A quanto, in metri al secondo.</param>
    /// <param name="parameters">I parametri del movimento.</param>
    public void Step(bool holds, bool isRunning, Vector2 way, float speed, MovementParameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        if (_wasSliding && !IsSliding && holds)
        {
            posture.Lower();
        }

        if (_isAsked && !isRunning)
        {
            _isAsked = false;
            posture.Toggle();
        }
        else if (_isAsked)
        {
            _isAsked = !impulse.TryStart(ImpulseKind.Slide, parameters.Slide, way, speed) && holds;
        }

        _wasSliding = IsSliding;
    }

    /// <summary>È morto: ciò che era chiesto non vale più.</summary>
    public void Forget()
    {
        impulse.Stop();
        (_isAsked, _wasSliding) = (false, false);
    }
}
