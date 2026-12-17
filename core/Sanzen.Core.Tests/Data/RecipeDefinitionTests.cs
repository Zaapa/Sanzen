using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Definitions.Effects;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Data.Validation;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Data;

// SNZ-27 (T-027): le ricette sono voci di ricette.json (structureId, ingredienti, prodotto, job), coi riferimenti controllati
// all'avvio; la Fucina ha un'arma per classe e due armature, migliori di quelle che si comprano.
public class RecipeDefinitionTests
{
    private static readonly StructureId Forge = new("forge");

    [Fact]
    public void RealData_TheForgeHasAWeaponForEveryClassAndTwoArmors_AllForTheBlacksmith()
    {
        var content = RealContent();
        var forge = content.Recipes.All.Where(recipe => recipe.StructureId == Forge).ToList();

        Assert.True(forge.Count >= 4, $"la Fucina ha {forge.Count} ricette");
        Assert.All(forge, recipe => Assert.Equal(new JobId("blacksmith"), recipe.Job));
        var products = forge.Select(recipe => content.Items.Get(recipe.Product.ItemId)).ToList();
        foreach (var characterClass in content.Classes.All)
        {
            Assert.Contains(products, item => item.Kind == ItemKind.Weapon && item.ClassTags.Any(characterClass.Tags.Contains));
        }

        Assert.True(products.Count(item => item.Kind == ItemKind.Armor) >= 2, "la Fucina ha meno di due armature");
    }

    [Fact]
    public void RealData_EveryForgeProductIsBetterThanTheItemsThatAreNotCrafted()
    {
        // Il catalogo del fabbro della città arriva con la sua card: fino ad allora si confronta con ogni oggetto dello stesso tipo e dello
        // stesso posto (SNZ-209: l'elmo con gli elmi), per la stessa classe, che nessuna ricetta produce.
        var content = RealContent();
        var crafted = content.Recipes.All.Select(recipe => recipe.Product.ItemId).ToHashSet();
        var bought = content.Items.All.Where(item => item.IsEquipment && !crafted.Contains(item.Id)).ToList();
        foreach (var product in content.Recipes.All.Where(recipe => recipe.StructureId == Forge).Select(recipe => content.Items.Get(recipe.Product.ItemId)))
        {
            foreach (var plain in bought.Where(item => item.Kind == product.Kind && item.Slot == product.Slot && SameWearers(item, product)))
            {
                Assert.True(Value(product) > Value(plain), $"{product.Id.Value} ({Value(product)}) non supera {plain.Id.Value} ({Value(plain)})");
            }
        }
    }

    [Fact]
    public void RealData_TheLaboratoryBrewsAStrongerHealingPotionAndOneWithAnotherEffect_AllForTheAlchemist()
    {
        // SNZ-28: il Laboratorio sono soli dati; la cura supera la pozione della città, l'altra usa un effetto registrato (modifier a tempo).
        var content = RealContent();
        var laboratory = content.Recipes.All.Where(recipe => recipe.StructureId == new StructureId("laboratory")).ToList();
        var products = laboratory.Select(recipe => content.Items.Get(recipe.Product.ItemId)).ToList();
        var town = content.Items.Get(new ItemId("healing_potion"));

        Assert.True(laboratory.Count >= 2, $"il Laboratorio ha {laboratory.Count} ricette");
        Assert.All(laboratory, recipe => Assert.Equal(new JobId("alchemist"), recipe.Job));
        Assert.All(products, item => Assert.Equal(ItemKind.Potion, item.Kind));
        Assert.Contains(products, item => item.Heal > town.Heal);
        Assert.Contains(products, item => item.Effects.OfType<ModifierEffectDef>().Any(effect => effect.DurationSeconds > 0));
        Assert.All(laboratory.SelectMany(recipe => recipe.Ingredients), ingredient => Assert.NotEqual(ItemKind.Potion, content.Items.Get(ingredient.ItemId).Kind));
    }

    [Fact]
    public void ARecipeNamesExistingStructuresJobsAndItems_WithQuantitiesFromOne()
    {
        using var data = new TestDataDirectory().WriteEmptyFiles(ContentCatalog.Standard)
            .Write("oggetti.json", """{ "entries": [ { "id": "test_ore", "kind": "resource", "maxStack": 10 } ] }""")
            .Write("job.json", """{ "entries": [ { "id": "test_smith" } ] }""")
            .Write("strutture.json", """{ "entries": [ { "id": "test_forge", "job": "test_smith", "cost": [ { "itemId": "test_ore", "quantity": 1 } ], "visual": "test_forge", "categories": [ "test_tools" ] } ] }""")
            .Write("ricette.json", """
                { "entries": [
                  { "id": "test_bad", "structureId": "test_nowhere", "job": "test_nobody", "category": "test_tools",
                    "ingredients": [ { "itemId": "test_ore", "quantity": 0 }, { "itemId": "test_ore", "quantity": 1 } ],
                    "product": { "itemId": "test_gold", "quantity": 1 } },
                  { "id": "test_empty", "structureId": "test_forge", "job": "test_smith", "category": "test_tools", "ingredients": [],
                    "product": { "itemId": "test_ore", "quantity": 0 } }
                ] }
                """);

        var result = ContentLoader.Load(data.Source);

        var errors = result.Errors.OfType<ContentError>().Select(error => $"{error.EntryId} {error.Field} {error.Code}").ToList();
        Assert.Equal(
            [
                "test_bad structureId unknown_reference",
                "test_bad job unknown_reference",
                "test_bad ingredients[0].quantity out_of_range",
                "test_bad ingredients[1].itemId invalid_value",
                "test_bad product.itemId unknown_reference",
                "test_empty ingredients invalid_value",
                "test_empty product.quantity out_of_range",
            ],
            errors);
    }

    [Fact]
    public void ARecipeWithoutItsFieldsIsAnErrorThatNamesThem()
    {
        using var data = new TestDataDirectory().WriteEmptyFiles(ContentCatalog.Standard)
            .Write("ricette.json", """{ "entries": [ { "id": "test_bare" } ] }""");

        var result = ContentLoader.Load(data.Source);

        var fields = result.Errors.OfType<ContentError>().Where(error => error.Code == ContentErrorCodes.MissingField).Select(error => error.Field).ToList();
        Assert.Equal(["structureId", "job", "category", "ingredients", "product"], fields);
    }

    [Fact]
    public void ARecipeCategoryIsOneOfItsStructure_AndAStructureNamesEachCategoryOnce()
    {
        // SNZ-253: le schede della lavorazione sono le categorie della struttura, nel suo ordine; ogni ricetta sta in una di quelle.
        using var data = new TestDataDirectory().WriteEmptyFiles(ContentCatalog.Standard)
            .Write("oggetti.json", """{ "entries": [ { "id": "test_ore", "kind": "resource", "maxStack": 10 } ] }""")
            .Write("job.json", """{ "entries": [ { "id": "test_smith" } ] }""")
            .Write("strutture.json", """
                { "entries": [
                  { "id": "test_forge", "job": "test_smith", "cost": [ { "itemId": "test_ore", "quantity": 1 } ], "visual": "test_forge",
                    "categories": [ "test_tools", "Not An Id", "test_tools" ] }
                ] }
                """)
            .Write("ricette.json", """
                { "entries": [
                  { "id": "test_good", "structureId": "test_forge", "job": "test_smith", "category": "test_tools",
                    "ingredients": [ { "itemId": "test_ore", "quantity": 1 } ], "product": { "itemId": "test_ore", "quantity": 1 } },
                  { "id": "test_lost", "structureId": "test_forge", "job": "test_smith", "category": "test_potions",
                    "ingredients": [ { "itemId": "test_ore", "quantity": 1 } ], "product": { "itemId": "test_ore", "quantity": 1 } }
                ] }
                """);

        var result = ContentLoader.Load(data.Source);

        var errors = result.Errors.OfType<ContentError>().Where(error => error.Field.StartsWith("categor", StringComparison.Ordinal))
            .Select(error => $"{error.EntryId} {error.Field} {error.Code}").ToList();
        Assert.Equal(["test_forge categories[1] invalid_value", "test_forge categories[2] invalid_value", "test_lost category invalid_value"], errors);
    }

    [Fact]
    public void RealData_EveryStructureWithRecipesHasCategories_AndEveryCategoryHasARecipe()
    {
        // SNZ-253: nessuna scheda vuota; la Fucina separa le armi dalle armature.
        var content = RealContent();
        foreach (var structure in content.Structures.All.Where(structure => content.Recipes.All.Any(recipe => recipe.StructureId == structure.Id)))
        {
            Assert.NotEmpty(structure.Categories);
            foreach (var category in structure.Categories)
            {
                Assert.True(content.Recipes.All.Any(recipe => recipe.StructureId == structure.Id && recipe.Category == category), $"{structure.Id.Value}: la scheda {category} è vuota");
            }
        }

        foreach (var recipe in content.Recipes.All.Where(recipe => recipe.StructureId == Forge))
        {
            var kind = content.Items.Get(recipe.Product.ItemId).Kind;
            Assert.Equal(kind == ItemKind.Weapon ? "weapons" : "armor", recipe.Category);
        }
    }

    [Fact]
    public void RealData_EveryStructureWithRecipesHasAStoreWhereEachProductFits()
    {
        // SNZ-216: il prodotto va nel deposito della struttura, mai a terra.
        var content = RealContent();
        foreach (var recipe in content.Recipes.All)
        {
            var store = content.Structures.Get(recipe.StructureId).Store;
            Assert.True(store is not null, $"{recipe.StructureId.Value} non ha il deposito");
            var size = content.Items.Get(recipe.Product.ItemId).Size;
            Assert.True(size.Width <= store.Width && size.Height <= store.Height, $"{recipe.Product.ItemId.Value} non entra nel deposito di {recipe.StructureId.Value}");
        }
    }

    [Fact]
    public void AStoreHasAtLeastOneColumnAndOneRow()
    {
        using var data = new TestDataDirectory().WriteEmptyFiles(ContentCatalog.Standard)
            .Write("oggetti.json", """{ "entries": [ { "id": "test_ore", "kind": "resource", "maxStack": 10 } ] }""")
            .Write("job.json", """{ "entries": [ { "id": "test_smith" } ] }""")
            .Write("strutture.json", """
                { "entries": [
                  { "id": "test_flat", "job": "test_smith", "cost": [ { "itemId": "test_ore", "quantity": 1 } ], "visual": "test_flat", "store": { "width": 0, "height": 2 } },
                  { "id": "test_thin", "job": "test_smith", "cost": [ { "itemId": "test_ore", "quantity": 1 } ], "visual": "test_thin", "store": { "width": 2, "height": -1 } }
                ] }
                """);

        var result = ContentLoader.Load(data.Source);

        var errors = result.Errors.OfType<ContentError>().Where(error => error.Field.StartsWith("store", StringComparison.Ordinal))
            .Select(error => $"{error.EntryId} {error.Field} {error.Code}").ToList();
        Assert.Equal(["test_flat store.width out_of_range", "test_thin store.height out_of_range"], errors);
    }

    private static ContentDb RealContent()
    {
        var result = ContentLoader.Load(new DirectoryContentSource(RepositoryPaths.GameData));
        Assert.True(result.IsSuccess, string.Join("\n", result.Errors));
        return result.Value;
    }

    private static int Value(ItemDef item) => item.Kind == ItemKind.Weapon ? item.Damage : item.DamageReduction;

    private static bool SameWearers(ItemDef one, ItemDef other) =>
        one.ClassTags.Count == 0 || other.ClassTags.Count == 0 || one.ClassTags.Any(other.ClassTags.Contains);
}
