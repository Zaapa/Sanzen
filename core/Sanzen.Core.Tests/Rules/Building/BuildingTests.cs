using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Rules.Building;
using Sanzen.Core.Rules.Inventory;
using Sanzen.Core.Tests.Rules.Inventory;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Rules.Building;

// SNZ-26 (T-026, RF-51): sui lotti del campo base si costruiscono le strutture di strutture.json, nell'ordine del file, pagando con gli
// oggetti di chi costruisce (le monete sono un oggetto come gli altri); ognuna una volta sola, e senza abbastanza non cambia niente.
public class BuildingTests
{
    private static readonly ItemId Coin = new("test_coin");
    private static readonly ItemId Ore = new("test_ore");
    private static readonly ItemId Herb = new("test_herb");
    private static readonly StructureId Forge = new("test_forge");
    private static readonly StructureId Lab = new("test_lab");
    private static readonly StructureId Kiln = new("test_kiln");
    private static readonly string[] Plots = ["18_38", "18_58", "58_38"];

    private static readonly ContentDb Content = Load(withKiln: false);

    [Fact]
    public void WithEnoughCoinsAndMaterials_TheStructureIsOnThePlot_AndTheCostIsTakenFromWhoBuilds()
    {
        var inventory = new TestChest(4);
        var rules = NewRules();
        rules.Add(inventory, Coin, 75);
        rules.Add(inventory, Ore, 9);
        var built = new BuiltStructures();

        var result = NewBuilding().Build(Forge, "18_38", Plots, inventory, built);

        Assert.True(result.IsSuccess, string.Join("; ", result.Errors));
        Assert.Equal(["test_coin×15", "test_ore×1", "-", "-"], Describe(inventory));
        Assert.Equal([new BuiltStructure("18_38", Forge)], built.All);
        Assert.Equal(new BuiltStructure("18_38", Forge), result.Value.Built);
        Assert.Equal([(0, "test_coin×60"), (1, "test_ore×8")], [.. result.Value.Paid.Select(paid => (paid.Slot, Text(paid.Pile)))]);
    }

    [Fact]
    public void TheCostIsTakenInReadingOrder_FromEveryPile()
    {
        var inventory = new TestChest(4);
        inventory.Set(0, new ItemPile(InventoryTestContent.Id(1), Ore, 5));
        inventory.Set(1, new ItemPile(InventoryTestContent.Id(2), Coin, 60));
        inventory.Set(2, new ItemPile(InventoryTestContent.Id(3), Ore, 5));

        var result = NewBuilding().Build(Forge, "18_38", Plots, inventory, new BuiltStructures());

        Assert.Equal([(1, "test_coin×60"), (0, "test_ore×5"), (2, "test_ore×3")], [.. result.Value.Paid.Select(paid => (paid.Slot, Text(paid.Pile)))]);
        Assert.Equal(["-", "-", "test_ore×2", "-"], Describe(inventory));
    }

    [Fact]
    public void WithoutEnough_WhatIsMissingIsListed_AndNothingIsBuiltNorTaken()
    {
        var inventory = new TestChest(4);
        var rules = NewRules();
        rules.Add(inventory, Coin, 40);
        rules.Add(inventory, Ore, 3);
        var built = new BuiltStructures();
        var building = NewBuilding();

        var missing = building.Missing(Content.Structures.Get(Lab), inventory);
        var result = building.Build(Lab, "18_38", Plots, inventory, built);

        Assert.Equal([new MissingItem(Coin, 10), new MissingItem(Herb, 2)], missing);
        Assert.Equal(BuildingErrorCodes.MissingCost, Assert.Single(result.Errors).Code);
        Assert.Equal(["test_coin×40", "test_ore×3", "-", "-"], Describe(inventory));
        Assert.Empty(built.All);
    }

    [Fact]
    public void EveryStructureIsBuiltOnlyOnce_AndOnceBuiltItIsNoLongerAmongTheChoices()
    {
        var inventory = Rich();
        var built = new BuiltStructures();
        var building = NewBuilding();
        Assert.Equal([Forge, Lab], building.Choices(built).Select(structure => structure.Id));

        Assert.True(building.Build(Forge, "18_38", Plots, inventory, built).IsSuccess);
        var again = building.Build(Forge, "18_58", Plots, inventory, built);

        Assert.Equal(BuildingErrorCodes.AlreadyBuilt, Assert.Single(again.Errors).Code);
        Assert.Equal([Lab], building.Choices(built).Select(structure => structure.Id));
        Assert.Equal([new BuiltStructure("18_38", Forge)], built.All);
    }

    [Fact]
    public void ABuiltPlotIsNoLongerFree_AndAPlotThatIsNotThereIsRefused()
    {
        var inventory = Rich();
        var built = new BuiltStructures();
        var building = NewBuilding();
        building.Build(Forge, "18_38", Plots, inventory, built);
        var before = Describe(inventory);

        Assert.Equal(BuildingErrorCodes.PlotTaken, Assert.Single(building.Build(Lab, "18_38", Plots, inventory, built).Errors).Code);
        Assert.Equal(BuildingErrorCodes.UnknownPlot, Assert.Single(building.Build(Lab, "99_99", Plots, inventory, built).Errors).Code);
        Assert.Equal(BuildingErrorCodes.UnknownStructure, Assert.Single(building.Build(new StructureId("test_tower"), "18_58", Plots, inventory, built).Errors).Code);
        Assert.Equal(before, Describe(inventory));
        Assert.Equal(["18_38"], built.All.Select(one => one.PlotId));
        Assert.False(built.IsFree("18_38"));
        Assert.True(built.IsFree("18_58"));
    }

    [Fact]
    public void ATestStructureAddedToTheFile_IsAmongTheChoices_InTheOrderOfTheFile_WithoutCode()
    {
        var building = new BuildingRules(Load(withKiln: true).Structures, NewRules());

        Assert.Equal([Forge, Kiln, Lab], building.Choices(new BuiltStructures()).Select(structure => structure.Id));
    }

    [Fact]
    public void TheBuiltStructuresAreReplacedAsTheySaid_ByTheSaveOrByTheHost()
    {
        var built = new BuiltStructures();
        built.Replace([new BuiltStructure("58_38", Lab), new BuiltStructure("18_38", Forge)]);

        Assert.Equal([new BuiltStructure("58_38", Lab), new BuiltStructure("18_38", Forge)], built.All);
        Assert.True(built.IsBuilt(Lab));
        Assert.Equal(Forge, built.On("18_38"));
        Assert.Null(built.On("18_58"));
    }

    private static TestChest Rich()
    {
        var inventory = new TestChest(6);
        var rules = NewRules();
        rules.Add(inventory, Coin, 200);
        rules.Add(inventory, Ore, 10);
        rules.Add(inventory, Ore, 10);
        rules.Add(inventory, Herb, 5);
        return inventory;
    }

    private static BuildingRules NewBuilding() => new(Content.Structures, NewRules());

    private static ItemRules NewRules() => new(Content.Items, InventoryTestContent.Parameters, NewIds(50));

    private static Func<Guid> NewIds(int from)
    {
        var next = from;
        return () => InventoryTestContent.Id(++next);
    }

    private static string Text(ItemPile pile) => $"{pile.ItemId.Value}×{pile.Quantity}";

    private static List<string> Describe(IItemContainer container) => [.. container.Slots.Select(pile => pile is null ? "-" : Text(pile))];

    private static ContentDb Load(bool withKiln)
    {
        var kiln = withKiln
            ? """{ "id": "test_kiln", "job": "test_smith", "cost": [ { "itemId": "test_coin", "quantity": 5 } ], "visual": "test_kiln" },"""
            : string.Empty;
        using var data = new TestDataDirectory().WriteEmptyFiles(ContentCatalog.Standard)
            .Write("oggetti.json", """
                { "entries": [
                  { "id": "test_coin", "kind": "resource", "maxStack": 999 },
                  { "id": "test_ore", "kind": "resource", "maxStack": 10 },
                  { "id": "test_herb", "kind": "resource", "maxStack": 10 }
                ] }
                """)
            .Write("job.json", """{ "entries": [ { "id": "test_smith" }, { "id": "test_brewer" } ] }""")
            .Write("strutture.json", $$"""
                { "entries": [
                  { "id": "test_forge", "job": "test_smith", "visual": "test_forge",
                    "cost": [ { "itemId": "test_coin", "quantity": 60 }, { "itemId": "test_ore", "quantity": 8 } ] },
                  {{kiln}}
                  { "id": "test_lab", "job": "test_brewer", "visual": "test_lab",
                    "cost": [ { "itemId": "test_coin", "quantity": 50 }, { "itemId": "test_ore", "quantity": 2 }, { "itemId": "test_herb", "quantity": 2 } ] }
                ] }
                """);
        var result = ContentLoader.Load(data.Source);
        Assert.True(result.IsSuccess, string.Join("\n", result.Errors));
        return result.Value;
    }
}
