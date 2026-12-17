using Sanzen.Core.Rules.Combat;
using Sanzen.Core.Rules.Inventory;
using static Sanzen.Core.Tests.Rules.Combat.CombatTestContent;

namespace Sanzen.Core.Tests.Rules.Combat;

// SNZ-220: il rombo delle quattro scorciatoie (su, destra, giù, sinistra) prende il posto della cintura delle pozioni. Finché il
// giocatore non lo sistema mostra i consumabili che ha addosso, nell'ordine dell'inventario; sistemato, tiene ciò che ci ha messo,
// anche quando l'oggetto finisce. Usare una scorciatoia consuma proprio quell'oggetto.
public class QuickSlotsTests
{
    private readonly CharacterInventory _inventory = new(4, 1, _ => Sanzen.Core.Common.CellSize.One);
    private readonly ItemRules _rules;
    private readonly QuickSlots _quick;
    private readonly Combatant _player = Player(Id(1));

    public QuickSlotsTests()
    {
        var next = 100;
        _rules = new ItemRules(Content.Items, Content.Parameters.Inventory, () => Id(++next));
        _quick = new QuickSlots(new Potions(Content.Items, _rules, NewSimulation().Abilities));
        Damage.Deal(Enemy(Id(2)), _player, 90, _ => { });
    }

    [Fact]
    public void AnUnarrangedBar_ShowsTheConsumablesCarriedInInventoryOrder()
    {
        _rules.Add(_inventory, Ore, 3);
        _rules.Add(_inventory, Elixir, 1);
        _rules.Add(_inventory, Potion, 2);

        var shown = _quick.Shown(QuickBar.Unarranged, _inventory);

        Assert.False(shown.Arranged);
        Assert.Equal([Elixir, Potion, null, null], shown.Items);
        Assert.Equal(1, _quick.Count(shown, QuickSlot.Up, _inventory));
        Assert.Equal(2, _quick.Count(shown, QuickSlot.Right, _inventory));
        Assert.Equal(0, _quick.Count(shown, QuickSlot.Down, _inventory));
    }

    [Fact]
    public void Assign_PutsAConsumableInASlotAndTheBarIsArranged()
    {
        _rules.Add(_inventory, Potion, 2);

        var assigned = _quick.Assign(QuickBar.Unarranged, QuickSlot.Left, Potion, _inventory);

        Assert.True(assigned.IsSuccess);
        Assert.True(assigned.Value.Arranged);
        Assert.Equal([null, null, null, Potion], assigned.Value.Items);
        Assert.Equal(2, _quick.Count(assigned.Value, QuickSlot.Left, _inventory));
    }

    [Fact]
    public void Assign_SwapsWhenTheItemIsAlreadyInAnotherSlot()
    {
        var bar = _quick.Assign(QuickBar.Unarranged, QuickSlot.Up, Potion, _inventory).Value;
        bar = _quick.Assign(bar, QuickSlot.Right, Elixir, _inventory).Value;

        var swapped = _quick.Assign(bar, QuickSlot.Right, Potion, _inventory);

        Assert.Equal([Elixir, Potion, null, null], swapped.Value.Items);
    }

    [Fact]
    public void Assign_RefusesWhatIsNotAConsumable()
    {
        var refused = _quick.Assign(QuickBar.Unarranged, QuickSlot.Up, Sword, _inventory);

        Assert.Equal(InventoryErrorCodes.NotQuickItem, Assert.Single(refused.Errors).Code);
        Assert.False(_quick.CanHold(Ore));
        Assert.True(_quick.CanHold(Potion));
    }

    [Fact]
    public void AnArrangedSlot_KeepsItsItemWhenItRunsOut()
    {
        _rules.Add(_inventory, Potion, 1);
        var bar = _quick.Assign(QuickBar.Unarranged, QuickSlot.Down, Potion, _inventory).Value;

        Assert.True(_quick.Use(bar, QuickSlot.Down, _player, _inventory).IsSuccess);

        Assert.Equal(Potion, _quick.Shown(bar, _inventory)[QuickSlot.Down]);
        Assert.Equal(0, _quick.Count(bar, QuickSlot.Down, _inventory));
        Assert.False(_quick.CanUse(bar, QuickSlot.Down, _player, _inventory));
    }

    [Fact]
    public void Clear_EmptiesASlotOfTheBarAsShown()
    {
        _rules.Add(_inventory, Elixir, 1);
        _rules.Add(_inventory, Potion, 2);

        var cleared = _quick.Clear(QuickBar.Unarranged, QuickSlot.Up, _inventory);

        Assert.True(cleared.Arranged);
        Assert.Equal([null, Potion, null, null], cleared.Items);
    }

    [Fact]
    public void Use_ConsumesExactlyTheItemOfTheSlot()
    {
        _rules.Add(_inventory, Potion, 2);
        _rules.Add(_inventory, Elixir, 1);
        var bar = _quick.Assign(QuickBar.Unarranged, QuickSlot.Right, Elixir, _inventory).Value;

        var used = _quick.Use(bar, QuickSlot.Right, _player, _inventory);

        Assert.True(used.IsSuccess);
        Assert.Equal(Elixir, used.Value);
        Assert.Equal(110 - 90 + 60, _player.Health.Current);
        Assert.Equal(0, _quick.Count(bar, QuickSlot.Right, _inventory));
        Assert.Equal(2, _inventory.Slots[0]!.Quantity);
    }

    [Fact]
    public void Use_OfAnEmptySlotDoesNothing()
    {
        _rules.Add(_inventory, Potion, 2);
        var bar = _quick.Clear(QuickBar.Unarranged, QuickSlot.Up, _inventory);

        var used = _quick.Use(bar, QuickSlot.Up, _player, _inventory);

        Assert.Equal(CombatErrorCodes.QuickSlotEmpty, Assert.Single(used.Errors).Code);
        Assert.Equal(110 - 90, _player.Health.Current);
        Assert.Equal(2, _inventory.Slots[0]!.Quantity);
    }

    [Fact]
    public void Use_AtFullHealthConsumesNothing()
    {
        _rules.Add(_inventory, Potion, 2);
        _player.Health.Restore(1000);

        var used = _quick.Use(QuickBar.Unarranged, QuickSlot.Up, _player, _inventory);

        Assert.Equal(CombatErrorCodes.HealthFull, Assert.Single(used.Errors).Code);
        Assert.Equal(2, _quick.Count(QuickBar.Unarranged, QuickSlot.Up, _inventory));
    }

    [Fact]
    public void TwoBarsWithTheSameItems_AreEqual()
    {
        var a = _quick.Assign(QuickBar.Unarranged, QuickSlot.Up, Potion, _inventory).Value;
        var b = QuickBar.Of([Potion, null, null, null]);

        Assert.Equal(a, b);
        Assert.NotEqual(QuickBar.Unarranged, QuickBar.Of([null, null, null, null]));
        Assert.Throws<ArgumentException>(() => QuickBar.Of([Potion]));
    }

    // SNZ-28 con SNZ-220: una pozione con effetti va nel rombo e si beve anche a vita piena, senza toccare le altre pozioni.
    [Fact]
    public void APotionWithEffects_GoesInTheBarAndIsDrunkAtFullHealth()
    {
        _rules.Add(_inventory, Potion, 2);
        _rules.Add(_inventory, Vigor, 1);
        _player.Health.Restore(1000);
        var bar = _quick.Assign(QuickBar.Unarranged, QuickSlot.Down, Vigor, _inventory).Value;

        Assert.True(_quick.CanUse(bar, QuickSlot.Down, _player, _inventory));
        var used = _quick.Use(bar, QuickSlot.Down, _player, _inventory);

        Assert.Equal(Vigor, used.Value);
        Assert.Equal(0, _quick.Count(bar, QuickSlot.Down, _inventory));
        Assert.Equal(2, _inventory.Slots[0]!.Quantity);
    }
}
