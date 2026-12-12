namespace Sanzen.Core.Save;

/// <summary>
/// Le scelte della camera di questo PC (T-067, RF-102, ARCHITETTURA §7.3): le sensibilità sono moltiplicatori dei
/// valori della scena della camera, da <see cref="MinSensitivity"/> a <see cref="MaxSensitivity"/>.
/// </summary>
public sealed record CameraSettings(double MouseSensitivity, double StickSensitivity, bool InvertY, CameraShoulder Shoulder)
{
    public const double MinSensitivity = 0.25;
    public const double MaxSensitivity = 3;

    /// <summary>Le scelte di chi non ha ancora toccato le Opzioni.</summary>
    public static CameraSettings Default { get; } = new(1, 1, false, CameraShoulder.Right);

    /// <summary>Le stesse scelte con le sensibilità dentro i limiti: un file si può scrivere anche a mano.</summary>
    public CameraSettings WithinLimits() => this with
    {
        MouseSensitivity = Math.Clamp(MouseSensitivity, MinSensitivity, MaxSensitivity),
        StickSensitivity = Math.Clamp(StickSensitivity, MinSensitivity, MaxSensitivity),
    };
}
