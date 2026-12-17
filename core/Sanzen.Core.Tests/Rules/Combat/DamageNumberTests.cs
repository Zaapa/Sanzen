using Sanzen.Core.Common;
using Sanzen.Core.Events;
using Sanzen.Core.Rules.Combat;
using static Sanzen.Core.Tests.Rules.Combat.CombatTestContent;

namespace Sanzen.Core.Tests.Rules.Combat;

// SNZ-225: il numero sopra chi è colpito o curato. Il colore dice di chi è il danno (un nemico, o un alleato o sé), la cura ha il suo; la parata
// perfetta e la schivata hanno un segno al posto del numero. Il valore è quello deciso da chi decide: sul client arriva con la vita.
public class DamageNumberTests
{
    [Theory]
    [InlineData(CombatTeam.Enemies, DamageNumberKind.EnemyDamage)]
    [InlineData(CombatTeam.Objects, DamageNumberKind.EnemyDamage)]
    [InlineData(CombatTeam.Players, DamageNumberKind.AllyDamage)]
    public void ABlow_ShowsThePointsLost_InTheColourOfWhoTookIt(CombatTeam team, DamageNumberKind kind)
    {
        var number = DamageNumber.Of(new CombatantDamaged(Id(1), Id(2), 12, 18), team);

        Assert.Equal(new DamageNumber(kind, 12), number);
    }

    [Fact]
    public void ABlowOnSomeoneWhoIsNotFightingHere_IsAnAlly()
    {
        // Sul client i compagni non hanno un combattente: solo la pedina.
        Assert.Equal(new DamageNumber(DamageNumberKind.AllyDamage, 7), DamageNumber.Of(new CombatantDamaged(Id(1), Id(2), 7, 50), null));
    }

    [Fact]
    public void ABlowTheArmourTakesAll_ShowsZero_AndABlockedOneWhatIsLeft()
    {
        Assert.Equal(new DamageNumber(DamageNumberKind.EnemyDamage, 0), DamageNumber.Of(new CombatantDamaged(Id(1), Id(2), 0, 30), CombatTeam.Enemies));
        Assert.Equal(new DamageNumber(DamageNumberKind.AllyDamage, 3),
            DamageNumber.Of(new CombatantDamaged(Id(1), Id(2), 3, 90) { Guard = GuardOutcome.Blocked }, CombatTeam.Players));
    }

    [Theory]
    [InlineData(CombatTeam.Players)]
    [InlineData(CombatTeam.Enemies)]
    public void APerfectParry_HasItsOwnSign(CombatTeam team)
    {
        var number = DamageNumber.Of(new CombatantDamaged(Id(1), Id(2), 0, 90) { Guard = GuardOutcome.Parried }, team);

        Assert.Equal(new DamageNumber(DamageNumberKind.Parry, 0), number);
        Assert.False(number.ShowsValue);
    }

    [Fact]
    public void ADodgeAndAHeal_HaveTheirOwnKind()
    {
        Assert.Equal(new DamageNumber(DamageNumberKind.Dodge, 0), DamageNumber.Dodged);
        Assert.False(DamageNumber.Dodged.ShowsValue);
        Assert.Equal(new DamageNumber(DamageNumberKind.Heal, 25), DamageNumber.Of(new CombatantHealed(Id(1), 25, 80)));
        Assert.True(DamageNumber.Of(new CombatantHealed(Id(1), 25, 80)).ShowsValue);
    }

    // Sul client la cura si vede dalla vita che l'ospite dice dopo quella di prima: senza un colpo, più alta, con la stessa massima.
    [Fact]
    public void OnTheClient_AHealIsTheHealthThatGoesUpWithoutABlow()
    {
        var before = new ToldHealth(50, 110, false);

        Assert.Equal(30, DamageNumber.HealIn(before, new ToldHealth(80, 110, false), false));
    }

    [Fact]
    public void OnTheClient_WhatIsNotAHeal_ShowsNothing()
    {
        var alive = new ToldHealth(50, 110, false);

        // Un colpo, la stessa vita, la vita che scende senza colpo.
        Assert.Equal(0, DamageNumber.HealIn(alive, new ToldHealth(80, 110, false), true));
        Assert.Equal(0, DamageNumber.HealIn(alive, new ToldHealth(50, 110, false), false));
        Assert.Equal(0, DamageNumber.HealIn(alive, new ToldHealth(40, 110, false), false));

        // La vita massima che cambia (un livello, l'equipaggiamento) non è una cura.
        Assert.Equal(0, DamageNumber.HealIn(alive, new ToldHealth(60, 120, false), false));

        // Chi rinasce o è rialzato da KO non si è curato: torna.
        Assert.Equal(0, DamageNumber.HealIn(new ToldHealth(0, 110, false), new ToldHealth(110, 110, false), false));
        Assert.Equal(0, DamageNumber.HealIn(new ToldHealth(0, 110, true), new ToldHealth(30, 110, false), false));
    }
}
