using Sanzen.Core.Rules.Inventory;
using static Sanzen.Core.Tests.Rules.Inventory.InventoryTestContent;

namespace Sanzen.Core.Tests.Rules.Inventory;

// SNZ-81: la schermata prende una pila e la porta col cursore; dove andrebbe e se lì entra lo dicono queste regole, le stesse
// dell'ospite (ItemRules.Arrange). Griglia di 4 colonne e 3 righe: celle 0-3, 4-7, 8-11.
public class GridAimTests
{
    [Fact]
    public void TheAimFollowsTheCursor_KeepingTheCellWhereThePileWasTaken()
    {
        var inventory = Grid(4, 3);
        inventory.Set(0, new ItemPile(Id(1), Plate, 1));

        // Presa dalla sua cella in basso a destra (1, 1): col cursore in (3, 2) l'angolo va in (2, 1).
        var aim = GridAim.Of(inventory, 0, inventory.SlotAt(1, 1), inventory.SlotAt(3, 2));

        Assert.Equal((2, 1), (aim.X, aim.Y));
        Assert.Equal(inventory.SlotAt(2, 1), aim.To);
    }

    [Fact]
    public void AnAimWithTheCornerOutsideTheGrid_HasNoCell()
    {
        var inventory = Grid(4, 3);
        inventory.Set(5, new ItemPile(Id(1), Plate, 1));

        var aim = GridAim.Of(inventory, 5, inventory.SlotAt(2, 2), inventory.SlotAt(0, 0));

        Assert.Equal((-1, -1), (aim.X, aim.Y));
        Assert.Null(aim.To);
        Assert.False(GridAim.Fits(NewRules(), inventory, 5, aim));
    }

    [Fact]
    public void OnAnyCellOfAPileOfTheSameObject_TheAimIsThatPile()
    {
        var inventory = Grid(4, 3);
        inventory.Set(0, new ItemPile(Id(1), Ore, 4));
        inventory.Set(6, new ItemPile(Id(2), Ore, 3));

        var aim = GridAim.Of(inventory, 6, 6, 0);

        Assert.Equal(0, aim.To);
        Assert.True(aim.Joins);
        Assert.True(GridAim.Fits(NewRules(), inventory, 6, aim));
    }

    [Fact]
    public void FitsSaysWhatTheHostWouldDo_WithoutChangingAnything()
    {
        var rules = NewRules();
        var inventory = Grid(4, 3);
        inventory.Set(0, new ItemPile(Id(1), Plate, 1));
        inventory.Set(2, new ItemPile(Id(2), Spear, 1));
        var before = inventory.Placed.ToList();

        // L'armatura sopra la lancia no; tre celle più in basso sì, anche sovrapposta a dove era.
        Assert.False(GridAim.Fits(rules, inventory, 0, GridAim.Of(inventory, 0, 0, 1)));
        Assert.True(GridAim.Fits(rules, inventory, 0, GridAim.Of(inventory, 0, 0, 4)));
        Assert.Equal(before, inventory.Placed);
    }

    [Fact]
    public void AFullPileOfTheSameObjectRefuses_AndPuttingItBackWhereItWasFits()
    {
        var rules = NewRules();
        var inventory = Grid(4, 3);
        inventory.Set(0, new ItemPile(Id(1), Ore, rules.MaxStackOf(Ore)));
        inventory.Set(1, new ItemPile(Id(2), Ore, 2));

        Assert.False(GridAim.Fits(rules, inventory, 1, GridAim.Of(inventory, 1, 1, 0)));

        var back = GridAim.Of(inventory, 1, 1, 1);
        Assert.True(back.Stays);
        Assert.True(GridAim.Fits(rules, inventory, 1, back));
    }
}
