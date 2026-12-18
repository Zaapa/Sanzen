using System.Numerics;

namespace Sanzen.Core.Data.Graphics;

/// <summary>
/// Le nuvole dipinte nel cielo dei luoghi all'aperto, in <c>luce.json</c> (SNZ-271). I loro colori cambiano con l'ora e stanno nei momenti
/// (<see cref="DaylightMoment"/>). Si muovono col tempo di gioco, che è di tutti: alla stessa ora stanno nello stesso punto su ogni PC, e
/// il loro passo non salta mai.
/// </summary>
/// <param name="WindDegrees">Verso dove va il vento, in gradi da -180 a 180: 0 è verso +X, 90 verso +Z.</param>
/// <param name="PaintedSpeed">Quanto scorrono le nuvole, nella loro tela per minuto di gioco; da 0 (ferme).</param>
/// <param name="PaintedCover">Quanto cielo coprono, da 0 (niente) a 1 (tutto).</param>
/// <param name="PaintedSoftness">Quanto è sfumato il loro bordo, da poco più di 0 (netto) a 1.</param>
public sealed record CloudSettings(
    double WindDegrees,
    double PaintedSpeed,
    double PaintedCover,
    double PaintedSoftness)
{
    /// <summary>
    /// Ogni quanto si ripete la tela delle nuvole, in tutte e due le direzioni: lo shader <c>cielo.tres</c> ha lo stesso <c>PERIODO</c>,
    /// quindi spostarla di tanto non cambia niente e lo scorrere si può riportare dentro il periodo senza salti.
    /// </summary>
    public const double PaintedPeriod = 64;

    /// <summary>
    /// Di quanto è scorsa la tela delle nuvole dopo <paramref name="elapsedMinutes"/> minuti di gioco, dentro il periodo
    /// (<see cref="PaintedPeriod"/>): il conto si fa in <c>double</c>, così anche dopo mille giorni il passo resta preciso. Non crea memoria.
    /// </summary>
    public Vector2 PaintedShift(double elapsedMinutes)
    {
        var travelled = PaintedSpeed * elapsedMinutes;
        var radians = WindDegrees * Math.PI / 180;
        return new Vector2((float)Wrap(Math.Cos(radians) * travelled, PaintedPeriod), (float)Wrap(Math.Sin(radians) * travelled, PaintedPeriod));
    }

    private static double Wrap(double value, double period) => value - (period * Math.Floor(value / period));
}
