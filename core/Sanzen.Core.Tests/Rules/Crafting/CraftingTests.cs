using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Events;
using Sanzen.Core.Rules.Crafting;
using Sanzen.Core.Rules.Inventory;
using Sanzen.Core.Tests.Rules.Inventory;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Rules.Crafting;

// SNZ-27 (T-027), ARCHITETTURA §11.3: la lavorazione di una ricetta lavora su IItemContainer, non sul personaggio. Il job
// richiesto è quello scritto nella ricetta (E-1): nessun ramo sul job.
public class CraftingTests
{
    private static readonly ItemId Ore = new("test_ore");
    private static readonly ItemId Coal = new("test_coal");
    private static readonly ItemId Blade = new("test_blade");
    private static readonly ItemId Nail = new("test_nail");
    private static readonly RecipeId BladeRecipe = new("test_blade");
    private static readonly RecipeId NailRecipe = new("test_nails");
    private static readonly StructureId Forge = new("test_forge");
    private static readonly StructureId Lab = new("test_lab");
    private static readonly JobId Smith = new("test_smith");
    private static readonly JobId Brewer = new("test_brewer");

    private static readonly ContentDb Content = Load();

    [Fact]
    public void ARecipeCraftedFromAChestConsumesTheMaterialsAndDeliversTheProductToTheChest()
    {
        // Il contenitore non è un inventario: il baule di prova, con posti suoi.
        var chest = new TestChest(6);
        var rules = NewRules();
        rules.Add(chest, Ore, 7);
        rules.Add(chest, Coal, 2);
        var published = new List<IDomainEvent>();
        var crafting = new CraftingRules(Content.Recipes, rules, NewIds(100), published.Add);

        var crafted = crafting.Craft(BladeRecipe, Smith, chest, chest);

        Assert.True(crafted.IsSuccess, string.Join("; ", crafted.Errors));
        Assert.Equal(["test_ore×2", "test_coal×1", "test_blade×1", "-", "-", "-"], Describe(chest));
        Assert.Equal(1, crafted.Value.Delivered.Quantity);
        var made = Assert.IsType<ItemCrafted>(Assert.Single(published));
        Assert.Equal(new ItemCrafted(BladeRecipe, Forge, Blade, 1), made);
    }

    [Fact]
    public void TheMaterialsAreTakenInReadingOrderAndTheTakenPilesAreTold()
    {
        var chest = new TestChest(4);
        chest.Set(0, new ItemPile(InventoryTestContent.Id(1), Ore, 3));
        chest.Set(1, new ItemPile(InventoryTestContent.Id(2), Coal, 1));
        chest.Set(2, new ItemPile(InventoryTestContent.Id(3), Ore, 4));
        var crafting = NewCrafting(out _);

        var crafted = crafting.Craft(BladeRecipe, Smith, chest, chest);

        Assert.Equal([(0, "test_ore×3"), (2, "test_ore×2"), (1, "test_coal×1")], [.. crafted.Value.Taken.Select(taken => (taken.Slot, Text(taken.Pile)))]);
        Assert.Equal(["test_blade×1", "-", "test_ore×2", "-"], Describe(chest));
    }

    [Fact]
    public void WithoutEnoughMaterialsNothingChangesAndNothingIsPublished()
    {
        var chest = new TestChest(4);
        var rules = NewRules();
        rules.Add(chest, Ore, 4);
        var crafting = NewCrafting(out var published);

        var crafted = crafting.Craft(BladeRecipe, Smith, chest, chest);

        Assert.Equal(CraftingErrorCodes.MissingMaterials, Assert.Single(crafted.Errors).Code);
        Assert.Equal(["test_ore×4", "-", "-", "-"], Describe(chest));
        Assert.Empty(published);
    }

    [Fact]
    public void TheJobComesFromTheRecipe()
    {
        var chest = new TestChest(4);
        NewRules().Add(chest, Ore, 9);
        NewRules().Add(chest, Coal, 1);
        var crafting = NewCrafting(out var published);

        var crafted = crafting.Craft(BladeRecipe, Brewer, chest, chest);

        Assert.Equal(CraftingErrorCodes.WrongJob, Assert.Single(crafted.Errors).Code);
        Assert.Equal(["test_ore×9", "test_coal×1", "-", "-"], Describe(chest));
        Assert.Empty(published);
        Assert.Equal([Smith], crafting.JobsAt(Forge));
        Assert.True(crafting.CanUse(Forge, Smith));
        Assert.False(crafting.CanUse(Forge, Brewer));
        Assert.True(crafting.CanUse(Lab, Brewer));
    }

    [Fact]
    public void WhenTheWholeProductDoesNotFitNothingChangesAndNothingIsPublished()
    {
        // SNZ-216: mai a terra. Due posti: il minerale libera il primo, ma dei dodici chiodi ne entrerebbero dieci: la lavorazione non parte.
        var chest = new TestChest(2);
        chest.Set(0, new ItemPile(InventoryTestContent.Id(1), Ore, 1));
        chest.Set(1, new ItemPile(InventoryTestContent.Id(2), Blade, 1));
        var crafting = NewCrafting(out var published);

        var crafted = crafting.Craft(NailRecipe, Smith, chest, chest);

        Assert.Equal(CraftingErrorCodes.StoreFull, Assert.Single(crafted.Errors).Code);
        Assert.Equal(["test_ore×1", "test_blade×1"], Describe(chest));
        Assert.Equal(InventoryTestContent.Id(1), chest.Slots[0]!.ItemInstanceId);
        Assert.Empty(published);
    }

    [Fact]
    public void AFullStoreRefusesTheCraftAndTheMaterialsStay()
    {
        var store = new TestChest(1);
        store.Set(0, new ItemPile(InventoryTestContent.Id(1), Blade, 1));
        var inventory = new TestChest(2);
        NewRules().Add(inventory, Ore, 3);
        var crafting = NewCrafting(out var published);

        var crafted = crafting.Craft(NailRecipe, Smith, inventory, store);

        Assert.Equal(CraftingErrorCodes.StoreFull, Assert.Single(crafted.Errors).Code);
        Assert.Equal(["test_ore×3", "-"], Describe(inventory));
        Assert.Equal(["test_blade×1"], Describe(store));
        Assert.Empty(published);
    }

    [Fact]
    public void TheProductGoesToTheStoreOfTheStructureAndTheMaterialsLeaveTheInventory()
    {
        // SNZ-216: il deposito della Fucina è una griglia della misura scritta in strutture.json.
        var stores = new StructureStores(Content.Structures, id => Content.Items.Get(id).Size);
        var store = stores.Of(Forge)!;
        var inventory = new TestChest(4);
        var rules = NewRules();
        rules.Add(inventory, Ore, 6);
        rules.Add(inventory, Coal, 1);
        var crafting = NewCrafting(out var published);

        var crafted = crafting.Craft(BladeRecipe, Smith, inventory, store);

        Assert.True(crafted.IsSuccess, string.Join("; ", crafted.Errors));
        Assert.Equal((3, 2), (store.Width, store.Height));
        Assert.Equal(["test_ore×1", "-", "-", "-"], Describe(inventory));
        var placed = Assert.Single(store.Placed);
        Assert.Equal((0, 0, Blade, 1), (placed.X, placed.Y, placed.Pile.ItemId, placed.Pile.Quantity));
        Assert.Equal(new ItemCrafted(BladeRecipe, Forge, Blade, 1), Assert.Single(published));
    }

    [Fact]
    public void AStructureWithoutAStoreSizeHasNoStore()
    {
        var stores = new StructureStores(Content.Structures, id => Content.Items.Get(id).Size);

        Assert.NotNull(stores.Of(Forge));
        Assert.Same(stores.Of(Forge), stores.Of(Forge));
        Assert.Null(stores.Of(Lab));
        Assert.Null(stores.Of(new StructureId("test_none")));
    }

    [Fact]
    public void AStoreIsReadBackWithItsPilesInTheirPlaces()
    {
        var stores = new StructureStores(Content.Structures, id => Content.Items.Get(id).Size);

        Assert.True(stores.Load(Forge, [new PlacedPile(2, 0, new ItemPile(InventoryTestContent.Id(7), Blade, 1))]));
        Assert.False(stores.Load(Forge, [new PlacedPile(3, 0, new ItemPile(InventoryTestContent.Id(8), Ore, 1))]));
        Assert.False(stores.Load(Lab, []));

        var placed = Assert.Single(stores.Of(Forge)!.Placed);
        Assert.Equal((2, 0, InventoryTestContent.Id(7)), (placed.X, placed.Y, placed.Pile.ItemInstanceId));
        Assert.Equal([Forge], [.. stores.All.Select(entry => entry.Structure)]);
    }

    [Fact]
    public void TakingFromTheStorePutsThePileInTheInventory()
    {
        var store = new TestChest(2);
        store.Set(1, new ItemPile(InventoryTestContent.Id(1), Ore, 4));
        var inventory = new TestChest(2);
        inventory.Set(0, new ItemPile(InventoryTestContent.Id(2), Blade, 1));
        var crafting = NewCrafting(out _);

        var taken = crafting.TakeFromStore(store, 1, Ore, 4, inventory);

        Assert.True(taken.IsSuccess, string.Join("; ", taken.Errors));
        Assert.Equal(new ItemPile(InventoryTestContent.Id(1), Ore, 4), taken.Value);
        Assert.Equal(["-", "-"], Describe(store));
        Assert.Equal(["test_blade×1", "test_ore×4"], Describe(inventory));
    }

    [Fact]
    public void TakingWhatIsNoLongerThereOrIntoAFullInventoryChangesNothing()
    {
        var store = new TestChest(2);
        store.Set(0, new ItemPile(InventoryTestContent.Id(1), Blade, 1));
        var inventory = new TestChest(1);
        inventory.Set(0, new ItemPile(InventoryTestContent.Id(2), Blade, 1));
        var crafting = NewCrafting(out _);

        Assert.Equal(CraftingErrorCodes.StoreChanged, Assert.Single(crafting.TakeFromStore(store, 1, Blade, 1, inventory).Errors).Code);
        Assert.Equal(CraftingErrorCodes.StoreChanged, Assert.Single(crafting.TakeFromStore(store, 0, Ore, 1, inventory).Errors).Code);
        Assert.Equal(CraftingErrorCodes.StoreChanged, Assert.Single(crafting.TakeFromStore(store, 0, Blade, 2, inventory).Errors).Code);
        Assert.Equal(InventoryErrorCodes.InventoryFull, Assert.Single(crafting.TakeFromStore(store, 0, Blade, 1, inventory).Errors).Code);
        Assert.Equal(["test_blade×1", "-"], Describe(store));
        Assert.Equal(["test_blade×1"], Describe(inventory));
    }

    [Fact]
    public void TheRecipesOfAStructureAreInTheOrderOfTheFile()
    {
        var crafting = NewCrafting(out _);

        Assert.Equal([BladeRecipe, NailRecipe], [.. crafting.RecipesAt(Forge).Select(recipe => recipe.Id)]);
        Assert.Empty(crafting.RecipesAt(new StructureId("test_none")));
    }

    [Fact]
    public void ACategoryKeepsOnlyItsRecipes_AndNoCategoryKeepsThemAll()
    {
        // SNZ-253: la scheda di una categoria mostra le sue ricette nell'ordine del file; «Tutto» (nessuna categoria) le mostra tutte.
        var crafting = NewCrafting(out _);

        Assert.Equal([BladeRecipe], [.. crafting.RecipesAt(Forge, "test_weapons").Select(recipe => recipe.Id)]);
        Assert.Equal([NailRecipe], [.. crafting.RecipesAt(Forge, "test_parts").Select(recipe => recipe.Id)]);
        Assert.Equal([BladeRecipe, NailRecipe], [.. crafting.RecipesAt(Forge, null).Select(recipe => recipe.Id)]);
        Assert.Empty(crafting.RecipesAt(Forge, "test_tonics"));
    }

    [Fact]
    public void TheMaterialsInAContainerAreCountedAcrossPiles()
    {
        var chest = new TestChest(4);
        NewRules().Add(chest, Ore, 13);
        var crafting = NewCrafting(out _);

        Assert.Equal(13, crafting.Count(chest, Ore));
        Assert.True(crafting.HasMaterials(Content.Recipes.Get(NailRecipe), chest));
        Assert.False(crafting.HasMaterials(Content.Recipes.Get(BladeRecipe), chest));
    }

    // SNZ-254: la grande cassa del gruppo è una riserva. I materiali si contano fra zaino e cassa, e costruire toglie prima quelli dello
    // zaino, poi dalla cassa ciò che manca; l'esito dice dove, coi posti.
    [Fact]
    public void TheMaterialsOfTheReserveCount_AndAreTakenAfterThoseOfTheInventory()
    {
        var inventory = new TestChest(3);
        var reserve = new TestChest(3);
        var store = new TestChest(2);
        var rules = NewRules();
        rules.Add(inventory, Ore, 2);
        rules.Add(reserve, Ore, 4);
        rules.Add(reserve, Coal, 1);
        var crafting = NewCrafting(out var published);
        var blade = Content.Recipes.Get(BladeRecipe);

        Assert.Equal((2, 6), (crafting.Count(inventory, Ore), crafting.Count(inventory, reserve, Ore)));
        Assert.False(crafting.HasMaterials(blade, inventory));
        Assert.True(crafting.HasMaterials(blade, inventory, reserve));

        var crafted = crafting.Craft(BladeRecipe, Smith, inventory, store, reserve);

        Assert.True(crafted.IsSuccess, string.Join("; ", crafted.Errors));
        Assert.Equal(["-", "-", "-"], Describe(inventory));
        Assert.Equal(["test_ore×1", "-", "-"], Describe(reserve));
        Assert.Equal(["test_blade×1", "-"], Describe(store));
        Assert.Equal([(0, "test_ore×2")], crafted.Value.Taken.Select(taken => (taken.Slot, Text(taken.Pile))));
        Assert.Equal([(0, "test_ore×3"), (1, "test_coal×1")], crafted.Value.FromReserve.Select(taken => (taken.Slot, Text(taken.Pile))));
        Assert.Single(published);
    }

    [Fact]
    public void WithTheReserve_AFullStoreStillRefuses_AndNothingLeavesEither()
    {
        var inventory = new TestChest(2);
        var reserve = new TestChest(2);
        var store = new TestChest(1);
        store.Set(0, new ItemPile(InventoryTestContent.Id(1), Blade, 1));
        var rules = NewRules();
        rules.Add(inventory, Ore, 1);
        rules.Add(reserve, Ore, 5);
        rules.Add(reserve, Coal, 1);

        var crafted = NewCrafting(out var published).Craft(BladeRecipe, Smith, inventory, store, reserve);

        Assert.Equal(CraftingErrorCodes.StoreFull, Assert.Single(crafted.Errors).Code);
        Assert.Equal(["test_ore×1", "-"], Describe(inventory));
        Assert.Equal(["test_ore×5", "test_coal×1"], Describe(reserve));
        Assert.Empty(published);
    }

    [Fact]
    public void WithoutEnoughEvenInTheReserve_NothingIsCrafted()
    {
        var inventory = new TestChest(2);
        var reserve = new TestChest(2);
        var rules = NewRules();
        rules.Add(inventory, Ore, 2);
        rules.Add(reserve, Ore, 2);

        var crafted = NewCrafting(out _).Craft(BladeRecipe, Smith, inventory, new TestChest(2), reserve);

        Assert.Equal(CraftingErrorCodes.MissingMaterials, Assert.Single(crafted.Errors).Code);
        Assert.Equal(["test_ore×2", "-"], Describe(reserve));
    }

    [Fact]
    public void AnUnknownRecipeIsRefused()
    {
        var crafted = NewCrafting(out _).Craft(new RecipeId("test_missing"), Smith, new TestChest(1), new TestChest(1));

        Assert.Equal(CraftingErrorCodes.UnknownRecipe, Assert.Single(crafted.Errors).Code);
    }

    private static CraftingRules NewCrafting(out List<IDomainEvent> published)
    {
        var events = new List<IDomainEvent>();
        published = events;
        return new CraftingRules(Content.Recipes, NewRules(), NewIds(100), events.Add);
    }

    private static ItemRules NewRules() => new(Content.Items, InventoryTestContent.Parameters, NewIds(50));

    private static Func<Guid> NewIds(int from)
    {
        var next = from;
        return () => InventoryTestContent.Id(++next);
    }

    private static string Text(ItemPile pile) => $"{pile.ItemId.Value}×{pile.Quantity}";

    private static List<string> Describe(IItemContainer container) => [.. container.Slots.Select(pile => pile is null ? "-" : Text(pile))];

    private static ContentDb Load()
    {
        using var data = new TestDataDirectory().WriteEmptyFiles(ContentCatalog.Standard)
            .Write("oggetti.json", """
                { "entries": [
                  { "id": "test_ore", "kind": "resource", "maxStack": 10 },
                  { "id": "test_coal", "kind": "resource", "maxStack": 10 },
                  { "id": "test_blade", "kind": "weapon", "slot": "weapon", "damage": 6 },
                  { "id": "test_nail", "kind": "product", "maxStack": 10 },
                  { "id": "test_tonic", "kind": "potion", "maxStack": 10, "heal": 5 }
                ] }
                """)
            .Write("job.json", """{ "entries": [ { "id": "test_smith" }, { "id": "test_brewer" } ] }""")
            .Write("strutture.json", """
                { "entries": [
                  { "id": "test_forge", "job": "test_smith", "cost": [ { "itemId": "test_ore", "quantity": 1 } ], "visual": "test_forge", "store": { "width": 3, "height": 2 },
                    "categories": [ "test_weapons", "test_parts" ] },
                  { "id": "test_lab", "job": "test_brewer", "cost": [ { "itemId": "test_ore", "quantity": 1 } ], "visual": "test_lab", "categories": [ "test_tonics" ] }
                ] }
                """)
            .Write("ricette.json", """
                { "entries": [
                  { "id": "test_blade", "structureId": "test_forge", "job": "test_smith", "category": "test_weapons",
                    "ingredients": [ { "itemId": "test_ore", "quantity": 5 }, { "itemId": "test_coal", "quantity": 1 } ],
                    "product": { "itemId": "test_blade", "quantity": 1 } },
                  { "id": "test_tonic", "structureId": "test_lab", "job": "test_brewer", "category": "test_tonics",
                    "ingredients": [ { "itemId": "test_ore", "quantity": 1 } ],
                    "product": { "itemId": "test_tonic", "quantity": 1 } },
                  { "id": "test_nails", "structureId": "test_forge", "job": "test_smith", "category": "test_parts",
                    "ingredients": [ { "itemId": "test_ore", "quantity": 1 } ],
                    "product": { "itemId": "test_nail", "quantity": 12 } }
                ] }
                """);
        var result = ContentLoader.Load(data.Source);
        Assert.True(result.IsSuccess, string.Join("\n", result.Errors));
        return result.Value;
    }
}
