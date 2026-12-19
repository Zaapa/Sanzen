using Sanzen.Core.Data.Parameters;
using Sanzen.Core.Rules.Combat;

namespace Sanzen.Core.Tests.Rules.Combat;

/// <summary>Le armi riposte: quando si estraggono e quando tornano a posto.</summary>
public class WeaponDrawTests
{
    private const double Step = 1.0 / 60.0;
    private static readonly CombatParameters Parameters = new(0.5, SheatheAfterSeconds: 8, DrawSeconds: 0.3, DrawGripShare: 0.5, DrawClearShare: 0.6, HitStopSeconds: 0, HeavyHitStopSeconds: 0, HitCameraDegrees: 0, AimingPace: 0.6, ChargeSeconds: 0.8, LeastCharge: 0.2, HeldAttackSeconds: 0.6, HeldAttackWindowSeconds: 0.25, SpentSlowdown: 2, StrikeTurnRange: 3, StrikeTurnArcDegrees: 140, StrikeTurnDegreesPerSecond: 720, StrikeTurnHoldSeconds: 0.7, AbilitySlots: 4, DrinkSeconds: 1, DrinkPace: 0.5, PotionHealSeconds: 4, PotionHealTickSeconds: 0.5);

    private static WeaponDraw Sword() => new(Parameters, strikesWithIt: true);

    private static void Wait(WeaponDraw weapon, double seconds, bool isDead = false)
    {
        for (var time = 0.0; time < seconds; time += Step)
        {
            weapon.Step(Step, isDead, isInHand: weapon.IsDrawn);
        }
    }

    // SNZ-190: con lo scudo alzato le armi sono fuori, anche riposte col comando, e restano fuori finché è alzato.
    [Fact]
    public void TheRaisedShield_DrawsThem_AndKeepsThemOut()
    {
        var weapon = Sword();
        weapon.Toggle();
        weapon.Toggle();
        Assert.False(weapon.IsDrawn);

        for (var time = 0.0; time < 20; time += Step)
        {
            weapon.Guard();
            weapon.Step(Step, false, isInHand: true);
            Assert.True(weapon.IsDrawn);
        }
    }

    [Theory]
    [InlineData("strike")]
    [InlineData("hurt")]
    [InlineData("targeted")]
    public void AFight_DrawsIt_AndEightSecondsAfterTheLastBlow_ItGoesBack(string why)
    {
        var weapon = Sword();
        Wait(weapon, 1);
        Assert.False(weapon.IsDrawn);

        Fight(weapon, why);
        Assert.True(weapon.IsDrawn);
        Wait(weapon, 5);
        Fight(weapon, why);
        Wait(weapon, 7.9);
        Assert.True(weapon.IsDrawn);
        Wait(weapon, 0.2);
        Assert.False(weapon.IsDrawn);
    }

    [Fact]
    public void DrawnByHand_ItStaysOut_UntilTheKeyIsPressedAgain()
    {
        var weapon = Sword();
        weapon.Toggle();
        weapon.Strike();
        Wait(weapon, 60);
        Assert.True(weapon.IsDrawn);

        weapon.Toggle();
        Assert.False(weapon.IsDrawn);
        Wait(weapon, 60);
        Assert.False(weapon.IsDrawn);
    }

    [Theory]
    [InlineData("strike")]
    [InlineData("hurt")]
    public void PutAwayInAFight_ItComesBackAtTheNextBlow_AndNotForAnEnemyThatKeepsAiming(string blow)
    {
        var weapon = Sword();
        weapon.Strike();
        weapon.Toggle();
        for (var time = 0.0; time < 12; time += Step)
        {
            weapon.Targeted();
            weapon.Step(Step, isDead: false, isInHand: weapon.IsDrawn);
            Assert.False(weapon.IsDrawn);
        }

        Fight(weapon, blow);
        Assert.True(weapon.IsDrawn);
        Wait(weapon, 8.1);
        Assert.False(weapon.IsDrawn);
        weapon.Targeted();
        Assert.True(weapon.IsDrawn);
    }

    [Fact]
    public void AWeaponThatCannotStrikeYet_ComesOutOnlyByHand_AndGoesBackToStrike()
    {
        var bow = new WeaponDraw(Parameters, strikesWithIt: false);
        foreach (var why in new[] { "strike", "hurt", "targeted" })
        {
            Fight(bow, why);
            Assert.False(bow.IsDrawn);
        }

        bow.Toggle();
        bow.Hurt();
        Wait(bow, 60);
        Assert.True(bow.IsDrawn);
        bow.Strike();
        Assert.False(bow.IsDrawn);
        Wait(bow, 1);
        Assert.False(bow.IsDrawn);
    }

    // SNZ-358: l'arco è l'arma con cui si tira. Il tiro non lo ripone: tirato mirando (che lo estrae col comando) resta in mano finché non si
    // ripreme il tasto; tirato senza averlo estratto, si ripone come la spada, 8 s dopo l'ultimo colpo.
    [Fact]
    public void TheBow_AfterAShot_StaysInHand()
    {
        var bow = new WeaponDraw(Parameters, strikesWithIt: false);
        bow.Toggle();
        bow.Shot();
        Assert.True(bow.IsDrawn);
        Wait(bow, 60);
        Assert.True(bow.IsDrawn);
        bow.Toggle();
        Assert.False(bow.IsDrawn);

        bow.Shot();
        Assert.True(bow.IsDrawn);
        Wait(bow, 7.9);
        Assert.True(bow.IsDrawn);
        Wait(bow, 0.2);
        Assert.False(bow.IsDrawn);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Dead_ItStaysAsItWas_AndBackToLifeItIsPutAway(bool byHand)
    {
        var weapon = Sword();
        if (byHand)
        {
            weapon.Toggle();
        }
        else
        {
            weapon.Strike();
        }

        Wait(weapon, 20, isDead: true);
        Assert.True(weapon.IsDrawn);
        weapon.Step(Step, isDead: false, isInHand: weapon.IsDrawn);
        Assert.False(weapon.IsDrawn);
        Wait(weapon, 1);
        Assert.False(weapon.IsDrawn);
    }

    private static void Fight(WeaponDraw weapon, string why)
    {
        switch (why)
        {
            case "strike":
                weapon.Strike();
                break;
            case "hurt":
                weapon.Hurt();
                break;
            default:
                weapon.Targeted();
                break;
        }
    }
}
