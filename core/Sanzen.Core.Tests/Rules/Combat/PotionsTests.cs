using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Rules.Combat;
using Sanzen.Core.Rules.Inventory;
using static Sanzen.Core.Tests.Rules.Combat.CombatTestContent;

namespace Sanzen.Core.Tests.Rules.Combat;

// T-018, RF-22: il tasto rapido beve la prima pozione dell'inventario, con l'effetto heal della quantità
// scritta nell'oggetto (heal), e ne consuma una; senza pozioni non succede niente.
public class PotionsTests
{
    private readonly CharacterInventory _inventory = new(4, 1, _ => Sanzen.Core.Common.CellSize.One);
    private readonly ItemRules _rules;
    private readonly Potions _potions;
    private readonly Combatant _player = Player(Id(1));

    public PotionsTests()
    {
        var next = 100;
        _rules = new ItemRules(Content.Items, Content.Parameters.Inventory, () => Id(++next));
        _potions = new Potions(Content.Items, _rules, NewSimulation().Abilities);
        Damage.Deal(Enemy(Id(2)), _player, 60, _ => { });
    }

    [Fact]
    public void Drink_HealsByTheAbilityOfThePotionAndConsumesOne()
    {
        _rules.Add(_inventory, Ore, 3);
        _rules.Add(_inventory, Potion, 2);

        var drunk = _potions.Drink(_player, _inventory);

        Assert.True(drunk.IsSuccess);
        Assert.Equal(Potion, drunk.Value);
        Assert.Equal(110 - 60 + 30, _player.Health.Current);
        Assert.Equal(1, _potions.Count(_inventory));
        Assert.Equal(3, _inventory.Slots[0]!.Quantity);

        Assert.True(_potions.Drink(_player, _inventory).IsSuccess);
        Assert.Equal(110, _player.Health.Current);
        Assert.Equal(0, _potions.Count(_inventory));
        Assert.Null(_inventory.Slots[1]);
    }

    // SNZ-28: una pozione porta gli effetti già registrati (qui un modificatore a tempo); si beve anche a vita piena, e la cura no.
    [Fact]
    public void Drink_APotionWithEffectsAppliesThemEvenAtFullHealth()
    {
        _player.Health.Restore(1000);
        var before = _player.Stats.Rounded(StatId.Damage);
        _rules.Add(_inventory, Vigor, 2);

        Assert.True(_potions.CanDrink(_player, _inventory));
        var drunk = _potions.Drink(_player, _inventory);

        Assert.True(drunk.IsSuccess);
        Assert.Equal(Vigor, drunk.Value);
        Assert.Equal(before + 4, _player.Stats.Rounded(StatId.Damage));
        Assert.Equal(1, _potions.Count(_inventory));
    }

    // L'HUD chiede a ogni fotogramma se si può bere: la domanda non alloca (le prove di allocazione di test-game).
    [Fact]
    public void CanDrink_DoesNotAllocate()
    {
        _rules.Add(_inventory, Ore, 3);
        _rules.Add(_inventory, Vigor, 1);
        _potions.CanDrink(_player, _inventory);

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 100; i++)
        {
            _potions.CanDrink(_player, _inventory);
        }

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    [Fact]
    public void Drink_WithoutPotionsDoesNothing()
    {
        _rules.Add(_inventory, Ore, 3);

        var drunk = _potions.Drink(_player, _inventory);

        Assert.Equal(CombatErrorCodes.NoPotion, Assert.Single(drunk.Errors).Code);
        Assert.Equal(110 - 60, _player.Health.Current);
        Assert.Equal(3, _inventory.Slots[0]!.Quantity);
        Assert.Equal(0, _potions.Count(_inventory));
    }

    [Fact]
    public void Drink_WhenDeadConsumesNothing()
    {
        _rules.Add(_inventory, Potion, 2);
        Damage.Deal(Enemy(Id(2)), _player, 1000, _ => { });

        var drunk = _potions.Drink(_player, _inventory);

        Assert.Equal(CombatErrorCodes.CasterDead, Assert.Single(drunk.Errors).Code);
        Assert.Equal(2, _potions.Count(_inventory));
        Assert.False(_potions.CanDrink(_player, _inventory));
    }

    [Fact]
    public void Drink_AtFullHealthDoesNothingAndConsumesNothing()
    {
        _rules.Add(_inventory, Potion, 2);
        Assert.True(_potions.CanDrink(_player, _inventory));
        _player.Health.Restore(1000);

        var drunk = _potions.Drink(_player, _inventory);

        Assert.Equal(CombatErrorCodes.HealthFull, Assert.Single(drunk.Errors).Code);
        Assert.Equal(_player.Health.Max, _player.Health.Current);
        Assert.Equal(2, _potions.Count(_inventory));
        Assert.False(_potions.CanDrink(_player, _inventory));
    }

    [Fact]
    public void FirstSlot_IsTheOneDrinkTakesFrom()
    {
        Assert.Equal(-1, _potions.FirstSlot(_inventory));
        _rules.Add(_inventory, Ore, 3);
        _rules.Add(_inventory, Potion, 2);

        Assert.Equal(1, _potions.FirstSlot(_inventory));
    }

    // SNZ-92: sul client la vita è quella detta dall'ospite, anche se la massima sale un attimo dopo.
    [Fact]
    public void TheHealthShownOnAClient_IsTheOneTheHostTold()
    {
        _player.Health.Show(42);
        Assert.Equal(42, _player.Health.Current);

        _player.Health.Show(0);
        Assert.True(_player.Health.IsDead);
        _player.Health.Show(10);
        Assert.Equal(10, _player.Health.Current);
    }
}
