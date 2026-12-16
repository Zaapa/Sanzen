using Sanzen.Core.Rules.Combat;

namespace Sanzen.Core.Tests.Rules.Combat;

// SNZ-210: l'anello del KO. Da KO si svuota col tempo che resta, con la croce; mentre un compagno rianima si riempie col progresso, con il cuore;
// se il compagno si stacca, torna com'era.
public class KnockoutGaugeTests
{
    [Theory]
    [InlineData(30.0, 30.0, 1.0)]
    [InlineData(15.0, 30.0, 0.5)]
    [InlineData(0.0, 30.0, 0.0)]
    [InlineData(-2.0, 30.0, 0.0)]
    [InlineData(45.0, 30.0, 1.0)]
    public void WhileDown_TheRingEmptiesWithTheTimeLeft_WithTheCross(double left, double total, double fill)
    {
        var gauge = KnockoutGauge.Of(left, total, null);

        Assert.Equal(fill, gauge.Fill, 6);
        Assert.Equal(KnockoutIcon.Cross, gauge.Icon);
    }

    [Theory]
    [InlineData(0.0, 0.0)]
    [InlineData(1.5, 0.5)]
    [InlineData(3.0, 1.0)]
    [InlineData(5.0, 1.0)]
    public void WhileBeingRescued_TheRingFillsWithTheProgress_AndTheIconChanges(double held, double fill)
    {
        var gauge = KnockoutGauge.Of(12, 30, held / 3.0);

        Assert.Equal(fill, gauge.Fill, 6);
        Assert.Equal(KnockoutIcon.Heart, gauge.Icon);
    }

    [Fact]
    public void WhenTheRescuerLetsGo_TheRingGoesBackToTheTimeLeft()
    {
        Assert.Equal(KnockoutGauge.Of(12, 30, null), KnockoutGauge.Of(12, 30, null));
        Assert.Equal(KnockoutIcon.Cross, KnockoutGauge.Of(12, 30, null).Icon);
        Assert.Equal(0.4, KnockoutGauge.Of(12, 30, null).Fill, 6);
    }

    [Fact]
    public void ATotalThatIsNotPositive_IsAnEmptyRing() => Assert.Equal(0, KnockoutGauge.Of(5, 0, null).Fill);
}
