using System.Numerics;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Definitions.Effects;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Events;
using Sanzen.Core.Rules.Combat;
using Sanzen.Core.Sim;
using Sanzen.Core.Tests.Support;
using static Sanzen.Core.Tests.Rules.Combat.CombatTestContent;

namespace Sanzen.Core.Tests.Rules.Combat;

/// <summary>
/// SNZ-299: il turbine del guerriero (docs/ABILITA_CLASSE.md §3), un'abilità a colpi. <c>test_whirl</c> è un cerchio di 3 m, costa 40 e si ricarica in
/// 10 s, dura 1 s coi colpi a 0,23 e a 0,6 s (dove la lama passa davanti, nella clip), ognuno da 0,9 volte il danno, e l'ultimo spinge via di 1 m in
/// 0,2 s; finché dura si va a metà passo. All'uso partono ricarica, stamina e tempo, i colpi arrivano dopo, a chi c'è in quel momento; lo scatto li
/// ferma, e lo scudo resta giù.
/// </summary>
public sealed class WhirlwindTests
{
    private readonly List<IDomainEvent> _events = [];
    private readonly Simulation _simulation;
    private readonly Combatant _player = Player(Id(1));
    private readonly Combatant _goblin = Enemy(Id(2));
    private readonly Combatant _friend = Player(Id(3));

    public WhirlwindTests()
    {
        _simulation = SimulationBuilder.CreateStandard(Content)
            .Subscribe<CombatantDamaged>(_events.Add)
            .Subscribe<CombatantKnockedBack>(_events.Add)
            .Build();
    }

    private IReadOnlyList<Combatant> Around => [_goblin, _friend, _player];

    [Fact]
    public void Using_ItSpendsAndRecharges_AndStartsTheSpin_WithoutHittingAnyoneYet()
    {
        var used = _simulation.Abilities.Use(_player, Whirl, Around);

        Assert.True(used.IsSuccess);
        Assert.Empty(used.Value.Targets);
        Assert.Empty(_events);
        Assert.Equal(10, _player.Abilities.RemainingCooldown(Whirl));
        Assert.Equal(10, _player.Stamina!.Current);
        Assert.True(_player.Pulses.IsOn);
        Assert.Equal(Whirl, _player.Pulses.Ability);
        Assert.Equal(0.5f, _player.Pulses.PaceShare);
    }

    [Fact]
    public void ThePulses_AreDueAtTheirInstants_OnceEach_AndTheSpinEndsAfterItsDuration()
    {
        _simulation.Abilities.Use(_player, Whirl, []);

        _player.Tick(0.2);
        Assert.False(_player.Pulses.TryTake(out _, out _, out _));
        _player.Tick(0.05);
        Assert.True(_player.Pulses.TryTake(out var ability, out var pulse, out var pulses));
        Assert.Equal((Whirl, 0, 2), (ability, pulse, pulses));
        Assert.False(_player.Pulses.TryTake(out _, out _, out _));
        _player.Tick(0.4);
        Assert.True(_player.Pulses.TryTake(out _, out pulse, out _));
        Assert.Equal(1, pulse);
        Assert.True(_player.Pulses.IsOn);
        _player.Tick(0.4);
        Assert.False(_player.Pulses.IsOn);
        Assert.Equal(1f, _player.Pulses.PaceShare);
        Assert.False(_player.Pulses.TryTake(out _, out _, out _));
        Assert.Equal(2, _player.Pulses.Struck);
    }

    [Fact]
    public void EachPulse_HitsTheEnemiesAround_ForPointNineOfTheDamage_AndOnlyTheLastPushesThemAway()
    {
        _simulation.Abilities.Use(_player, Whirl, []);
        var from = new Vector3(1, 0, 2);

        var first = _simulation.Abilities.Pulse(_player, Whirl, 0, 2, Around, from);
        var second = _simulation.Abilities.Pulse(_player, Whirl, 1, 2, Around, from);

        // Danno 5 + 2 della classe = 7, per 0,9 = 6,3, meno 1 di riduzione: 5 a colpo. Il compagno non si ferisce e non si spinge.
        Assert.Equal([_goblin.Id, _friend.Id], first.Value.Targets);
        Assert.Equal([5, 5], _events.OfType<CombatantDamaged>().Select(damaged => damaged.Amount));
        Assert.All(_events.OfType<CombatantDamaged>(), damaged => Assert.Equal(_goblin.Id, damaged.TargetId));
        Assert.Equal(20, _goblin.Health.Current);
        Assert.Equal(_player.Health.Max, _friend.Health.Current);
        Assert.Equal(new CombatantKnockedBack(_goblin.Id, _player.Id, 1.0, 0.2, from), Assert.Single(_events.OfType<CombatantKnockedBack>()));
        Assert.IsType<CombatantKnockedBack>(_events[^1]); // dopo il danno del suo colpo
        Assert.True(second.IsSuccess);
    }

    [Fact]
    public void WithoutTheCentre_ThePushStartsFromTheCaster_AndNobodyDeadOrDodgingIsPushed()
    {
        _player.MoveTo("x", new Vector3(4, 0, 4));
        var other = Enemy(Id(4));
        other.Dodge(0.5);

        _simulation.Abilities.Pulse(_player, Whirl, 1, 2, [_goblin, other]);

        var pushed = Assert.Single(_events.OfType<CombatantKnockedBack>());
        Assert.Equal((_goblin.Id, new Vector3(4, 0, 4)), (pushed.TargetId, pushed.From));
        _events.Clear();
        _goblin.Health.Lose(_goblin.Health.Current);
        _simulation.Abilities.Pulse(_player, Whirl, 1, 2, [_goblin]);
        Assert.Empty(_events);
    }

    [Fact]
    public void TheDash_StopsTheSpin_AndThePulsesLeftDoNotStart_EvenIfAlreadyDue()
    {
        _simulation.Abilities.Use(_player, Whirl, []);
        _player.Tick(0.25);

        _player.Dodge(0.3);

        Assert.False(_player.Pulses.IsOn);
        Assert.False(_player.Pulses.TryTake(out _, out _, out _));
        _player.Tick(0.5);
        Assert.False(_player.Pulses.TryTake(out _, out _, out _));
        Assert.Equal(1f, _player.Pulses.PaceShare);
    }

    [Fact]
    public void KnockedOutOrFrozen_TheSpinStops()
    {
        _simulation.Abilities.Use(_player, Whirl, []);
        _player.Statuses.Freeze(2, Content.Parameters.Status);
        _player.Tick(0.3);

        Assert.False(_player.Pulses.IsOn);
        Assert.False(_player.Pulses.TryTake(out _, out _, out _));
    }

    [Fact]
    public void TheRaisedShield_GoesDownWhenTheSpinStarts_AndStaysDownUntilItEnds()
    {
        var guard = _player.Guard!;
        _player.HoldGuard(true);
        _player.Tick(0.5);
        Assert.True(guard.IsRaised);

        _simulation.Abilities.Use(_player, Whirl, []);
        Assert.False(guard.IsRaised);
        _player.HoldGuard(true);
        _player.Tick(0.5);
        _player.HoldGuard(true);
        Assert.False(guard.IsRaised);

        _player.Tick(0.6);
        _player.HoldGuard(true);
        _player.Tick(0.5);
        Assert.True(guard.IsRaised);
    }

    [Fact]
    public void OnTheClient_TheSpinKeepsItsTimeAndPace_ButNoPulseIsDueThere()
    {
        Assert.True(_simulation.Abilities.Begin(_player, Whirl).IsSuccess);

        Assert.True(_player.Pulses.IsOn);
        Assert.Equal(0.5f, _player.Pulses.PaceShare);
        _player.Tick(0.7);
        Assert.False(_player.Pulses.TryTake(out _, out _, out _));
    }

    [Fact]
    public void DuringTheSpin_TheBasicAttackIsRefused_OnTheHostAndOnTheClient_AndComesBackWhenItEnds()
    {
        _simulation.Abilities.Use(_player, Whirl, []);

        Assert.Equal(CombatErrorCodes.Spinning, _simulation.Abilities.WhyNot(_player, Strike));
        Assert.Equal(CombatErrorCodes.Spinning, Error(_simulation.Abilities.Use(_player, Strike, [_goblin])));
        Assert.Empty(_events);
        var client = Player(Id(5));
        _simulation.Abilities.Begin(client, Whirl);
        Assert.Equal(CombatErrorCodes.Spinning, Error(_simulation.Abilities.Begin(client, Strike)));
        Assert.True(client.Abilities.IsReady(Strike));

        _player.Tick(1.1);
        Assert.True(_simulation.Abilities.Use(_player, Strike, [_goblin]).IsSuccess);
    }

    [Fact]
    public void AnAbilityWithoutPulses_HitsWhenUsed_AsAlways()
    {
        _simulation.Abilities.Use(_player, Strike, [_goblin]);

        Assert.False(_player.Pulses.IsOn);
        Assert.Single(_events.OfType<CombatantDamaged>());
        Assert.True(new DamageEffectDef().AppliesOn(1, 2));
        Assert.True(new KnockbackEffectDef(1, 0.2).AppliesOn(0, 2));
        Assert.False(new KnockbackEffectDef(1, 0.2, LastPulse: true).AppliesOn(0, 2));
        Assert.True(new KnockbackEffectDef(1, 0.2, LastPulse: true).AppliesOn(0, 1));
    }

    [Fact]
    public void TheCircle_GetsTheReachToleranceOfTheMelee()
    {
        var circle = Content.Abilities.Get(Whirl).Targeting;

        Assert.Equal(3.5, circle.WithMeleeReach(0.5).Radius);
        Assert.Equal(1.5, circle.WithMeleeReach(0.5).Height);
    }

    [Fact]
    public void InTheGameData_TheWhirlwind_IsTheFirstAbilityOfTheWarrior_WithTheNumbersOfTheDesign()
    {
        var content = ContentLoader.Load(new DirectoryContentSource(RepositoryPaths.GameData)).Value;
        var warrior = content.Classes.Get(new ClassId("warrior"));
        var whirlwind = content.Abilities.Get(warrior.Abilities[0]);

        Assert.Equal(new AbilityId("whirlwind"), whirlwind.Id);
        Assert.Equal((TargetShape.Circle, 3.0, 40.0, 10.0, 1.0, 0.5), (whirlwind.Targeting.Shape, whirlwind.Targeting.Radius, whirlwind.StaminaCost, whirlwind.CooldownSeconds,
            whirlwind.DurationSeconds, whirlwind.PaceShare));
        Assert.Equal([0.23, 0.6], whirlwind.Pulses!);
        Assert.Equal("whirlwind", whirlwind.Gesture);
        Assert.Equal(new DamageEffectDef(0.9), whirlwind.Effects[0]);
        Assert.Equal(new KnockbackEffectDef(1.0, whirlwind.Effects.OfType<KnockbackEffectDef>().Single().Seconds, LastPulse: true), whirlwind.Effects[1]);
    }

    private static string Error<T>(Sanzen.Core.Common.Result<T> result)
    {
        Assert.False(result.IsSuccess);
        return result.Errors[0].Code;
    }
}
