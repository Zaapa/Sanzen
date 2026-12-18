using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Rules.Inventory;
using static Sanzen.Core.Tests.Rules.Inventory.InventoryTestContent;

namespace Sanzen.Core.Tests.Rules.Inventory;

// SNZ-216: nella schermata della lavorazione i valori del prodotto si confrontano con ciò che si indossa nel posto dove andrebbe:
// un'arma col danno dell'arma indossata, un'armatura con la difesa dell'armatura; una pozione dice la sua cura, senza confronto.
public class ItemComparisonTests
{
    [Fact]
    public void AWeaponIsComparedWithTheWornWeapon()
    {
        var equipment = new CharacterEquipment(new ItemPile(Id(1), Bow, 1), new ItemPile(Id(2), Plate, 1));

        var compared = ItemComparison.Against(Content.Items.Get(Sword), equipment, Content.Items, Parameters.Grades);

        Assert.Equal([new StatComparison(ComparedStat.Damage, 6, 5)], compared);
        Assert.Equal(1, compared[0].Difference);
    }

    [Fact]
    public void AnArmorIsComparedWithTheWornArmor_AndNothingWornHasNoValue()
    {
        var worn = new CharacterEquipment(null, new ItemPile(Id(2), Plate, 1));

        Assert.Equal([new StatComparison(ComparedStat.Defense, 2, 4)], ItemComparison.Against(Content.Items.Get(Armor), worn, Content.Items, Parameters.Grades));
        Assert.Equal(-2, ItemComparison.Against(Content.Items.Get(Armor), worn, Content.Items, Parameters.Grades)[0].Difference);
        var bare = ItemComparison.Against(Content.Items.Get(Armor), new CharacterEquipment(), Content.Items, Parameters.Grades);
        Assert.Equal([new StatComparison(ComparedStat.Defense, 2, null)], bare);
        Assert.Null(bare[0].Difference);
    }

    // SNZ-209: un pezzo si confronta con quello del suo posto, l'elmo con l'elmo e non col busto.
    [Fact]
    public void APieceIsComparedWithTheOneWornInItsOwnSlot()
    {
        var worn = new CharacterEquipment([(EquipmentSlot.Chest, new ItemPile(Id(2), Plate, 1)), (EquipmentSlot.Head, new ItemPile(Id(3), Helmet, 1))]);

        Assert.Equal([new StatComparison(ComparedStat.Defense, 1, 1)], ItemComparison.Against(Content.Items.Get(Helmet), worn, Content.Items, Parameters.Grades));
        Assert.Equal([new StatComparison(ComparedStat.Defense, 1, null)], ItemComparison.Against(Content.Items.Get(Boots), worn, Content.Items, Parameters.Grades));
    }

    [Fact]
    public void AMaterialHasNothingToCompare()
    {
        Assert.Empty(ItemComparison.Against(Content.Items.Get(Ore), new CharacterEquipment(), Content.Items, Parameters.Grades));
    }
}
