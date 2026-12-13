namespace Sanzen.Core.Common;

/// <summary>
/// Com'è fatto un salto (SNZ-118). L'altezza è la stessa per tutti e il tempo in aria viene dalla gravità; quanto lontano si arriva
/// dipende dalla velocità di chi salta. La stessa forma la usano chi si muove e l'ospite che controlla.
/// </summary>
/// <param name="Height">Di quanti metri ci si alza, sopra niente.</param>
/// <param name="EarlySeconds">Il comando vale anche se dato così tanto prima di toccare terra.</param>
/// <param name="LateSeconds">E così tanto dopo il bordo.</param>
/// <param name="AirAcceleration">Di quanto si può cambiare la propria velocità in aria, in metri al secondo per secondo.</param>
public readonly record struct JumpShape(float Height, float EarlySeconds, float LateSeconds, float AirAcceleration)
{
    /// <summary>A quanto ci si stacca, in metri al secondo in su, per arrivare a quell'altezza.</summary>
    public float SpeedUnder(float gravity) => MathF.Sqrt(2f * gravity * Height);

    /// <summary>Dopo quanti secondi si è in cima.</summary>
    public float SecondsUp(float gravity) => SpeedUnder(gravity) / gravity;
}
