using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Definitions.Handwork;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Events;
using Sanzen.Core.Rules.Characters;
using Sanzen.Core.Rules.Crafting;
using Sanzen.Core.Rules.Inventory;
using Sanzen.Core.Tests.Rules.Inventory;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Rules.Crafting;

// SNZ-275, MINIGIOCO_FABBRO §6: ciò che l'ospite decide del lavoro a mano, coi numeri veri di parametri.json e le ricette vere della Fucina.
// Il client dice i gesti, giudicati sul suo PC; l'ospite calcola i punteggi, il grado e l'esperienza, e controlla col suo orologio che ogni
// fase sia durata almeno il suo minimo. La colata toglie i materiali meno il risparmio; la fine mette il prodotto col suo grado nel deposito.
public class HandworkHostTests
{
    // Il seme dell'ospite: il fabbro non imbottiglia, quindi qui non decide niente.
    private const long Seed = 42;

    private static readonly ContentDb Content = RealContent();
    private static readonly HandworkRules Rules = new(Content.Parameters.Crafting);
    private static readonly ItemId Ore = new("iron_ore");
    private static readonly ItemId Helmet = new("iron_helmet");
    private static readonly JobId Smith = new("blacksmith");
    private static readonly RecipeId HelmetRecipe = new("iron_helmet");

    // L'elmo: fusione, martellatura da 8 colpi, tempra, rivettatura da 4 segni.
    private static readonly RecipeDef HelmetDef = Content.Recipes.Get(HelmetRecipe);

    private static HandworkPhaseDef Phase(int index) => HelmetDef.Handwork!.Phases[index];

    [Fact]
    public void ThePhaseScores_AreTheRulesOfEachKind_FromTheGestures()
    {
        Assert.Equal(Rules.SmeltScore(8.0, HandworkHit.Perfect), Rules.ScoreOf(Phase(0), Report(8.0, HandworkHit.Perfect)));
        Assert.Equal(100, Rules.ScoreOf(Phase(0), Report(8.0, HandworkHit.Perfect)));
        Assert.Equal(Rules.HammerScore((HammerPhaseDef)Phase(1), [.. Hits(6, HandworkHit.Perfect), HandworkHit.Good, HandworkHit.Miss]),
            Rules.ScoreOf(Phase(1), Report(0, [.. Hits(6, HandworkHit.Perfect), HandworkHit.Good, HandworkHit.Miss])));
        Assert.Equal(Rules.QuenchScore(HandworkHit.Good, 0.5), Rules.ScoreOf(Phase(2), Report(0.5, HandworkHit.Good)));
        Assert.Equal(100, Rules.ScoreOf(Phase(3), Report(0, Hits(4, HandworkHit.Perfect))));
    }

    [Fact]
    public void GesturesThatCannotBe_HaveNoScore()
    {
        Assert.Null(Rules.ScoreOf(Phase(1), Report(0, Hits(7, HandworkHit.Perfect))));
        Assert.Null(Rules.ScoreOf(Phase(1), Report(0, Hits(9, HandworkHit.Perfect))));
        Assert.Null(Rules.ScoreOf(Phase(0), Report(8.5, HandworkHit.Perfect)));
        Assert.Null(Rules.ScoreOf(Phase(0), Report(double.NaN, HandworkHit.Perfect)));
        Assert.Null(Rules.ScoreOf(Phase(2), Report(-1, HandworkHit.Perfect)));
        Assert.Null(Rules.ScoreOf(Phase(2), Report(1, (HandworkHit)7)));
        Assert.Null(Rules.ScoreOf(Phase(3), new HandworkPhaseReport(null!, 0)));
    }

    // §3: mantice 8 s, colata buona da 0,85 a 0,40 al secondo; anello 1 s, buono a 0,18 s, pausa 0,5 s; paglia a 2,5 s, perfetta 0,4 s,
    // buona 0,5 s in più, vapore 1,5 s; pausa fra i segni 0,3 s.
    [Theory]
    [InlineData(0, HandworkHit.Perfect, 8.0, 8.0 + (0.85 / 0.40))]
    [InlineData(0, HandworkHit.Miss, 3.0, 8.0)]
    [InlineData(2, HandworkHit.Good, 3.0, 2.5 - 0.2 - 0.5 + 1.5)]
    [InlineData(2, HandworkHit.Miss, 0.4, 0.4)]
    public void TheLeastSeconds_OfTheSmeltAndTheQuench(int phase, HandworkHit hit, double seconds, double least) =>
        Assert.Equal(least, Rules.LeastSeconds(Phase(phase), Report(seconds, hit)), 9);

    [Fact]
    public void TheLeastSeconds_OfTheHammerAndTheSequence()
    {
        Assert.Equal((8 * (1.0 - 0.18)) + (7 * 0.5), Rules.LeastSeconds(Phase(1), Report(0, Hits(8, HandworkHit.Perfect))), 9);
        Assert.Equal(7 * 0.5, Rules.LeastSeconds(Phase(1), Report(0, Hits(8, HandworkHit.Miss))), 9);
        Assert.Equal(3 * 0.3, Rules.LeastSeconds(Phase(3), Report(0, Hits(4, HandworkHit.Perfect))), 9);
    }

    [Fact]
    public void APourTooSoon_IsRefused_AndTheWorkStaysAsItWas()
    {
        var work = new HandworkWork(HelmetDef, Rules, Seed);

        var fast = work.Pour(Report(8.0, HandworkHit.Perfect), 2.0);
        var impossible = work.Pour(Report(9.0, HandworkHit.Perfect), 20.0);

        Assert.Equal(CraftingErrorCodes.HandworkRejected, Assert.Single(fast.Errors).Code);
        Assert.Equal(CraftingErrorCodes.HandworkRejected, Assert.Single(impossible.Errors).Code);
        Assert.False(work.IsPoured);
    }

    [Fact]
    public void APourInTime_TakesTheMaterialsLessTheSaving_AndOnlyOnce()
    {
        var work = new HandworkWork(HelmetDef, Rules, Seed);

        var poured = work.Pour(Report(8.0, HandworkHit.Perfect), 10.2);
        var again = work.Pour(Report(8.0, HandworkHit.Perfect), 10.2);

        Assert.True(poured.IsSuccess, string.Join("; ", poured.Errors));
        Assert.Equal([new RecipeItem(Ore, 2)], poured.Value);
        Assert.Equal(CraftingErrorCodes.HandworkNotOpen, Assert.Single(again.Errors).Code);
        Assert.Equal([100], work.Scores);
    }

    [Fact]
    public void AFinishBeforeThePour_IsNotOpen()
    {
        var finished = new HandworkWork(HelmetDef, Rules, Seed).Finish([], 60);

        Assert.Equal(CraftingErrorCodes.HandworkNotOpen, Assert.Single(finished.Errors).Code);
    }

    // Il client che bara: tutto perfetto subito dopo la colata, o una fase in meno; l'ospite dice di no e il lavoro resta aperto.
    [Fact]
    public void AFinishTooSoonOrWithAPhaseMissing_IsRefused_AndTheWorkStaysOpen()
    {
        var work = Poured();
        var perfect = PerfectRest();
        var least = Rules.LeastSeconds(Phase(1), perfect[0]) + Rules.LeastSeconds(Phase(2), perfect[1]) + Rules.LeastSeconds(Phase(3), perfect[2]);

        var instant = work.Finish(perfect, 0.05);
        var almost = work.Finish(perfect, least - 0.01);
        var short_ = work.Finish([.. perfect.Take(2)], 60);
        var broken = work.Finish([perfect[0], perfect[0], perfect[2]], 60);

        Assert.All([instant, almost, short_, broken], refused => Assert.Equal(CraftingErrorCodes.HandworkRejected, Assert.Single(refused.Errors).Code));
        Assert.Equal(1, work.PhaseIndex);
        Assert.False(work.IsComplete);
        Assert.Equal(14.26, least, 9);
    }

    [Fact]
    public void AFinishInTime_GivesTheGradeAndTheExperience_ThatTheHostComputes()
    {
        var work = Poured();

        var finished = work.Finish(PerfectRest(), 14.3);

        Assert.True(finished.IsSuccess, string.Join("; ", finished.Errors));
        Assert.Equal(new HandworkOutcome(true, ItemGrade.Masterwork, 100, 30), finished.Value);
        Assert.True(work.IsComplete);
    }

    [Fact]
    public void AFinishWithMisses_GivesALowerGrade()
    {
        var work = Poured();

        var finished = work.Finish([Report(0, Hits(8, HandworkHit.Miss)), Report(1.5, HandworkHit.Miss), Report(0, Hits(4, HandworkHit.Good))], 10);

        Assert.True(finished.IsSuccess, string.Join("; ", finished.Errors));
        Assert.Equal(ItemGrade.Common, finished.Value.Grade);
        Assert.Equal(Rules.TotalScore(HelmetDef.Handwork!, [100, 0, Rules.QuenchScore(HandworkHit.Miss, 1.5), 60]), finished.Value.Score);
    }

    [Fact]
    public void TheHandworkStarts_OnlyWithItsRecipe_Job_Materials_AndRoomInTheStore()
    {
        var (crafting, published) = NewCrafting();
        var bag = new TestChest(4);
        var store = new TestChest(2);
        NewRules().Add(bag, Ore, 3);

        Assert.Null(crafting.CanStartHandwork(HelmetRecipe, Smith, bag, store));
        var withoutHandwork = new CraftingRules(RecipesWithoutPotionHandwork(), NewRules(), NewIds(300), _ => { });
        Assert.Equal(CraftingErrorCodes.NoHandwork, withoutHandwork.CanStartHandwork(new RecipeId("greater_healing_potion"), new JobId("alchemist"), bag, store)?.Code);
        Assert.Equal(CraftingErrorCodes.UnknownRecipe, crafting.CanStartHandwork(new RecipeId("no_such_recipe"), Smith, bag, store)?.Code);
        Assert.Equal(CraftingErrorCodes.WrongJob, crafting.CanStartHandwork(HelmetRecipe, new JobId("alchemist"), bag, store)?.Code);
        Assert.Equal(CraftingErrorCodes.MissingMaterials, crafting.CanStartHandwork(HelmetRecipe, Smith, new TestChest(1), store)?.Code);
        var full = new TestChest(1);
        full.Set(0, new ItemPile(InventoryTestContent.Id(9), Ore, 1));
        Assert.Equal(CraftingErrorCodes.StoreFull, crafting.CanStartHandwork(HelmetRecipe, Smith, bag, full)?.Code);
        Assert.Equal(["iron_ore×3", "-", "-", "-"], Describe(bag));
        Assert.Equal(["-", "-"], Describe(store));
        Assert.Empty(published);
    }

    [Fact]
    public void ThePourTakesFromTheBagThenFromTheReserve_OrNothingIfItIsNotAllThere()
    {
        var (crafting, _) = NewCrafting();
        var bag = new TestChest(2);
        var reserve = new TestChest(2);
        NewRules().Add(bag, Ore, 1);
        NewRules().Add(reserve, Ore, 1);

        var missing = crafting.TakeMaterials([new RecipeItem(Ore, 3)], bag, reserve);
        Assert.Equal(CraftingErrorCodes.MissingMaterials, Assert.Single(missing.Errors).Code);
        Assert.Equal(["iron_ore×1", "-"], Describe(bag));
        Assert.Equal(["iron_ore×1", "-"], Describe(reserve));

        var taken = crafting.TakeMaterials([new RecipeItem(Ore, 2)], bag, reserve);
        Assert.True(taken.IsSuccess);
        Assert.Equal([(0, "iron_ore×1")], [.. taken.Value.Taken.Select(pile => (pile.Slot, Text(pile.Pile)))]);
        Assert.Equal([(0, "iron_ore×1")], [.. taken.Value.FromReserve.Select(pile => (pile.Slot, Text(pile.Pile)))]);
        Assert.Equal(["-", "-"], Describe(bag));
        Assert.Equal(["-", "-"], Describe(reserve));
    }

    [Fact]
    public void TheProductArrivesWithItsGrade_AndTheCrafterGetsTheExperienceOfTheGrade()
    {
        var (crafting, published) = NewCrafting();
        var store = new TestChest(2);
        var crafter = Guid.NewGuid();

        var delivered = crafting.Deliver(HelmetRecipe, ItemGrade.Fine, store, crafter, 20);

        Assert.True(delivered.IsSuccess);
        Assert.Equal((Helmet, 1, ItemGrade.Fine), (store.Slots[0]!.ItemId, store.Slots[0]!.Quantity, store.Slots[0]!.Grade));
        var made = Assert.IsType<ItemCrafted>(Assert.Single(published));
        Assert.Equal((crafter, 20), (made.CrafterId, made.Experience));

        var progression = new CharacterProgression();
        progression.Track(crafter, new CharacterProgress(1, 0, 5));
        progression.OnItemCrafted(made, Content.Parameters.Crafting);
        Assert.Equal(25, progression.ProgressOf(crafter).JobExperience);
    }

    [Fact]
    public void AProductThatDoesNotFit_IsRefused_AndNothingIsPublished()
    {
        var (crafting, published) = NewCrafting();
        var full = new TestChest(1);
        full.Set(0, new ItemPile(InventoryTestContent.Id(9), Ore, 1));

        var delivered = crafting.Deliver(HelmetRecipe, ItemGrade.Common, full, null, 10);

        Assert.Equal(CraftingErrorCodes.StoreFull, Assert.Single(delivered.Errors).Code);
        Assert.Equal(["iron_ore×1"], Describe(full));
        Assert.Empty(published);
    }

    private static HandworkWork Poured()
    {
        var work = new HandworkWork(HelmetDef, Rules, Seed);
        Assert.True(work.Pour(Report(8.0, HandworkHit.Perfect), 11).IsSuccess);
        return work;
    }

    private static List<HandworkPhaseReport> PerfectRest() =>
        [Report(0, Hits(8, HandworkHit.Perfect)), Report(1.5, HandworkHit.Perfect), Report(0, Hits(4, HandworkHit.Perfect))];

    private static HandworkPhaseReport Report(double seconds, params HandworkHit[] hits) => new(hits, seconds);

    private static HandworkHit[] Hits(int count, HandworkHit hit) => [.. Enumerable.Repeat(hit, count)];

    private static (CraftingRules Crafting, List<IDomainEvent> Published) NewCrafting()
    {
        var published = new List<IDomainEvent>();
        return (new CraftingRules(Content.Recipes, NewRules(), NewIds(100), published.Add), published);
    }

    private static ItemRules NewRules() => new(Content.Items, Content.Parameters.Inventory, NewIds(50));

    private static Func<Guid> NewIds(int from)
    {
        var next = from;
        return () => InventoryTestContent.Id(++next);
    }

    private static string Text(ItemPile pile) => $"{pile.ItemId.Value}×{pile.Quantity}";

    private static List<string> Describe(IItemContainer container) => [.. container.Slots.Select(pile => pile is null ? "-" : Text(pile))];

    // SNZ-284: le pozioni ora hanno il loro handwork; le ricette vere senza il loro, per una ricetta che si fa solo col clic.
    private static Registry<RecipeId, RecipeDef> RecipesWithoutPotionHandwork()
    {
        using var data = new TestDataDirectory();
        foreach (var file in Directory.GetFiles(RepositoryPaths.GameData, "*.json"))
        {
            data.Write(Path.GetFileName(file), File.ReadAllText(file));
        }

        var recipes = File.ReadAllText(Path.Combine(RepositoryPaths.GameData, "ricette.json"));
        data.Write("ricette.json", System.Text.RegularExpressions.Regex.Replace(recipes, @",\s*""handwork"": \{ ""phases"": \[ \{ ""type"": ""grind""[^\n]*\] \} \}", " }"));
        var result = ContentLoader.Load(data.Source);
        Assert.True(result.IsSuccess, string.Join("\n", result.Errors));
        Assert.Null(result.Value.Recipes.Get(new RecipeId("greater_healing_potion")).Handwork);
        return result.Value.Recipes;
    }

    private static ContentDb RealContent()
    {
        var result = ContentLoader.Load(new DirectoryContentSource(RepositoryPaths.GameData));
        Assert.True(result.IsSuccess, string.Join("\n", result.Errors));
        return result.Value;
    }
}
