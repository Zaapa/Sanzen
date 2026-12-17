using Sanzen.Core.Rules.Inventory;
using static Sanzen.Core.Tests.Rules.Inventory.InventoryTestContent;

namespace Sanzen.Core.Tests.Rules.Inventory;

// SNZ-240: ciò che porta un corpo (una lista) si guarda in una griglia come quella dello zaino, sempre la stessa dalla stessa lista.
public class ContainerGridTests
{
    private static ItemPile Pile(int number, Sanzen.Core.Data.Ids.ItemId item, int quantity = 1) => new(Id(number), item, quantity);

    [Fact]
    public void EachPileGoesInTheFirstPlaceWhereItFits_InTheOrderOfTheList_WithTheRowsItNeeds()
    {
        var laid = ContainerGrid.Lay([Pile(1, Plate), Pile(2, Ore, 7), Pile(3, Spear), Pile(4, Axe)], SizeOf, width: 4, minHeight: 1);

        Assert.Equal((4, 3), (laid.Grid.Width, laid.Grid.Height));
        Assert.Equal(
            [(0, 0, 1), (2, 0, 2), (3, 0, 3), (0, 2, 4)],
            laid.Grid.Placed.Select(placed => (placed.X, placed.Y, int.Parse(placed.Pile.ItemInstanceId.ToString()[^12..], System.Globalization.CultureInfo.InvariantCulture))));
        Assert.Equal(7, laid.Grid.Placed[1].Pile.Quantity);
    }

    [Fact]
    public void AGridHasAtLeastTheRowsAsked_AndAnEmptyListLeavesItEmpty()
    {
        var one = ContainerGrid.Lay([Pile(1, Ore)], SizeOf, width: 4, minHeight: 3);
        var none = ContainerGrid.Lay([], SizeOf, width: 4, minHeight: 2);

        Assert.Equal((4, 3, 1), (one.Grid.Width, one.Grid.Height, one.Grid.Placed.Count));
        Assert.Equal((4, 2, 0), (none.Grid.Width, none.Grid.Height, none.Grid.Placed.Count));
    }

    [Fact]
    public void ATakeAsksForThePileByItsNumberInTheList()
    {
        var laid = ContainerGrid.Lay([Pile(1, Plate), Pile(2, Ore), Pile(3, Axe)], SizeOf, width: 4, minHeight: 1);

        Assert.Equal([0, 1, 2], laid.Grid.Placed.Select(placed => laid.SourceOf(laid.Grid.SlotAt(placed.X, placed.Y))));
        Assert.Equal((0, 2, 6), (laid.SlotOf(0), laid.SlotOf(1), laid.SlotOf(2)));
        Assert.Null(laid.SourceOf(1));
        Assert.Null(laid.SlotOf(3));
    }

    [Fact]
    public void AnObjectWiderThanTheGrid_WidensIt()
    {
        var laid = ContainerGrid.Lay([Pile(1, Plate)], SizeOf, width: 1, minHeight: 1);

        Assert.Equal((2, 2, 1), (laid.Grid.Width, laid.Grid.Height, laid.Grid.Placed.Count));
    }
}
