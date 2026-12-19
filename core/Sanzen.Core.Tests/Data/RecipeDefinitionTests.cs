using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Definitions.Effects;
using Sanzen.Core.Data.Definitions.Handwork;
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
        // SNZ-392: il pezzo unico che lascia un boss (lootPick) non si compra, e sta sopra a tutto apposta.
        var unique = content.Species.All.SelectMany(species => species.Stages).SelectMany(stage => stage.LootPick).Select(pick => pick.ItemId).ToHashSet();
        var bought = content.Items.All.Where(item => item.IsEquipment && !crafted.Contains(item.Id) && !unique.Contains(item.Id)).ToList();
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

    // SNZ-274, MINIGIOCO_FABBRO §5.1 e D-4: ogni ricetta della Fucina si lavora a mano, dalla fusione; l'affilatura per la spada, la
    // rivettatura per le armature, l'incordatura per l'arco. Le pozioni del Laboratorio no.
    [Theory]
    [InlineData("forged_sword", 8, SequenceTool.Grindstone, 6, 4)]
    [InlineData("reinforced_bow", 6, SequenceTool.String, 5, 3)]
    [InlineData("iron_breastplate", 12, SequenceTool.Rivets, 6, 4)]
    [InlineData("iron_helmet", 8, SequenceTool.Rivets, 4, 4)]
    public void RealData_EveryForgeRecipeHasItsHandwork_AsInTheProposal(string id, int strikes, SequenceTool tool, int prompts, int phases)
    {
        var handwork = RealContent().Recipes.Get(new RecipeId(id)).Handwork;

        Assert.NotNull(handwork);
        Assert.Equal(phases, handwork.Phases.Count);
        Assert.True(handwork.StartsWithSmelt);
        Assert.Equal(strikes, Assert.Single(handwork.Phases.OfType<HammerPhaseDef>()).Strikes);
        Assert.Equal((tool, prompts), Assert.Single(handwork.Phases.OfType<SequencePhaseDef>()) is var sequence ? (sequence.Tool, sequence.Prompts) : default);
        Assert.IsType<SequencePhaseDef>(handwork.Phases[^1]);
    }

    // SNZ-284: per provare l'interfaccia del Laboratorio le pozioni hanno le tre fasi dell'alchimista (MINIGIOCO_ALCHIMISTA §6.1); i numeri
    // finali li mette il game designer (SNZ-287).
    [Fact]
    public void RealData_TheLaboratoryRecipesGoFromTheMortarToTheCauldronToTheAlembic()
    {
        var content = RealContent();

        Assert.All(content.Recipes.All.Where(recipe => recipe.StructureId != Forge), recipe =>
        {
            Assert.NotNull(recipe.Handwork);
            Assert.Equal(["grind", "brew", "distill"], recipe.Handwork.Phases.Select(phase => phase.TypeName));
            Assert.True(recipe.Handwork.StartsWithSaving && recipe.Handwork.Bottles);
        });
    }

    [Fact]
    public void AHandworkHasOneToSixPhases_WithTheirNumbersInRange_AndTheSmeltOnlyFirst()
    {
        using var data = new TestDataDirectory().WriteEmptyFiles(ContentCatalog.Standard)
            .Write("oggetti.json", """{ "entries": [ { "id": "test_ore", "kind": "resource", "maxStack": 10 } ] }""")
            .Write("job.json", """{ "entries": [ { "id": "test_smith" } ] }""")
            .Write("strutture.json", """{ "entries": [ { "id": "test_forge", "job": "test_smith", "cost": [ { "itemId": "test_ore", "quantity": 1 } ], "visual": "test_forge", "categories": [ "test_tools" ] } ] }""")
            .Write("ricette.json", """
                { "entries": [
                  { "id": "test_good", "structureId": "test_forge", "job": "test_smith", "category": "test_tools",
                    "ingredients": [ { "itemId": "test_ore", "quantity": 1 } ], "product": { "itemId": "test_ore", "quantity": 1 },
                    "handwork": { "phases": [ { "type": "smelt" }, { "type": "hammer", "strikes": 3, "stages": 3 }, { "type": "quench" },
                                              { "type": "sequence", "tool": "string", "prompts": 10 } ] } },
                  { "id": "test_empty", "structureId": "test_forge", "job": "test_smith", "category": "test_tools",
                    "ingredients": [ { "itemId": "test_ore", "quantity": 1 } ], "product": { "itemId": "test_ore", "quantity": 1 },
                    "handwork": { "phases": [] } },
                  { "id": "test_bad", "structureId": "test_forge", "job": "test_smith", "category": "test_tools",
                    "ingredients": [ { "itemId": "test_ore", "quantity": 1 } ], "product": { "itemId": "test_ore", "quantity": 1 },
                    "handwork": { "phases": [ { "type": "hammer", "strikes": 2, "stages": 1 }, { "type": "hammer", "strikes": 8, "stages": 9 },
                                              { "type": "sequence", "tool": "rivets", "prompts": 11 }, { "type": "smelt" } ] } },
                  { "id": "test_long", "structureId": "test_forge", "job": "test_smith", "category": "test_tools",
                    "ingredients": [ { "itemId": "test_ore", "quantity": 1 } ], "product": { "itemId": "test_ore", "quantity": 1 },
                    "handwork": { "phases": [ { "type": "quench" }, { "type": "quench" }, { "type": "quench" }, { "type": "quench" },
                                              { "type": "quench" }, { "type": "quench" }, { "type": "quench" } ] } }
                ] }
                """);

        var result = ContentLoader.Load(data.Source);

        var errors = result.Errors.OfType<ContentError>().Select(error => $"{error.EntryId} {error.Field} {error.Code}").ToList();
        Assert.Equal(
            [
                "test_empty handwork.phases out_of_range",
                "test_bad handwork.phases[0].strikes out_of_range",
                "test_bad handwork.phases[1].stages out_of_range",
                "test_bad handwork.phases[2].prompts out_of_range",
                "test_bad handwork.phases[3].type invalid_value",
                "test_long handwork.phases out_of_range",
            ],
            errors);
    }

    // SNZ-281, MINIGIOCO_ALCHIMISTA §6.2: il mortaio da 6 a 20 battiti e solo primo, il calderone da 1 a 3 stadi, l'alambicco senza numeri.
    [Fact]
    public void TheAlchemistPhases_HaveTheirNumbersInRange_AndTheMortarOnlyFirst()
    {
        using var data = new TestDataDirectory().WriteEmptyFiles(ContentCatalog.Standard)
            .Write("oggetti.json", """{ "entries": [ { "id": "test_herb", "kind": "resource", "maxStack": 10 } ] }""")
            .Write("job.json", """{ "entries": [ { "id": "test_alchemist" } ] }""")
            .Write("strutture.json", """{ "entries": [ { "id": "test_lab", "job": "test_alchemist", "cost": [ { "itemId": "test_herb", "quantity": 1 } ], "visual": "test_lab", "categories": [ "test_potions" ] } ] }""")
            .Write("ricette.json", """
                { "entries": [
                  { "id": "test_good", "structureId": "test_lab", "job": "test_alchemist", "category": "test_potions",
                    "ingredients": [ { "itemId": "test_herb", "quantity": 1 } ], "product": { "itemId": "test_herb", "quantity": 1 },
                    "handwork": { "phases": [ { "type": "grind", "beats": 6 }, { "type": "brew", "heat": [ "low", "medium", "high" ] }, { "type": "distill" } ] } },
                  { "id": "test_bad", "structureId": "test_lab", "job": "test_alchemist", "category": "test_potions",
                    "ingredients": [ { "itemId": "test_herb", "quantity": 1 } ], "product": { "itemId": "test_herb", "quantity": 1 },
                    "handwork": { "phases": [ { "type": "grind", "beats": 21 }, { "type": "brew", "heat": [] },
                                              { "type": "brew", "heat": [ "low", "low", "medium", "high" ] }, { "type": "grind", "beats": 12 } ] } },
                  { "id": "test_short", "structureId": "test_lab", "job": "test_alchemist", "category": "test_potions",
                    "ingredients": [ { "itemId": "test_herb", "quantity": 1 } ], "product": { "itemId": "test_herb", "quantity": 1 },
                    "handwork": { "phases": [ { "type": "grind", "beats": 5 } ] } }
                ] }
                """);

        var result = ContentLoader.Load(data.Source);

        var errors = result.Errors.OfType<ContentError>().Select(error => $"{error.EntryId} {error.Field} {error.Code}").ToList();
        Assert.Equal(
            [
                "test_bad handwork.phases[0].beats out_of_range",
                "test_bad handwork.phases[1].heat out_of_range",
                "test_bad handwork.phases[2].heat out_of_range",
                "test_bad handwork.phases[3].type invalid_value",
                "test_short handwork.phases[0].beats out_of_range",
            ],
            errors);
    }

    [Theory]
    [InlineData("""{ "type": "polish" }""", "handwork.phases[0].type", ContentErrorCodes.InvalidValue)]
    [InlineData("""{ "type": "brew", "heat": [ "boiling" ] }""", "handwork.phases[0].heat[0]", ContentErrorCodes.InvalidValue)]
    [InlineData("""{ "type": "brew" }""", "handwork.phases[0].heat", ContentErrorCodes.MissingField)]
    [InlineData("""{ "type": "grind" }""", "handwork.phases[0].beats", ContentErrorCodes.MissingField)]
    [InlineData("""{ "type": "distill", "beats": 8 }""", "handwork.phases[0].beats", ContentErrorCodes.UnknownField)]
    [InlineData("""{ "type": "hammer", "strikes": 8 }""", "handwork.phases[0].stages", ContentErrorCodes.MissingField)]
    [InlineData("""{ "type": "smelt", "strikes": 8 }""", "handwork.phases[0].strikes", ContentErrorCodes.UnknownField)]
    [InlineData("""{ "type": "sequence", "tool": "chisel", "prompts": 5 }""", "handwork.phases[0].tool", ContentErrorCodes.InvalidValue)]
    public void AHandworkPhaseWithAnUnknownTypeOrFieldIsAnErrorThatNamesIt(string phase, string field, string code)
    {
        using var data = new TestDataDirectory().WriteEmptyFiles(ContentCatalog.Standard)
            .Write("oggetti.json", """{ "entries": [ { "id": "test_ore", "kind": "resource", "maxStack": 10 } ] }""")
            .Write("job.json", """{ "entries": [ { "id": "test_smith" } ] }""")
            .Write("strutture.json", """{ "entries": [ { "id": "test_forge", "job": "test_smith", "cost": [ { "itemId": "test_ore", "quantity": 1 } ], "visual": "test_forge", "categories": [ "test_tools" ] } ] }""")
            .Write("ricette.json", $$"""
                { "entries": [
                  { "id": "test_odd", "structureId": "test_forge", "job": "test_smith", "category": "test_tools",
                    "ingredients": [ { "itemId": "test_ore", "quantity": 1 } ], "product": { "itemId": "test_ore", "quantity": 1 },
                    "handwork": { "phases": [ {{phase}} ] } }
                ] }
                """);

        var result = ContentLoader.Load(data.Source);

        var error = Assert.Single(result.Errors.OfType<ContentError>());
        Assert.Equal(("test_odd", field, code), (error.EntryId, error.Field, error.Code));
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
