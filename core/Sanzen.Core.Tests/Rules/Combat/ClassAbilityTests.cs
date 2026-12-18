using Sanzen.Core.Data.Ids;
using Sanzen.Core.Rules.Combat;
using Sanzen.Core.Rules.Inventory;
using Sanzen.Core.Sim;
using static Sanzen.Core.Tests.Rules.Combat.CombatTestContent;

namespace Sanzen.Core.Tests.Rules.Combat;

/// <summary>
/// SNZ-297: i due posti abilità della classe (<c>abilities</c> in <c>classi.json</c>, docs/ABILITA_CLASSE.md §1.2). La classe di prova ha 50 di
/// stamina che torna di 10 al secondo; <c>test_burst</c> nel primo posto costa 30 con 4 s di ricarica, <c>test_brace</c> nel secondo 15 con 2 s. Le
/// abilità dei posti hanno la loro ricarica e il loro costo, come gli attacchi; ma senza stamina sufficiente, o con la stamina finita, non partono (la
/// persona, 18/12, D4), mentre l'attacco base resta «più piano, non fermo». Decide l'ospite, col margine della rete per la stamina come per la ricarica.
/// </summary>
public sealed class ClassAbilityTests
{
    private readonly Simulation _simulation = NewSimulation();
    private readonly Combatant _player = Player(Id(1));

    private StaminaPool Pool => _player.Stamina!;

    [Fact]
    public void TheCharacter_HasTheAbilitiesOfItsClass_InTheirSlots_InTheOrderOfTheData()
    {
        Assert.Equal([Burst, Brace], _player.Abilities.Slotted);
        Assert.Equal(Burst, _player.Abilities.InSlot(0));
        Assert.Equal(Brace, _player.Abilities.InSlot(1));
        Assert.Null(_player.Abilities.InSlot(2));
        Assert.Null(_player.Abilities.InSlot(-1));
        Assert.True(_player.Abilities.IsSlotted(Burst));
        Assert.False(_player.Abilities.IsSlotted(Strike));
        Assert.Contains(Burst, _player.Abilities.Abilities);
        Assert.Null(_simulation.Abilities.WhyNot(_player, Brace));
        Assert.Empty(PlayerCombatants.Create(Id(3), Plain, 1, EquipmentBonus.None, Content.Parameters).Abilities.Slotted);
    }

    [Fact]
    public void AnAbilityOfASlot_SpendsItsCost_AndHasItsOwnCooldown()
    {
        Assert.True(_simulation.Abilities.Use(_player, Burst, []).IsSuccess);

        Assert.Equal(20, Pool.Current);
        Assert.Equal(4, _player.Abilities.RemainingCooldown(Burst));
        Assert.True(_player.Abilities.IsReady(Brace));
        Assert.Equal(CombatErrorCodes.AbilityNotReady, Error(_simulation.Abilities.Use(_player, Burst, [])));
        Assert.True(_simulation.Abilities.Use(_player, Brace, []).IsSuccess);
        Assert.Equal(5, Pool.Current);
    }

    [Fact]
    public void WithoutEnoughStamina_TheAbilityDoesNotStart_AndCostsNothing_WhileTheBasicAttackStillGoes()
    {
        Pool.Spend(25); // 25 resta, il turbine di prova ne vuole 30

        Assert.Equal(CombatErrorCodes.NotEnoughStamina, Error(_simulation.Abilities.Use(_player, Burst, [])));
        Assert.Equal(CombatErrorCodes.NotEnoughStamina, Error(_simulation.Abilities.Begin(_player, Burst)));
        Assert.Equal(CombatErrorCodes.NotEnoughStamina, _simulation.Abilities.WhyNot(_player, Burst));
        Assert.Equal(25, Pool.Current);
        Assert.True(_player.Abilities.IsReady(Burst));

        // L'altra costa meno e parte; l'attacco che costa parte anche senza abbastanza (SNZ-246).
        Assert.True(_simulation.Abilities.Use(_player, Brace, []).IsSuccess);
        Assert.True(_simulation.Abilities.Use(_player, Heavy, []).IsSuccess);
        Assert.Equal(0, Pool.Current);
    }

    [Fact]
    public void WithTheStaminaSpent_TheAbilitiesDoNotStart_UntilItIsFullAgain_EvenWithEnoughForTheCost()
    {
        Pool.Spend(50);
        _player.Tick(4); // 40: più del costo, ma ancora finita

        Assert.True(Pool.IsSpent);
        Assert.Equal(CombatErrorCodes.NotEnoughStamina, Error(_simulation.Abilities.Use(_player, Brace, [])));
        _player.Tick(1);
        Assert.False(Pool.IsSpent);
        Assert.True(_simulation.Abilities.Use(_player, Brace, []).IsSuccess);
        Assert.Equal(35, Pool.Current);
    }

    [Fact]
    public void TheHost_GivesTheStaminaTheMarginOfTheNetwork_LikeTheCooldown()
    {
        Pool.Spend(21); // 29: il client, che conta a passi diversi, può averne visti 30

        Assert.Equal(CombatErrorCodes.NotEnoughStamina, _simulation.Abilities.WhyNot(_player, Burst));
        Assert.Null(_simulation.Abilities.WhyNot(_player, Burst, earlySeconds: 0.2));
        Assert.True(_simulation.Abilities.Use(_player, Burst, [], earlySeconds: 0.2).IsSuccess);
        Assert.Equal(0, Pool.Current);
        Assert.Equal(CombatErrorCodes.NotEnoughStamina, _simulation.Abilities.WhyNot(_player, Brace, earlySeconds: 0.2));
    }

    [Fact]
    public void AnAbilityThatIsNotInTheSlots_IsUnknownToTheHost()
    {
        Assert.Equal(CombatErrorCodes.AbilityUnknown, _simulation.Abilities.WhyNot(_player, new AbilityId("test_rage")));
    }

    private static string Error<T>(Sanzen.Core.Common.Result<T> result)
    {
        Assert.False(result.IsSuccess);
        return result.Errors[0].Code;
    }
}
