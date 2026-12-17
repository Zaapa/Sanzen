using Sanzen.Core.Common;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Rules.Combat;
using Sanzen.Core.Rules.Inventory;
using Sanzen.Core.Sim;
using Sanzen.Core.Tests.Support;
using static Sanzen.Core.Tests.Rules.Combat.CombatTestContent;

namespace Sanzen.Core.Tests.Rules.Combat;

/// <summary>
/// SNZ-246: gli attacchi costano stamina. La classe di prova ha 50 di stamina che torna di 10 al secondo; <c>test_heavy</c> ne costa 20 e non ha
/// ricarica, <c>test_swing</c> ne costa 20 con mezzo secondo di ricarica, <c>test_strike</c> non costa niente. A zero la stamina è finita: finché
/// non torna piena si attacca lo stesso, ma più piano (la persona, 17/12: «Più piano, non fermo»): la ricarica dura <c>combat.spentSlowdown</c>
/// volte tanto (3 nei parametri di prova), e l'attacco non spende; così sull'ospite come sul client. Lo scudo spende la stessa.
/// </summary>
public sealed class StaminaTests
{
    private readonly Simulation _simulation = NewSimulation();
    private readonly Combatant _player = Player(Id(1));
    private readonly Combatant _enemy = Enemy(Id(2));

    private StaminaPool Pool => _player.Stamina!;

    [Fact]
    public void TheClassWithStamina_GivesItFull_ToItsCharacter_AndShieldAndAttacksShareIt()
    {
        Assert.Equal(50, Pool.Current);
        Assert.False(Pool.IsSpent);
        Assert.Same(Pool, _player.Guard!.Pool);
        Assert.Null(PlayerCombatants.Create(Id(3), Plain, 1, EquipmentBonus.None, Content.Parameters).Stamina);
    }

    [Fact]
    public void AnAttackThatCosts_SpendsItsCost()
    {
        Assert.True(_simulation.Abilities.Use(_player, Heavy, [_enemy]).IsSuccess);

        Assert.Equal(30, Pool.Current);
    }

    [Fact]
    public void RepeatedAttacks_RunItOut_AndThenTheyGoOnMoreSlowly_WithoutSpending_UntilItIsFullAgain()
    {
        Assert.True(_simulation.Abilities.Use(_player, Heavy, []).IsSuccess);
        Assert.True(_simulation.Abilities.Use(_player, Heavy, []).IsSuccess);

        // 10 resta, meno del costo: l'attacco parte lo stesso, e la finisce.
        Assert.True(_simulation.Abilities.Use(_player, Heavy, [_enemy]).IsSuccess);
        Assert.Equal(0, Pool.Current);
        Assert.True(Pool.IsSpent);
        Assert.Equal(3, Pool.Slowdown);

        // Finita, si attacca ancora e il colpo va a segno; non spende, e la stamina torna.
        var health = _enemy.Health.Current;
        Assert.True(_simulation.Abilities.Use(_player, Heavy, [_enemy]).IsSuccess);
        Assert.True(_enemy.Health.Current < health);
        _player.Tick(4.5);
        Assert.True(_simulation.Abilities.Use(_player, Heavy, []).IsSuccess);
        Assert.Equal(45, Pool.Current, 6);
        Assert.True(Pool.IsSpent);

        // Piena, non è più finita, e si attacca al passo di sempre.
        _player.Tick(0.5);
        Assert.False(Pool.IsSpent);
        Assert.Equal(1, Pool.Slowdown);
    }

    [Fact]
    public void WithItSpent_TheCooldownOfAnAttackThatCosts_LastsSpentSlowdownTimes()
    {
        Assert.True(_simulation.Abilities.Use(_player, Swing, []).IsSuccess);
        Assert.Equal(0.5, _player.Abilities.RemainingCooldown(Swing), 6);

        Pool.Spend(50);
        _player.Tick(0.5);
        var used = _simulation.Abilities.Use(_player, Swing, [_enemy]);

        Assert.True(used.IsSuccess);
        Assert.Equal(1.5, _player.Abilities.RemainingCooldown(Swing), 6);
        Assert.Equal(5, Pool.Current, 6); // non ha speso: solo quella tornata in mezzo secondo
    }

    [Fact]
    public void TheAttackThatRunsItOut_HasTheUsualCooldown_TheNextOneTheSlowerOne()
    {
        Pool.Spend(40);

        Assert.True(_simulation.Abilities.Use(_player, Swing, []).IsSuccess);
        Assert.True(Pool.IsSpent);
        Assert.Equal(0.5, _player.Abilities.RemainingCooldown(Swing), 6);

        _player.Tick(0.5);
        Assert.True(_simulation.Abilities.Use(_player, Swing, []).IsSuccess);
        Assert.Equal(1.5, _player.Abilities.RemainingCooldown(Swing), 6);
    }

    [Fact]
    public void WithItSpent_AnAttackThatCostsNothing_StillGoes()
    {
        Pool.Spend(50);

        Assert.True(_simulation.Abilities.Use(_player, Strike, [_enemy]).IsSuccess);
    }

    [Fact]
    public void WhoHasNoStamina_LikeAnEnemy_AttacksWithoutSpending()
    {
        for (var attack = 0; attack < 10; attack++)
        {
            Assert.True(_simulation.Abilities.Use(_enemy, Heavy, []).IsSuccess);
        }

        Assert.Null(_enemy.Stamina);
    }

    [Fact]
    public void TheHostAccepts_TheRequestOfAClientWhoseStaminaIsSpent()
    {
        var client = new Combatant(Id(4), CombatTeam.Players, new Sanzen.Core.Rules.Stats.Stats(new Dictionary<StatId, double> { [StatId.MaxHealth] = 100 }), [Heavy])
        {
            Stamina = new StaminaPool(Warrior.Stamina!, 3),
        };

        client.Stamina!.Spend(50);

        Assert.Null(_simulation.Abilities.WhyNot(client, Heavy));
    }

    [Fact]
    public void OnAClient_BeginSpendsAsTheHostWill_AndWhenSpent_GoesOnMoreSlowly()
    {
        var begun = _simulation.Abilities.Begin(_player, Swing);
        Assert.True(begun.IsSuccess);
        Assert.Equal(30, Pool.Current);
        Assert.Equal(new StaminaSpent(20, false), begun.Value.Stamina);

        Pool.Spend(30);
        _player.Abilities.CancelCooldown(Swing);
        var slow = _simulation.Abilities.Begin(_player, Swing);

        Assert.True(slow.IsSuccess);
        Assert.Equal(1.5, _player.Abilities.RemainingCooldown(Swing), 6);
        Assert.Equal(0, Pool.Current);
        Assert.Equal(default, slow.Value.Stamina);
    }

    [Fact]
    public void WhenTheHostRefuses_TheClientGetsBackWhatBeginSpent()
    {
        var begun = _simulation.Abilities.Begin(_player, Heavy);
        Pool.Refund(begun.Value.Stamina);
        Assert.Equal(50, Pool.Current);

        // Anche quella che l'aveva finita: non è più finita.
        Pool.Spend(40);
        var last = _simulation.Abilities.Begin(_player, Heavy);
        Assert.True(Pool.IsSpent);
        Pool.Refund(last.Value.Stamina);

        Assert.Equal(10, Pool.Current, 6);
        Assert.False(Pool.IsSpent);
        Assert.Equal(1, Pool.Slowdown);
    }

    [Fact]
    public void OnTheHost_AStaminaFullWithinTheNetMargin_IsFullAlready_LikeTheCooldown()
    {
        // Il client la spende quando comincia, l'ospite quando la richiesta arriva: il client la vede tornare piena un ritardo di rete prima.
        Pool.Spend(50);
        _player.Tick(4.8); // 48 di 50: piena fra 0,2 s

        Assert.True(_simulation.Abilities.Use(_player, Swing, [], earlySeconds: 0.25).IsSuccess);

        Assert.Equal(0.5, _player.Abilities.RemainingCooldown(Swing), 6);
        Assert.Equal(30, Pool.Current, 6);
        Assert.False(Pool.IsSpent);
    }

    [Fact]
    public void OnTheHost_TheAttackRightAfterTheOneThatFinishedItByAHair_KeepsTheUsualCooldown()
    {
        // L'ospite e il client la contano a passi diversi: finita per meno di quanta ne torna nel margine della rete, il client può averla vista
        // ancora non finita, e chiedere il colpo dopo al passo di sempre. Il colpo dopo ancora è più piano.
        Pool.Spend(30.5); // 19,5: il colpo la finisce per mezzo punto, meno dei 2,5 che tornano in 0,25 s
        Assert.True(_simulation.Abilities.Use(_player, Swing, [], earlySeconds: 0.25).IsSuccess);
        Assert.True(Pool.IsSpent);

        _player.Tick(0.5);
        Assert.True(_simulation.Abilities.Use(_player, Swing, [], earlySeconds: 0.25).IsSuccess);
        Assert.Equal(0.5, _player.Abilities.RemainingCooldown(Swing), 6);

        _player.Tick(0.5);
        Assert.True(_simulation.Abilities.Use(_player, Swing, [], earlySeconds: 0.25).IsSuccess);
        Assert.Equal(1.5, _player.Abilities.RemainingCooldown(Swing), 6);
    }

    [Fact]
    public void TheAttackRightAfterTheOneThatFinishedIt_IsSlower_WithoutTheNetMargin_OrIfItFinishedItByMore()
    {
        foreach (var (before, early) in new[] { (19.5, 0.0), (15.0, 0.25) })
        {
            var player = Player(Id(5));
            player.Stamina!.Spend(50 - before);
            Assert.True(_simulation.Abilities.Use(player, Swing, [], early).IsSuccess);
            player.Tick(0.5);

            Assert.True(_simulation.Abilities.Use(player, Swing, [], early).IsSuccess);
            Assert.Equal(1.5, player.Abilities.RemainingCooldown(Swing), 6);
        }
    }

    [Fact]
    public void OnTheHost_AStaminaFullOnlyAfterTheNetMargin_IsStillSpent()
    {
        Pool.Spend(50);
        _player.Tick(4.7); // piena fra 0,3 s

        Assert.True(_simulation.Abilities.Use(_player, Swing, [], earlySeconds: 0.25).IsSuccess);

        Assert.Equal(1.5, _player.Abilities.RemainingCooldown(Swing), 6);
        Assert.True(Pool.IsSpent);
    }

    [Fact]
    public void AttacksThatRunItOut_KeepTheShieldDownForAWhile_AndWithTheShieldUpItDoesNotComeBack()
    {
        var guard = _player.Guard!;
        guard.Hold(true);
        Assert.True(guard.IsRaised);
        _player.Tick(1);
        Assert.Equal(50, Pool.Current);
        guard.Hold(false);

        Pool.Spend(30);
        guard.Hold(true);
        _player.Tick(1);
        Assert.Equal(20, Pool.Current); // alzato: non torna
        guard.Hold(false);
        _player.Tick(1);
        Assert.Equal(30, Pool.Current, 6); // giù: torna

        Pool.Spend(30);
        guard.Hold(true);
        Assert.False(guard.IsRaised);
        _player.Tick(5);
        Assert.True(guard.IsRaised);
    }

    // SNZ-246, la persona il 17/12: senza stamina lo scudo «si alza più piano». raiseSeconds 0,2 × spentSlowdown 3 nei dati di prova: 0,6 s.
    private static readonly System.Numerics.Vector3 Ahead = new(0f, 0f, -1.2f);

    [Fact]
    public void WithItSpent_TheShieldRisesSlowly_AndUntilItIsUpItDoesNotBlock()
    {
        var guard = _player.Guard!;
        Pool.Spend(50);

        guard.Hold(true);
        Assert.True(guard.IsRaising);
        Assert.False(guard.IsRaised);
        Assert.Equal(GuardOutcome.None, guard.Meet(System.Numerics.Vector3.Zero, 0f, Ahead));

        _player.Tick(0.58);
        Assert.False(guard.IsRaised);
        _player.Tick(0.03);
        Assert.True(guard.IsRaised);
        Assert.False(guard.IsRaising);
    }

    [Fact]
    public void WithItSpent_LettingGoWhileItRises_StartsTheRiseOver()
    {
        var guard = _player.Guard!;
        Pool.Spend(50);
        guard.Hold(true);
        _player.Tick(0.5);

        guard.Hold(false);
        Assert.False(guard.IsRaising);
        guard.Hold(true);
        _player.Tick(0.5);

        Assert.False(guard.IsRaised);
    }

    [Fact]
    public void WithItSpent_ThePerfectParry_CountsFromWhenTheShieldIsUp()
    {
        var guard = _player.Guard!;
        Pool.Spend(50);
        guard.Hold(true);
        _player.Tick(0.61);

        Assert.True(guard.IsPerfect); // la finestra di 0,2 s comincia ora, non quando si è premuto
        _player.Tick(0.25);
        Assert.False(guard.IsPerfect);
    }

    [Fact]
    public void ABlockThatRunsItOut_LowersTheShield_AndHeldItRisesAgainSlowly()
    {
        var guard = _player.Guard!;
        Pool.Spend(30); // 20: un colpo parato la finisce
        guard.Hold(true);
        _player.Tick(0.5); // la parata perfetta è passata

        Assert.Equal(GuardOutcome.Blocked, guard.Meet(System.Numerics.Vector3.Zero, 0f, Ahead));
        Assert.True(Pool.IsSpent);
        Assert.False(guard.IsRaised);
        Assert.True(guard.IsRaising);

        _player.Tick(0.61);
        Assert.True(guard.IsRaised);
    }

    [Fact]
    public void WithStaminaLeft_TheShieldIsUpAtOnce()
    {
        var guard = _player.Guard!;

        guard.Hold(true);

        Assert.True(guard.IsRaised);
        Assert.False(guard.IsRaising);
    }

    [Fact]
    public void InTheRealData_EveryClassWithAnAttack_HasStamina_AndItsAttackCosts()
    {
        var content = ContentLoader.Load(new DirectoryContentSource(RepositoryPaths.GameData)).Value;
        var fighters = content.Classes.All.Where(each => each.BasicAttack is not null).ToList();

        Assert.NotEmpty(fighters);
        Assert.All(fighters, each =>
        {
            Assert.NotNull(each.Stamina);
            Assert.True(content.Abilities.Get(each.BasicAttack!.Value).StaminaCost > 0, $"{each.Id}: l'attacco base non costa stamina");
        });
    }
}
