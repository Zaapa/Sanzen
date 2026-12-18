using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Definitions.Handwork;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Rules.Crafting;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Rules.Crafting;

// SNZ-377: prima del lavoro a mano la schermata che spiega il minigioco (ogni fase della struttura, una volta, prima quelle della ricetta),
// e durante il lavoro la barra degli step con la qualità fin qui.
public class HandworkTutorialTests
{
    private static readonly ContentDb Content = RealContent();
    private static readonly HandworkRules Rules = new(Content.Parameters.Crafting);

    [Fact]
    public void TheTutorial_ShowsThePhasesOfTheRecipeFirst_ThenThoseOfTheOtherRecipesOfTheStructure_EachOnce()
    {
        var sword = Recipe("forged_sword");
        var phases = HandworkTutorial.PhasesOf(sword, Content.Recipes.All);
        var kinds = phases.Select(HandworkTutorial.KindOf).ToList();

        Assert.Equal(sword.Handwork!.Phases.Select(HandworkTutorial.KindOf).Distinct(), kinds.Take(sword.Handwork.Phases.Select(HandworkTutorial.KindOf).Distinct().Count()));
        Assert.Equal(kinds.Distinct(), kinds);
        Assert.Contains("rivets", kinds);
        Assert.Contains("string", kinds);
        Assert.DoesNotContain("brew", kinds);
        var forge = Content.Recipes.All.Where(recipe => recipe.StructureId == sword.StructureId).SelectMany(recipe => recipe.Handwork?.Phases ?? []).Select(HandworkTutorial.KindOf).ToHashSet();
        Assert.Equal(forge.Order(), kinds.Order());
    }

    [Fact]
    public void AtTheLaboratory_TheTutorialHasTheMortarTheCauldronAndTheAlembic_InOrder()
    {
        var kinds = HandworkTutorial.PhasesOf(Recipe("greater_healing_potion"), Content.Recipes.All).Select(HandworkTutorial.KindOf);

        Assert.Equal(["grind", "brew", "distill"], kinds);
    }

    [Fact]
    public void ARecipeWithoutHandwork_ShowsOnlyThoseOfTheOtherRecipes()
    {
        var plain = new RecipeDef(new RecipeId("plain"), new StructureId("laboratory"), new JobId("alchemist"), "potions", [], new RecipeItem(new ItemId("healing_potion"), 1));

        Assert.Equal(["grind", "brew", "distill"], HandworkTutorial.PhasesOf(plain, Content.Recipes.All).Select(HandworkTutorial.KindOf));
    }

    [Fact]
    public void TheQuality_IsNullBeforeAnyPhase_ThenTheWeightedMeanOfThePhasesDone()
    {
        var handwork = Recipe("forged_sword").Handwork!;
        var (first, second) = (Rules.WeightOf(handwork.Phases[0]), Rules.WeightOf(handwork.Phases[1]));

        Assert.Null(Rules.QualityOf(handwork, []));
        Assert.Equal(80, Rules.QualityOf(handwork, [80]));
        Assert.Equal((int)Math.Round(((first * 100.0) + (second * 40.0)) / (first + second), MidpointRounding.AwayFromZero), Rules.QualityOf(handwork, [100, 40]));
        Assert.Equal(Rules.TotalScore(handwork, [90, 70, 50, 30]), Rules.QualityOf(handwork, [90, 70, 50, 30]));
        Assert.Equal(100, Rules.QualityOf(handwork, [140]));
        Assert.Throws<ArgumentException>(() => Rules.QualityOf(handwork, [1, 2, 3, 4, 5]));
    }

    private static RecipeDef Recipe(string id) => Content.Recipes.Get(new RecipeId(id));

    private static ContentDb RealContent()
    {
        var result = ContentLoader.Load(new DirectoryContentSource(RepositoryPaths.GameData));
        Assert.True(result.IsSuccess, string.Join("\n", result.Errors));
        return result.Value;
    }
}
