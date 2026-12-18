using Godot;
using Sanzen.Boot;

namespace Sanzen.Gameplay;

/// <summary>
/// Guardarsi intorno durante un minigioco in prima persona (SNZ-334; il lavoro a mano, poi l'alchimista): uno scarto dallo sguardo che il
/// minigioco guida, col mouse e con la levetta destra (le azioni della mira), con la sensibilità e l'inversione delle opzioni della camera, entro
/// limiti attorno alla postazione. Non usa i comandi del minigioco (Lavora, i segni), che restano quelli. <see cref="Reset"/> lo riporta a
/// zero: all'inizio di ogni fase la vista torna sul pezzo. A ogni fotogramma solo numeri: niente si alloca.
/// </summary>
public sealed class LookAround
{
    private static readonly StringName Left = "aim_left";
    private static readonly StringName Right = "aim_right";
    private static readonly StringName Up = "aim_up";
    private static readonly StringName Down = "aim_down";

    /// <summary>Quanto si gira a destra o a sinistra al più, in gradi.</summary>
    public float YawDegrees { get; init; }

    /// <summary>Quanto si alza lo sguardo al più, in gradi.</summary>
    public float UpDegrees { get; init; }

    /// <summary>Quanto si abbassa ancora lo sguardo al più, in gradi.</summary>
    public float DownDegrees { get; init; }

    /// <summary>Gradi per pixel del mouse (come la camera).</summary>
    public float MouseDegreesPerPixel { get; init; }

    /// <summary>Gradi al secondo con la levetta tutta inclinata.</summary>
    public float StickDegreesPerSecond { get; init; }

    /// <summary>Lo scarto a destra, in radianti (positivo: a destra).</summary>
    public float Yaw { get; private set; }

    /// <summary>Lo scarto in su, in radianti (positivo: in su).</summary>
    public float Pitch { get; private set; }

    /// <summary>Lo sguardo torna dove lo vuole il minigioco.</summary>
    public void Reset() => (Yaw, Pitch) = (0f, 0f);

    /// <summary>Un evento: se è il mouse che si muove, gira lo sguardo e dice vero.</summary>
    public bool Input(InputEvent @event)
    {
        if (@event is not InputEventMouseMotion motion)
        {
            return false;
        }

        Turn(motion.ScreenRelative * MouseDegreesPerPixel, (float)CameraOptions.Current.MouseSensitivity);
        return true;
    }

    /// <summary>Un fotogramma di <paramref name="delta"/> secondi: la levetta destra.</summary>
    public void Stick(float delta)
    {
        var stick = Godot.Input.GetVector(Left, Right, Up, Down);
        stick *= stick.Length();
        Turn(stick * (StickDegreesPerSecond * delta), (float)CameraOptions.Current.StickSensitivity);
    }

    // degrees: X a destra, Y in giù (come lo schermo).
    private void Turn(Vector2 degrees, float sensitivity)
    {
        var down = degrees.Y * sensitivity * (CameraOptions.Current.InvertY ? -1f : 1f);
        Yaw = Mathf.Clamp(Yaw + Mathf.DegToRad(degrees.X * sensitivity), -Mathf.DegToRad(YawDegrees), Mathf.DegToRad(YawDegrees));
        Pitch = Mathf.Clamp(Pitch - Mathf.DegToRad(down), -Mathf.DegToRad(DownDegrees), Mathf.DegToRad(UpDegrees));
    }
}
