using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Rules.Death;
using Sanzen.Core.Rules.Inventory;
using static Sanzen.Core.Tests.Rules.Inventory.InventoryTestContent;

namespace Sanzen.Core.Tests.Rules.Death;

// SNZ-42, D-22: alla morte tutto ciò che si ha addosso passa al corpo.
public class BelongingsTests
{
    [Fact]
    public void Strip_TakesTheInventoryAndWhatIsWorn_AndLeavesTheSlotsEmpty()
    {
        var potions = new ItemPile(Guid.NewGuid(), Potion, 3);
        var ore = new ItemPile(Guid.NewGuid(), Ore, 7);
        var sword = new ItemPile(Guid.NewGuid(), Sword, 1);
        var armor = new ItemPile(Guid.NewGuid(), Armor, 1);
        var inventory = new CharacterInventory(4, 1, _ => Sanzen.Core.Common.CellSize.One, [null, potions, null, ore]);
        var equipment = new CharacterEquipment(sword, armor);

        var taken = Belongings.Strip(inventory, equipment);

        Assert.Equal([potions, ore, armor, sword], taken);
        Assert.Equal(4, inventory.Slots.Count);
        Assert.All(inventory.Slots, Assert.Null);
        Assert.Null(equipment.Weapon);
        Assert.Null(equipment[EquipmentSlot.Chest]);
        Assert.Empty(Belongings.Strip(inventory, equipment));
    }
}
