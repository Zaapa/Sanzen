using System.Numerics;

namespace Sanzen.Core.Data.Graphics;

/// <summary>
/// Le nuvole dei luoghi all'aperto in <c>luce.json</c> (SNZ-271): quelle dipinte nel cielo, lontane, e le poche a voxel, vicine. I colori
/// cambiano con l'ora e stanno nei momenti (<see cref="DaylightMoment"/>). Le nuvole si muovono col tempo di gioco, che è di tutti: alla
/// stessa ora stanno nello stesso punto su ogni PC, e il loro passo non salta mai.
/// </summary>
/// <param name="WindDegrees">Verso dove va il vento, in gradi da -180 a 180: 0 è verso +X, 90 verso +Z. Vale per le une e per le altre.</param>
/// <param name="PaintedSpeed">Quanto scorrono le nuvole dipinte, nella loro tela per minuto di gioco; da 0 (ferme).</param>
/// <param name="PaintedCover">Quanto cielo coprono, da 0 (niente) a 1 (tutto).</param>
/// <param name="PaintedSoftness">Quanto è sfumato il loro bordo, da poco più di 0 (netto) a 1.</param>
/// <param name="VoxelClouds">Quante nuvole a voxel; 0 nessuna.</param>
/// <param name="VoxelSize">Il lato di un cubo, in metri; maggiore di 0.</param>
/// <param name="VoxelHeightMin">La quota più bassa del fondo di una nuvola, in metri sopra il luogo.</param>
/// <param name="VoxelHeightMax">E la più alta; almeno quella più bassa.</param>
/// <param name="VoxelRadius">Fin dove arrivano, in metri dal mezzo del luogo: oltre, rientrano dall'altra parte.</param>
/// <param name="VoxelSpeed">Quanto vanno, in metri per minuto di gioco; da 0 (ferme).</param>
/// <param name="Seed">Il seme delle loro forme: lo stesso dà lo stesso cielo.</param>
public sealed record CloudSettings(
    double WindDegrees,
    double PaintedSpeed,
    double PaintedCover,
    double PaintedSoftness,
    int VoxelClouds,
    double VoxelSize,
    double VoxelHeightMin,
    double VoxelHeightMax,
    double VoxelRadius,
    double VoxelSpeed,
    int Seed)
{
    /// <summary>
    /// Ogni quanto si ripete la tela delle nuvole dipinte, in tutte e due le direzioni: lo shader <c>cielo.tres</c> ha lo stesso
    /// <c>PERIODO</c>, quindi spostarla di tanto non cambia niente e lo scorrere si può riportare dentro il periodo senza salti.
    /// </summary>
    public const double PaintedPeriod = 64;

    /// <summary>Il verso del vento sul piano, lungo 1: X e Z.</summary>
    public Vector2 Wind => new((float)Math.Cos(WindDegrees * Math.PI / 180), (float)Math.Sin(WindDegrees * Math.PI / 180));

    /// <summary>
    /// Di quanto è scorsa la tela delle nuvole dipinte dopo <paramref name="elapsedMinutes"/> minuti di gioco, dentro il periodo
    /// (<see cref="PaintedPeriod"/>): il conto si fa in <c>double</c>, così anche dopo mille giorni il passo resta preciso. Non crea memoria.
    /// </summary>
    public Vector2 PaintedShift(double elapsedMinutes)
    {
        var travelled = PaintedSpeed * elapsedMinutes;
        var radians = WindDegrees * Math.PI / 180;
        return new Vector2((float)Wrap(Math.Cos(radians) * travelled, PaintedPeriod), (float)Wrap(Math.Sin(radians) * travelled, PaintedPeriod));
    }

    /// <summary>
    /// Di quanti metri il vento ha portato le nuvole a voxel dopo <paramref name="elapsedMinutes"/> minuti di gioco, dentro il giro del
    /// campo (due volte <see cref="VoxelRadius"/>): lo shader <c>nuvola_voxel.tres</c> le riporta dentro il campo con lo stesso giro.
    /// </summary>
    public float VoxelShift(double elapsedMinutes) => (float)Wrap(VoxelSpeed * elapsedMinutes, 2 * VoxelRadius);

    private static double Wrap(double value, double period) => value - (period * Math.Floor(value / period));
}
