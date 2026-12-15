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
}
