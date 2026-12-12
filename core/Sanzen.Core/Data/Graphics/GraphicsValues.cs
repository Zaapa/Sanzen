namespace Sanzen.Core.Data.Graphics;

/// <summary>I valori di un livello della grafica, tutti dichiarati in <c>grafica.json</c>.</summary>
/// <param name="VSync">La sincronia verticale.</param>
/// <param name="MaxFps">Il limite di fotogrammi al secondo, uno di <see cref="FrameLimits"/>; 0 è nessuno.</param>
/// <param name="RenderScale">La risoluzione della scena 3D, in percentuale di quella dello schermo.</param>
/// <param name="Shadows">Le ombre.</param>
/// <param name="Antialiasing">L'antialiasing.</param>
/// <param name="ViewDistance">La distanza visibile.</param>
public sealed record GraphicsValues(bool VSync, int MaxFps, int RenderScale, ShadowQuality Shadows, Antialiasing Antialiasing, ViewDistance ViewDistance)
{
    public const int MinRenderScale = 50;
    public const int MaxRenderScale = 100;

    /// <summary>I limiti che si possono scegliere; 0 è nessun limite.</summary>
    public static IReadOnlyList<int> FrameLimits { get; } = [30, 60, 120, 0];

    public static bool IsFrameLimit(int maxFps) => FrameLimits.Contains(maxFps);

    public static bool IsRenderScale(int percent) => percent is >= MinRenderScale and <= MaxRenderScale;
}
