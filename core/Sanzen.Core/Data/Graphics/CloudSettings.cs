using System.Numerics;

namespace Sanzen.Core.Data.Graphics;

/// <summary>
/// Le nuvole dei luoghi all'aperto in <c>luce.json</c> (SNZ-271): quelle dipinte nel cielo, lontane, e le poche a voxel, vicine. I colori
/// cambiano con l'ora e stanno nei momenti (<see cref="DaylightMoment"/>).
/// </summary>
/// <param name="WindDegrees">Verso dove va il vento, in gradi da -180 a 180: 0 è verso +X, 90 verso +Z. Vale per le une e per le altre.</param>
/// <param name="PaintedSpeed">Quanto scorrono le nuvole dipinte, nella loro tela per secondo; da 0 (ferme).</param>
/// <param name="PaintedCover">Quanto cielo coprono, da 0 (niente) a 1 (tutto).</param>
/// <param name="PaintedSoftness">Quanto è sfumato il loro bordo, da poco più di 0 (netto) a 1.</param>
/// <param name="VoxelClouds">Quante nuvole a voxel; 0 nessuna.</param>
/// <param name="VoxelSize">Il lato di un cubo, in metri; maggiore di 0.</param>
/// <param name="VoxelHeightMin">La quota più bassa del fondo di una nuvola, in metri sopra il luogo.</param>
/// <param name="VoxelHeightMax">E la più alta; almeno quella più bassa.</param>
/// <param name="VoxelRadius">Fin dove arrivano, in metri dal mezzo del luogo: oltre, rientrano dall'altra parte.</param>
/// <param name="VoxelSpeed">Quanto vanno, in metri al secondo; da 0 (ferme).</param>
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
    /// <summary>Il verso del vento sul piano, lungo 1: X e Z.</summary>
    public Vector2 Wind => new((float)Math.Cos(WindDegrees * Math.PI / 180), (float)Math.Sin(WindDegrees * Math.PI / 180));
}
