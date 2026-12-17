using System.Numerics;
using Sanzen.Core.Common;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Events;
using Sanzen.Core.Rules.Combat;
using Sanzen.Core.Rules.Inventory;
using Sanzen.Core.Sim;
using static Sanzen.Core.Tests.Rules.Combat.CombatTestContent;

namespace Sanzen.Core.Tests.Rules.Combat;

/// <summary>
/// SNZ-190: lo scudo alzato para i colpi da davanti, con la resistenza che scende; alzato appena prima del colpo è una parata perfetta. I numeri
/// sono quelli di <c>guard</c> della classe di prova: arco 120°, riduzione 0,75, resistenza 50 e 20 a colpo, 10 al secondo, parata perfetta
/// entro 0,2 s e di nuovo dopo 0,5 s giù, 1 s di barcollare, contrattacco entro 1,5 s a doppio danno.
/// </summary>
public sealed class ShieldGuardTests
{
    private const int Blow = 20;

    private static readonly Vector3 Ahead = new(0f, 0f, -1.2f);

    private readonly List<IDomainEvent> _published = [];
    private readonly Simulation _simulation = NewSimulation();
    private readonly Combatant _player = Player(Id(1));
    private readonly Combatant _enemy = Enemy(Id(2), maxHealth: 500);
    private long _tick;

    public ShieldGuardTests()
    {
        _simulation.State.Combat.Add(_player);
        _simulation.State.Combat.Add(_enemy);
        _player.MoveTo("arena", Vector3.Zero);
        _enemy.MoveTo("arena", Ahead);
    }

    private ShieldGuard Guard => _player.Guard!;

    private int Lost => _player.Health.Max - _player.Health.Current;

    [Fact]
    public void TheWarrior_HasTheShieldOfItsClass_AndAClassWithoutGuardHasNone()
    {
        Assert.Equal(Warrior.Guard, Guard.Definition);
        Assert.Null(PlayerCombatants.Create(Id(3), Plain, 1, EquipmentBonus.None, Content.Parameters).Guard);
    }

    [Fact]
    public void ABlowFromTheFront_OnTheRaisedShield_LosesTheReduction_AndCostsStamina()
    {
        Raise();
        Pass(0.3);

        Assert.Equal(5, Damage.Deal(_enemy, _player, Blow, _published.Add));

        Assert.Equal(5, Lost);
        Assert.Equal(GuardOutcome.Blocked, Assert.IsType<CombatantDamaged>(Assert.Single(_published)).Guard);
        Assert.Equal(30, Guard.Stamina);
        Assert.False(_enemy.IsStaggered);
    }

    [Theory]
    [InlineData(0f, 1.2f)] // da dietro
    [InlineData(1.2f, 0f)] // di lato
    [InlineData(-1.2f, 0.1f)]
    public void ABlowFromBehindOrTheSide_IsNotBlocked(float x, float z)
    {
        _enemy.MoveTo("arena", new Vector3(x, 0f, z));
        Raise();
        Pass(0.3);

        Assert.Equal(Blow, Damage.Deal(_enemy, _player, Blow, _published.Add));
        Assert.Equal(GuardOutcome.None, Assert.IsType<CombatantDamaged>(Assert.Single(_published)).Guard);
        Assert.Equal(50, Guard.Stamina);
    }

    // Il davanti è quello verso cui guarda: girato, lo scudo copre l'altra parte.
    [Fact]
    public void TheFront_IsWhereItLooks()
    {
        _player.Face(MathF.PI);
        Raise();
        Pass(0.3);

        Assert.Equal(Blow, Damage.Deal(_enemy, _player, Blow, _published.Add));

        _enemy.MoveTo("arena", -Ahead);
        Assert.Equal(5, Damage.Deal(_enemy, _player, Blow, _published.Add));
    }

    [Fact]
    public void WithTheShieldDown_ABlowHurtsInFull()
    {
        Pass(0.3);

        Assert.Equal(Blow, Damage.Deal(_enemy, _player, Blow, _published.Add));
        Assert.False(Guard.IsRaised);
    }

    [Fact]
    public void WhenStaminaRunsOut_TheShieldLowers_AndRisesAgainMoreSlowly()
    {
        Raise();
        Pass(0.3);
        Damage.Deal(_enemy, _player, Blow, _published.Add);
        Damage.Deal(_enemy, _player, Blow, _published.Add);
        Assert.True(Guard.IsRaised);

        Damage.Deal(_enemy, _player, Blow, _published.Add);
        Assert.Equal(0, Guard.Stamina);
        Assert.False(Guard.IsRaised);
        Assert.True(Guard.IsSpent);
        Assert.Equal(Blow, Damage.Deal(_enemy, _player, Blow, _published.Add));

        // Il comando è ancora tenuto: lo scudo si rialza più piano (SNZ-246, la persona il 17/12: «si alza più piano»), in raiseSeconds 0,2 per
        // spentSlowdown 3; intanto la stamina torna, poi a scudo alzato si ferma.
        Guard.Hold(true);
        Pass(0.5);
        Assert.False(Guard.IsRaised);
        Pass(0.15);
        Assert.True(Guard.IsRaised);
        Assert.Equal(6.5, Guard.Stamina, 6);
    }

    [Fact]
    public void WithTheShieldUp_StaminaDoesNotComeBack_AndDownItDoes()
    {
        Raise();
        Pass(0.3);
        Damage.Deal(_enemy, _player, Blow, _published.Add);
        Pass(2);
        Assert.Equal(30, Guard.Stamina);

        Guard.Hold(false);
        Pass(1);
        Assert.Equal(40, Guard.Stamina, 6);
    }

    [Fact]
    public void WithTheShieldUp_OneWalksAtThePaceOfTheClass()
    {
        Assert.Equal(1f, Guard.PaceShare);
        Raise();
        Assert.Equal(0.5f, Guard.PaceShare);
    }

    [Fact]
    public void AParry_RightAfterRaising_TakesNothing_StaggersTheAttacker_AndCostsNoStamina()
    {
        Raise();
        Pass(0.1);

        Assert.Equal(0, Damage.Deal(_enemy, _player, Blow, _published.Add));

        Assert.Equal(0, Lost);
        var parried = Assert.IsType<CombatantDamaged>(Assert.Single(_published));
        Assert.Equal(new CombatantDamaged(_player.Id, _enemy.Id, 0, _player.Health.Max) { Guard = GuardOutcome.Parried }, parried);
        Assert.Equal(50, Guard.Stamina);
        Assert.True(_enemy.IsStaggered);
        Assert.Equal(CombatErrorCodes.Staggered, Assert.Single(_simulation.Abilities.Use(_enemy, Strike, [_player]).Errors).Code);
    }

    [Fact]
    public void AfterTheWindow_ItIsAPlainBlock()
    {
        Raise();
        Pass(0.25);

        Assert.Equal(5, Damage.Deal(_enemy, _player, Blow, _published.Add));
        Assert.False(_enemy.IsStaggered);
    }

    [Fact]
    public void TheStagger_Ends()
    {
        Raise();
        Pass(0.1);
        Damage.Deal(_enemy, _player, Blow, _published.Add);

        Pass(1.05);

        Assert.False(_enemy.IsStaggered);
    }

    // Su e giù di continuo la finestra non resta aperta: si riapre dopo mezzo secondo giù.
    [Theory]
    [InlineData(0.3, GuardOutcome.Blocked)]
    [InlineData(0.6, GuardOutcome.Parried)]
    public void RaisingAgain_OpensTheWindow_OnlyAfterTheShieldWasDown(double down, GuardOutcome outcome)
    {
        Raise();
        Pass(1);
        Guard.Hold(false);
        Pass(down);
        Raise();
        Pass(0.05);

        Damage.Deal(_enemy, _player, Blow, _published.Add);

        Assert.Equal(outcome, Assert.IsType<CombatantDamaged>(Assert.Single(_published)).Guard);
    }

    [Fact]
    public void TheCounter_AfterAParry_DoesMoreDamage_OnceAndInTime()
    {
        var plain = Damage.Amount(_player, _enemy, 1);
        var doubled = Damage.Amount(_player, _enemy, 2);
        Parry();

        Pass(1.4);
        Assert.Equal(doubled, Counter());

        Pass(1.1);
        Assert.Equal(plain, Counter());
    }

    [Fact]
    public void TheCounter_TooLate_IsAPlainBlow()
    {
        var plain = Damage.Amount(_player, _enemy, 1);
        Parry();

        Pass(1.6);

        Assert.Equal(plain, Counter());
    }

    // Su chi è collegato il colpo si decide quando l'ha visto (SNZ-113): lo scudo alzato in quel momento para alla perfezione.
    [Theory]
    [InlineData(0.15, GuardOutcome.Parried)]
    [InlineData(0.35, GuardOutcome.Blocked)]
    [InlineData(-0.05, GuardOutcome.None)]
    public void ABlowOnARemotePlayer_MeetsTheShieldWhenHeSeesIt(double raisedBefore, GuardOutcome outcome)
    {
        const double delay = 0.2;
        _player.BlowDelaySeconds = delay;
        var (raised, struck) = (false, false);
        for (var time = 0.0; time < 1; time += 0.01)
        {
            if (!raised && time >= 0.5 + delay - raisedBefore - 1e-9)
            {
                Raise();
                raised = true;
            }

            if (!struck && time >= 0.5 - 1e-9)
            {
                Damage.Deal(_enemy, _player, Blow, _published.Add);
                struck = true;
            }

            Pass(0.01);
        }

        Assert.Equal(outcome, Assert.IsType<CombatantDamaged>(Assert.Single(_published)).Guard);
    }

    [Fact]
    public void ADodge_ComesBeforeTheShield()
    {
        Raise();
        _player.Dodge(0.15);

        Damage.Deal(_enemy, _player, Blow, _published.Add);

        Assert.IsType<CombatantDodged>(Assert.Single(_published));
        Assert.False(_enemy.IsStaggered);
    }

    private void Raise() => Guard.Hold(true);

    private void Parry()
    {
        Raise();
        Pass(0.1);
        Damage.Deal(_enemy, _player, Blow, _published.Add);
        Assert.Equal(GuardOutcome.Parried, Assert.IsType<CombatantDamaged>(_published[^1]).Guard);
        Guard.Hold(false);
    }

    // Il colpo del giocatore sul nemico: quanta vita gli toglie.
    private int Counter()
    {
        var before = _enemy.Health.Current;
        Assert.True(_simulation.Abilities.Use(_player, Strike, [_enemy]).IsSuccess);
        return before - _enemy.Health.Current;
    }

    private void Pass(double seconds) => _simulation.Tick(new SimTick(++_tick, seconds));
}
