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
/// ricarica, <c>test_strike</c> non costa niente. A zero la stamina è finita: un attacco che costa non parte, sull'ospite come sul client, finché
/// non torna piena; lo scudo spende la stessa.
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
    public void RepeatedAttacks_RunItOut_AndThenTheyAreRefused_UntilItIsFullAgain()
    {
        Assert.True(_simulation.Abilities.Use(_player, Heavy, []).IsSuccess);
        Assert.True(_simulation.Abilities.Use(_player, Heavy, []).IsSuccess);

        // 10 resta, meno del costo: l'attacco parte lo stesso, e la finisce.
        Assert.True(_simulation.Abilities.Use(_player, Heavy, [_enemy]).IsSuccess);
        Assert.Equal(0, Pool.Current);
        Assert.True(Pool.IsSpent);

        var health = _enemy.Health.Current;
        var refused = _simulation.Abilities.Use(_player, Heavy, [_enemy]);
        Assert.Equal(CombatErrorCodes.OutOfStamina, Assert.Single(refused.Errors).Code);
        Assert.Equal(health, _enemy.Health.Current);

        // Torna di 10 al secondo, ma finché non è piena resta finita.
        _player.Tick(4.5);
        Assert.Equal(45, Pool.Current, 6);
        Assert.Equal(CombatErrorCodes.OutOfStamina, Assert.Single(_simulation.Abilities.Use(_player, Heavy, []).Errors).Code);
        _player.Tick(0.5);
        Assert.False(Pool.IsSpent);
        Assert.True(_simulation.Abilities.Use(_player, Heavy, []).IsSuccess);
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
    public void TheHostRefusesTheRequestOfAClient_WhoseStaminaIsSpent()
    {
        var client = new Combatant(Id(4), CombatTeam.Players, new Sanzen.Core.Rules.Stats.Stats(new Dictionary<StatId, double> { [StatId.MaxHealth] = 100 }), [Heavy])
        {
            Stamina = new StaminaPool(Warrior.Stamina!),
        };
        Assert.Null(_simulation.Abilities.WhyNot(client, Heavy));

        client.Stamina!.Spend(50);

        Assert.Equal(CombatErrorCodes.OutOfStamina, _simulation.Abilities.WhyNot(client, Heavy));
    }

    [Fact]
    public void OnAClient_BeginSpendsAsTheHostWill_AndRefusesWhenSpent()
    {
        Assert.True(_simulation.Abilities.Begin(_player, Heavy).IsSuccess);
        Assert.Equal(30, Pool.Current);

        Pool.Spend(30);

        Assert.Equal(CombatErrorCodes.OutOfStamina, Assert.Single(_simulation.Abilities.Begin(_player, Heavy).Errors).Code);
    }

    [Fact]
    public void AttacksThatRunItOut_KeepTheShieldDown_AndWithTheShieldUpItDoesNotComeBack()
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
