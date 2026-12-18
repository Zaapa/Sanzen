using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Definitions.Effects;
using Sanzen.Core.Rules.Combat;
using Sanzen.Core.Rules.Inventory;
using static Sanzen.Core.Tests.Rules.Combat.CombatTestContent;

namespace Sanzen.Core.Tests.Rules.Combat;

// SNZ-282 (MINIGIOCO_ALCHIMISTA §5.1): il grado di una pozione vale quando si beve. La forza (potionPower ×1/1,2/1,4/1,6) moltiplica la cura
// e il valore degli effetti positivi, per eccesso e almeno 1 in più del grado prima; la durata (potionDuration ×1/1,25/1,5/2) moltiplica i
// secondi dei modificatori a tempo, arrotondata al secondo. Il rombo beve la più forte che si ha di quella pozione (D-2).
public class PotionGradeTests
{
    private readonly CharacterInventory _inventory = new(4, 1, _ => Sanzen.Core.Common.CellSize.One);
    private readonly ItemRules _rules;
    private readonly Potions _potions;
    private readonly Combatant _player = Player(Id(1));

    private static Sanzen.Core.Data.Parameters.ItemGradeParameters Grades => Content.Parameters.Inventory.Grades;

    public PotionGradeTests()
    {
        var next = 100;
        _rules = new ItemRules(Content.Items, Content.Parameters.Inventory, () => Id(++next));
        _potions = new Potions(Content.Items, _rules, NewSimulation().Abilities);
        Damage.Deal(Enemy(Id(2)), _player, 100, _ => { });
    }

    [Theory]
    [InlineData(60, ItemGrade.Common, 60)]
    [InlineData(60, ItemGrade.Good, 72)]
    [InlineData(60, ItemGrade.Fine, 84)]
    [InlineData(60, ItemGrade.Masterwork, 96)]
    [InlineData(30, ItemGrade.Masterwork, 48)]
    [InlineData(4, ItemGrade.Good, 5)]
    [InlineData(4, ItemGrade.Fine, 6)]
    [InlineData(4, ItemGrade.Masterwork, 7)]
    [InlineData(1, ItemGrade.Good, 2)]
    [InlineData(1, ItemGrade.Fine, 3)]
    [InlineData(1, ItemGrade.Masterwork, 4)]
    public void ThePowerOfAGrade_RoundsUpAndAddsAtLeastOneOverTheGradeBefore(int heal, ItemGrade grade, int expected) =>
        Assert.Equal(expected, Grades.PotionHeal(heal, grade));

    [Theory]
    [InlineData(ItemGrade.Common, 4, 30)]
    [InlineData(ItemGrade.Good, 5, 38)]
    [InlineData(ItemGrade.Fine, 6, 45)]
    [InlineData(ItemGrade.Masterwork, 7, 60)]
    public void AModifierOfAGrade_IsStrongerAndLonger(ItemGrade grade, double value, double seconds)
    {
        var modifier = new ModifierEffectDef(StatId.Damage, ModifierKind.Add, 4, 30);

        Assert.Equal(modifier with { Value = value, DurationSeconds = seconds }, Grades.PotionEffect(modifier, grade));
    }

    [Fact]
    public void ANegativeValueIsNotMultiplied_AndAMultiplierIsNotRounded()
    {
        var taking = new ModifierEffectDef(StatId.Damage, ModifierKind.Add, -3, 10);
        var share = new ModifierEffectDef(StatId.MaxHealth, ModifierKind.Multiply, 0.1, 10);

        Assert.Equal(taking with { DurationSeconds = 20 }, Grades.PotionEffect(taking, ItemGrade.Masterwork));
        var stronger = Assert.IsType<ModifierEffectDef>(Grades.PotionEffect(share, ItemGrade.Masterwork));
        Assert.Equal(0.16, stronger.Value, 6);
        Assert.Equal(20, stronger.DurationSeconds);
    }

    [Fact]
    public void Drink_AFinePotionHealsByItsGrade()
    {
        _rules.Add(_inventory, Elixir, 1, ItemGrade.Fine);

        Assert.True(_potions.Drink(_player, _inventory).IsSuccess);

        Assert.Equal(110 - 100 + 84, _player.Health.Current);
    }

    [Fact]
    public void Drink_AMasterworkPotionMakesItsModifierStrongerAndLonger()
    {
        var before = _player.Stats.Rounded(StatId.Damage);
        _rules.Add(_inventory, Vigor, 1, ItemGrade.Masterwork);

        Assert.True(_potions.Drink(_player, _inventory).IsSuccess);

        Assert.Equal(before + 7, _player.Stats.Rounded(StatId.Damage));
        Assert.Equal(60, Assert.Single(_player.Effects.All).RemainingSeconds);
    }

    // D-2: il rombo beve la più forte che si ha di quella pozione, dovunque stia nell'inventario; le altre restano.
    [Fact]
    public void TheQuickBar_DrinksTheStrongestOfThatPotion()
    {
        var quick = new QuickSlots(_potions);
        _rules.Add(_inventory, Elixir, 2);
        _rules.Add(_inventory, Elixir, 1, ItemGrade.Fine);
        _rules.Add(_inventory, Elixir, 1, ItemGrade.Good);

        Assert.Equal(1, _potions.FirstSlot(_inventory, Elixir));
        var used = quick.Use(QuickBar.Unarranged, QuickSlot.Up, _player, _inventory);

        Assert.Equal(Elixir, used.Value);
        Assert.Equal(110 - 100 + 84, _player.Health.Current);
        Assert.Equal(new int?[] { 2, null, 1, null }, _inventory.Slots.Select(pile => pile?.Quantity));
        Assert.Equal(ItemGrade.Good, _inventory.Slots[2]!.Grade);
        Assert.Equal(3, quick.Count(QuickBar.Unarranged, QuickSlot.Up, _inventory));
    }

    [Fact]
    public void TheComparison_SaysTheHealOfTheGrade() =>
        Assert.Equal(
            [new StatComparison(ComparedStat.Heal, 96, null)],
            ItemComparison.Against(Content.Items.Get(Elixir), new CharacterEquipment(), Content.Items, Grades, ItemGrade.Masterwork));
}
