using Sanzen.Core.Rules.Combat;
using static Sanzen.Core.Tests.Rules.Combat.CombatTestContent;

namespace Sanzen.Core.Tests.Rules.Combat;

// SNZ-20: la carica di un tiro sale in combat.chargeSeconds (1 s nei parametri di prova) fino a 1; sotto combat.leastCharge (0,25) il rilascio non
// tira; dopo si riparte da 0.
public class ShotChargeTests
{
    [Fact]
    public void Step_RisesWhileDrawingUpToOneAndStaysWhenNot()
    {
        var charge = new ShotCharge(Content.Parameters.Combat);

        charge.Step(drawing: true, 0.4);
        var drawn = charge.Value;
        charge.Step(drawing: false, 5);
        var held = charge.Value;
        charge.Step(drawing: true, 5);

        Assert.Equal(0.4, drawn, 6);
        Assert.Equal(0.4, held, 6);
        Assert.Equal(1, charge.Value);
    }

    [Fact]
    public void Release_TooEarlyDoesNotShootAndStartsOver()
    {
        var charge = new ShotCharge(Content.Parameters.Combat);
        charge.Step(drawing: true, 0.2);

        var early = charge.Release();
        charge.Step(drawing: true, 0.6);
        var drawn = charge.Release();

        Assert.Null(early);
        Assert.Equal(0.6, drawn!.Value, 6);
        Assert.Equal(0, charge.Value);
        Assert.Null(charge.Release());
    }

    [Fact]
    public void Cancel_ForgetsTheCharge()
    {
        var charge = new ShotCharge(Content.Parameters.Combat);
        charge.Step(drawing: true, 0.9);

        charge.Cancel();

        Assert.False(charge.IsReady);
        Assert.Equal(0, charge.Value);
    }

    // La carica che arriva da un client: l'ospite la tiene fra 0 e 1, così non vale più di un tiro carico del tutto.
    [Theory]
    [InlineData(0.45, 0.45)]
    [InlineData(1, 1)]
    [InlineData(7.5, 1)]
    [InlineData(-3, 0)]
    public void Bound_KeepsAClientDrawBetweenZeroAndOne(double claimed, double kept)
    {
        Assert.Equal(kept, ShotCharge.Bound(claimed));
    }

    // Sull'ospite la carica di un client non supera il tempo dal suo tiro di prima diviso chargeSeconds: chi la scrive a mano non tira carico del
    // tutto a ogni ricarica.
    [Theory]
    [InlineData(1, 0.3, 0.8, 0.375)]
    [InlineData(0.2, 0.3, 0.8, 0.2)]
    [InlineData(1, 2, 0.8, 1)]
    [InlineData(1, double.PositiveInfinity, 0.8, 1)]
    [InlineData(7.5, 0.4, 0.8, 0.5)]
    [InlineData(-3, 0.4, 0.8, 0)]
    public void Bound_KeepsAClientDrawWithinTheTimeSinceTheLastShot(double claimed, double sinceLastUse, double chargeSeconds, double kept)
    {
        Assert.Equal(kept, ShotCharge.Bound(claimed, sinceLastUse, chargeSeconds), 6);
    }
}
