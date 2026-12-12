using System.Text.Json.Serialization;
using Sanzen.Core.Data.Graphics;

namespace Sanzen.Core.Save;

/// <summary>
/// Le scelte di grafica di questo PC (SNZ-96, RF-105): un livello e, per ogni voce cambiata a mano, il suo valore;
/// una voce <c>null</c> vale quanto dice il livello nei dati. Il file si può scrivere anche a mano: ciò che non si
/// riconosce diventa <c>null</c> (<see cref="GraphicsSettingsConverter"/>), mai un errore.
/// </summary>
/// <param name="Level">Il livello; <c>null</c> finché il gioco non lo ha scelto dalla scheda video.</param>
/// <param name="Custom">Se una voce è stata cambiata dopo aver scelto il livello: «Personalizzata».</param>
/// <param name="ScreenMode">Finestra o schermo intero: nessun livello la dichiara, quindi scegliendone uno resta.</param>
/// <param name="VSync">La sincronia verticale.</param>
/// <param name="MaxFps">Il limite di fotogrammi; 0 è nessuno.</param>
/// <param name="RenderScale">La risoluzione della scena 3D, in percentuale.</param>
/// <param name="Shadows">Le ombre.</param>
/// <param name="Antialiasing">L'antialiasing.</param>
/// <param name="ViewDistance">La distanza visibile.</param>
/// <param name="ShowPerformance">«Mostra prestazioni»: non è una voce del livello.</param>
[JsonConverter(typeof(GraphicsSettingsConverter))]
public sealed record GraphicsSettings(
    GraphicsLevel? Level = null,
    bool Custom = false,
    ScreenMode ScreenMode = ScreenMode.Windowed,
    bool? VSync = null,
    int? MaxFps = null,
    int? RenderScale = null,
    ShadowQuality? Shadows = null,
    Antialiasing? Antialiasing = null,
    ViewDistance? ViewDistance = null,
    bool ShowPerformance = false)
{
    /// <summary>Le scelte di chi non ha ancora toccato la grafica.</summary>
    public static GraphicsSettings Default { get; } = new();

    /// <summary>Le stesse scelte col livello di partenza, se non ce n'è ancora uno.</summary>
    public GraphicsSettings StartingFrom(VideoCard card) => Level is null ? this with { Level = GraphicsData.StartLevel(card) } : this;

    /// <summary>Il livello <paramref name="level"/> così com'è nei dati: le voci cambiate a mano si dimenticano.</summary>
    public GraphicsSettings Choose(GraphicsLevel level) => new(level, ScreenMode: ScreenMode, ShowPerformance: ShowPerformance);

    /// <summary>I valori da usare: quelli del livello, salvo le voci cambiate a mano.</summary>
    public GraphicsValues ValuesIn(GraphicsData data)
    {
        ArgumentNullException.ThrowIfNull(data);
        var level = data.ValuesOf(Level ?? GraphicsData.StartLevel(VideoCard.Unknown));
        return new GraphicsValues(
            VSync ?? level.VSync,
            MaxFps ?? level.MaxFps,
            RenderScale ?? level.RenderScale,
            Shadows ?? level.Shadows,
            Antialiasing ?? level.Antialiasing,
            ViewDistance ?? level.ViewDistance);
    }
}
