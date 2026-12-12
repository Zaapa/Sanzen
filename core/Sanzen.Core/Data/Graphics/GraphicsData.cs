namespace Sanzen.Core.Data.Graphics;

/// <summary>
/// <c>gioco/dati/grafica.json</c> (SNZ-96, RF-105): i valori dei tre livelli e le misure che nominano. Non è una
/// regola del gioco, quindi sta fuori da <c>parametri.json</c> e dall'impronta dei dati (<c>contentHash</c>).
/// </summary>
public sealed record GraphicsData(GraphicsLevels Levels, ShadowDetails Shadows, ViewRanges ViewDistances)
{
    /// <summary>
    /// Il livello di partenza: Media con una scheda dedicata, Bassa con una integrata o sconosciuta. Alta si sceglie
    /// solo a mano.
    /// </summary>
    public static GraphicsLevel StartLevel(VideoCard card) => card == VideoCard.Dedicated ? GraphicsLevel.Medium : GraphicsLevel.Low;

    public GraphicsValues ValuesOf(GraphicsLevel level) => level switch
    {
        GraphicsLevel.Low => Levels.Low,
        GraphicsLevel.Medium => Levels.Medium,
        GraphicsLevel.High => Levels.High,
        _ => throw new ArgumentOutOfRangeException(nameof(level), level, null),
    };

    /// <summary>Le misure di queste ombre; <c>null</c> se sono spente.</summary>
    public ShadowDetail? DetailOf(ShadowQuality shadows) => shadows switch
    {
        ShadowQuality.Off => null,
        ShadowQuality.Low => Shadows.Low,
        ShadowQuality.High => Shadows.High,
        _ => throw new ArgumentOutOfRangeException(nameof(shadows), shadows, null),
    };

    public ViewRange RangeOf(ViewDistance distance) => distance switch
    {
        ViewDistance.Short => ViewDistances.Short,
        ViewDistance.Medium => ViewDistances.Medium,
        ViewDistance.Long => ViewDistances.Long,
        _ => throw new ArgumentOutOfRangeException(nameof(distance), distance, null),
    };
}
