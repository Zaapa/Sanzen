using Sanzen.Core.Rules.Combat;
using static Sanzen.Core.Tests.Rules.Combat.CombatTestContent;

namespace Sanzen.Core.Tests.Rules.Combat;

// SNZ-20: la carica di un tiro sale in combat.chargeSeconds (1 s nei parametri di prova) fino a 1; rilasciando il tiro parte sempre, con la carica che c'è ma non meno di combat.leastCharge (0,25, SNZ-224); dopo si riparte da 0.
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
    public void Release_TooEarlyStillShootsWithTheLeastChargeAndStartsOver()
    {
        var charge = new ShotCharge(Content.Parameters.Combat);
        var least = Content.Parameters.Combat.LeastCharge;
        charge.Step(drawing: true, 0.1);

        var early = charge.Release();
        charge.Step(drawing: true, 0.6);
        var drawn = charge.Release();
        var untouched = charge.Release();

        Assert.Equal(least, early, 6);
        Assert.Equal(0.6, drawn, 6);
        Assert.Equal(0, charge.Value);
        Assert.Equal(least, untouched, 6);
    }

    // Sull'ospite il minimo dei parametri passa sempre, anche a un tiro ravvicinato: si rifiuta solo ciò che è impossibile.
    [Theory]
    [InlineData(0.25, 0.05, 1, 0.25)]
    [InlineData(0.6, 0.05, 1, 0.25)]
    [InlineData(0.6, 0.4, 1, 0.4)]
    [InlineData(1, 5, 1, 1)]
    [InlineData(0.1, 5, 1, 0.1)]
    public void Bound_AlwaysLetsTheLeastChargeThrough(double claimed, double sinceLastUse, double chargeSeconds, double kept)
    {
        Assert.Equal(kept, ShotCharge.Bound(claimed, sinceLastUse, chargeSeconds, 0.25), 6);
    }

    [Fact]
    public void Step_WithTheStaminaSpent_RisesSlowdownTimesMoreSlowly()
    {
        // SNZ-246: chargeSeconds 1 nei parametri di prova; con la stamina finita la corda si tende in 2 s se il rallentamento è 2.
        var charge = new ShotCharge(Content.Parameters.Combat);

        charge.Step(true, 0.5, slowdown: 2);

        Assert.Equal(0.25, charge.Value, 6);
    }

    [Fact]
    public void Cancel_ForgetsTheCharge()
    {
        var charge = new ShotCharge(Content.Parameters.Combat);
        charge.Step(drawing: true, 0.9);

        charge.Cancel();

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
