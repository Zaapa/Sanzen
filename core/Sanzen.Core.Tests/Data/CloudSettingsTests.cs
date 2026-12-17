using Sanzen.Core.Data.Graphics;

namespace Sanzen.Core.Tests.Data;

// SNZ-271: le nuvole dipinte si muovono col tempo di gioco, che è di tutti.
public sealed class CloudSettingsTests
{
    private static CloudSettings Settings(double cover = 0.4) => new(20, 0.01, cover, 0.2);

    // La stessa ora le mette nello stesso punto, comunque ci si arrivi.
    [Fact]
    public void TheSameTime_PutsTheCloudsInTheSamePlace()
    {
        var (one, other) = (Settings(), Settings(cover: 0.9));
        foreach (var minutes in new[] { 0, 59.5, 60, 1439.9, (1000 * 1440) + 750.25 })
        {
            Assert.Equal(one.PaintedShift(minutes), other.PaintedShift(minutes));
        }

        Assert.NotEqual(one.PaintedShift(10), one.PaintedShift(11));
    }

    // Niente salti: né al cambio d'ora o di giorno, né dopo molti giorni. Dentro il periodo il passo è sempre lo stesso, e al giro si
    // riparte da capo (lo shader è uguale a ogni giro).
    [Theory]
    [InlineData(59)]
    [InlineData(1439)]
    [InlineData((365 * 1440) + 59)]
    [InlineData((1000 * 1440) + 1439)]
    public void TheCloudsNeverJump(long around)
    {
        var settings = Settings();
        const double step = 1.0 / 60;
        var painted = settings.PaintedSpeed * step;
        for (var minutes = around - 1.0; minutes < around + 2; minutes += step)
        {
            var moved = settings.PaintedShift(minutes + step) - settings.PaintedShift(minutes);
            var length = Math.Sqrt(Math.Pow(Torus(moved.X, CloudSettings.PaintedPeriod), 2) + Math.Pow(Torus(moved.Y, CloudSettings.PaintedPeriod), 2));
            Assert.InRange(length, painted - 0.0005, painted + 0.0005);
        }

        static double Torus(double delta, double period) => delta - (period * Math.Round(delta / period));
    }
}
