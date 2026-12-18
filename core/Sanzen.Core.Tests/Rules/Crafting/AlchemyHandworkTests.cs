using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Definitions.Handwork;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Events;
using Sanzen.Core.Rules.Crafting;
using Sanzen.Core.Rules.Inventory;
using Sanzen.Core.Tests.Rules.Inventory;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Rules.Crafting;

// SNZ-281, MINIGIOCO_ALCHIMISTA §3-§7: le regole del lavoro a mano dell'alchimista coi numeri veri di parametri.json. Le ricette di oggi
// non hanno ancora il loro handwork (lo scrive la card dei dati): qui le due pozioni hanno le fasi della proposta (§6.1). I casi sono
// quelli della proposta: le finestre del mortaio, il calderone a stadi col peso doppio, i tagli e il riempimento dell'alambicco, il
// risparmio del mortaio, la boccetta in più col seme, il versamento come primo consumo e lo smettere prima e dopo.
public class AlchemyHandworkTests
{
    private static readonly ContentDb Content = RealContent();
    private static readonly HandworkRules Rules = new(Content.Parameters.Crafting);
    private static readonly ItemId Herb = new("healing_herb");
    private static readonly ItemId Ore = new("iron_ore");
    private static readonly ItemId Greater = new("greater_healing_potion");
    private static readonly ItemId Vigor = new("vigor_potion");

    // §6.1: la cura superiore, 14 battiti e gli stadi dolce e vivo; la pozione di vigore, 12 battiti e gli stadi vivo e forte.
    private static readonly HandworkDef GreaterWork = new([new GrindPhaseDef(14), new BrewPhaseDef([BrewHeat.Low, BrewHeat.Medium]), new DistillPhaseDef()]);
    private static readonly HandworkDef VigorWork = new([new GrindPhaseDef(12), new BrewPhaseDef([BrewHeat.Medium, BrewHeat.High]), new DistillPhaseDef()]);
    private static readonly RecipeDef GreaterRecipe = Content.Recipes.Get(new RecipeId("greater_healing_potion")) with { Handwork = GreaterWork };
    private static readonly RecipeDef VigorRecipe = Content.Recipes.Get(new RecipeId("vigor_potion")) with { Handwork = VigorWork };

    private static GrindPhaseDef Grind => (GrindPhaseDef)GreaterWork.Phases[0];

    private static BrewPhaseDef Brew => (BrewPhaseDef)GreaterWork.Phases[1];

    private static DistillPhaseDef Distill => (DistillPhaseDef)GreaterWork.Phases[2];

    // §3.1: perfetto entro ±0,08 s dal battito, buono entro ±0,18 s, fuori oltre; un battito senza pressione è perso.
    [Theory]
    [InlineData(0.0, HandworkHit.Perfect)]
    [InlineData(-0.08, HandworkHit.Perfect)]
    [InlineData(0.08, HandworkHit.Perfect)]
    [InlineData(0.1, HandworkHit.Good)]
    [InlineData(-0.18, HandworkHit.Good)]
    [InlineData(0.19, HandworkHit.Miss)]
    [InlineData(-0.4, HandworkHit.Miss)]
    [InlineData(null, HandworkHit.Miss)]
    [InlineData(double.NaN, HandworkHit.Miss)]
    public void ABeatOfTheMortar_IsJudgedByItsWindows(double? offset, HandworkHit hit) => Assert.Equal(hit, Rules.JudgeBeat(offset));

    [Fact]
    public void TheMortarScore_IsTheMeanOfTheBeats_AndTheMissingOnesAreMisses()
    {
        Assert.Equal(100, Rules.GrindScore(Grind, Hits(14, HandworkHit.Perfect)));
        Assert.Equal(60, Rules.GrindScore(Grind, Hits(14, HandworkHit.Good)));
        Assert.Equal(50, Rules.GrindScore(Grind, Hits(7, HandworkHit.Perfect)));
        Assert.Equal(86, Rules.GrindScore(Grind, [.. Hits(12, HandworkHit.Perfect), HandworkHit.Miss, HandworkHit.Miss]));
        Assert.Throws<ArgumentException>(() => Rules.GrindScore(Grind, Hits(15, HandworkHit.Perfect)));
    }

    // §5.2: la tabella della fusione, dal mortaio: sotto 75 niente, 75-94 il 15%, da 95 il 30%, per eccesso e mai sotto 1.
    [Theory]
    [InlineData(74, 3, 2, 1)]
    [InlineData(75, 2, 1, 1)]
    [InlineData(94, 2, 1, 1)]
    [InlineData(95, 2, 1, 1)]
    [InlineData(0, 3, 2, 1)]
    public void TheMortarSavesTheIngredients_WithTheTableOfTheSmelt(int score, int greaterHerbs, int vigorHerbs, int vigorOre)
    {
        Assert.Equal([new RecipeItem(Herb, greaterHerbs)], Rules.MaterialsToTake(GreaterRecipe, score));
        Assert.Equal([new RecipeItem(Herb, vigorHerbs), new RecipeItem(Ore, vigorOre)], Rules.MaterialsToTake(VigorRecipe, score));
        Assert.Equal(score >= 95 ? 0.30 : score >= 75 ? 0.15 : 0, Rules.SavingOf(Grind, score));
    }

    [Fact]
    public void OnlyTheSmeltAndTheMortarSave()
    {
        Assert.Equal(0.30, Rules.SavingOf(new SmeltPhaseDef(), 100));
        Assert.Equal(0, Rules.SavingOf(Brew, 100));
        Assert.Equal(0, Rules.SavingOf(Distill, 100));
        var brewFirst = GreaterRecipe with { Handwork = new HandworkDef([Brew, new DistillPhaseDef()]) };
        Assert.Equal([new RecipeItem(Herb, 3)], Rules.MaterialsToTake(brewFirst, 100));
    }

    // §3.2: il termometro sale del 10% a pressione e scende del 12% al secondo; dolce 30-50%, vivo 50-70%; due stadi da 14 s.
    [Fact]
    public void TheCauldron_CountsTheHeatInTheBandOfItsStage_AndTheStirInItsRange()
    {
        var cauldron = Rules.NewCauldron(Brew);
        Assert.Equal((0, BrewHeat.Low, BellowsHeat.Cold), (cauldron.Stage, cauldron.StageHeat, cauldron.State));

        Press(cauldron, 5);
        Assert.Equal(0.5, cauldron.Heat, 9);
        Assert.Equal(BellowsHeat.Right, cauldron.State);

        cauldron.Advance(1.0, 1.0);
        Assert.Equal(0.38, cauldron.Heat, 9);
        Assert.Equal(1.0, cauldron.SecondsHeatInBand, 9);
        Assert.Equal(1.0, cauldron.SecondsStirInBand, 9);

        cauldron.Advance(1.0, 2.0);
        Assert.Equal(0.26, cauldron.Heat, 9);
        Assert.Equal(1.0 + (0.08 / 0.12), cauldron.SecondsHeatInBand, 9);
        Assert.Equal(1.0, cauldron.SecondsStirInBand, 9);
        Assert.Equal(BellowsHeat.Cold, cauldron.State);

        Press(cauldron, 8);
        Assert.Equal((1.0, BellowsHeat.Hot), (cauldron.Heat, cauldron.State));
    }

    [Fact]
    public void AtTheChangeOfStage_TheBandMoves_AndAStepAcrossTheChangeIsSplitThere()
    {
        var cauldron = Rules.NewCauldron(Brew);
        cauldron.Advance(13.5, 1.0);
        Press(cauldron, 6);
        Assert.Equal(0.6, cauldron.Heat, 9);
        Assert.Equal(BellowsHeat.Hot, cauldron.State);
        var before = cauldron.SecondsHeatInBand;

        // 0,5 s nel dolce (0,60 → 0,54: sopra 0,50, fuori), poi 0,5 s nel vivo (0,54 → 0,48: dentro fino a 0,50).
        cauldron.Advance(1.0, 1.0);

        Assert.Equal((1, BrewHeat.Medium), (cauldron.Stage, cauldron.StageHeat));
        Assert.Equal(before + (0.04 / 0.12), cauldron.SecondsHeatInBand, 9);
        Assert.Equal(14.5, cauldron.SecondsStirInBand, 9);
        Assert.Equal(14.5, cauldron.ElapsedSeconds, 9);
    }

    [Fact]
    public void TheCauldronLastsAllItsStages_AndItsCountDoesNotDependOnTheStep()
    {
        var coarse = Rules.NewCauldron(Brew);
        var fine = Rules.NewCauldron(Brew);
        for (var second = 0; second < 30; second++)
        {
            Press(coarse, 1);
            Press(fine, 1);
            coarse.Advance(1.0, 1.1);
            for (var step = 0; step < 100; step++)
            {
                fine.Advance(0.01, 1.1);
            }
        }

        Assert.True(coarse.IsOver && fine.IsOver);
        Assert.Equal(28.0, coarse.ElapsedSeconds, 9);
        Assert.Equal(28.0, coarse.SecondsStirInBand, 9);
        Assert.Equal(coarse.SecondsHeatInBand, fine.SecondsHeatInBand, 6);
        Assert.Equal(coarse.Heat, fine.Heat, 9);
        var heat = coarse.Heat;
        Press(coarse, 1);
        Assert.Equal(heat, coarse.Heat);
    }

    [Theory]
    [InlineData(0.79, BrewStir.Slow)]
    [InlineData(0.8, BrewStir.Right)]
    [InlineData(1.4, BrewStir.Right)]
    [InlineData(1.41, BrewStir.Fast)]
    [InlineData(double.NaN, BrewStir.Slow)]
    public void TheStir_IsRightBetweenPointEightAndOnePointFourTurnsASecond(double turns, BrewStir stir) =>
        Assert.Equal(stir, Rules.NewCauldron(Brew).StirOf(turns));

    // §3.2: 50% il calore nella fascia, 50% la mescolata, su tutti gli stadi (2 × 14 s).
    [Theory]
    [InlineData(28.0, 28.0, 100)]
    [InlineData(14.0, 28.0, 75)]
    [InlineData(28.0, 0.0, 50)]
    [InlineData(0.0, 0.0, 0)]
    [InlineData(21.0, 7.0, 50)]
    public void TheCauldronScore_IsHalfTheHeatAndHalfTheStir(double heat, double stir, int score) =>
        Assert.Equal(score, Rules.BrewScore(Brew, heat, stir));

    // §3.3: la testa da 2 a 4 s, decisa dal seme dell'ospite: la stessa su ogni PC.
    [Fact]
    public void TheHead_LastsTwoToFourSeconds_ChosenByTheSeed()
    {
        var heads = Enumerable.Range(0, 200).Select(seed => Rules.HeadSecondsOf(seed * 7919L)).ToList();

        Assert.All(heads, head => Assert.InRange(head, 2.0, 4.0));
        Assert.True(heads.Min() < 2.5 && heads.Max() > 3.5, "le teste coprono la loro finestra");
        Assert.Equal(Rules.HeadSecondsOf(-42), Rules.HeadSecondsOf(-42));
    }

    [Theory]
    [InlineData(-0.1, HandworkHit.Miss)]
    [InlineData(0.0, HandworkHit.Perfect)]
    [InlineData(0.4, HandworkHit.Perfect)]
    [InlineData(0.9, HandworkHit.Good)]
    [InlineData(1.0, HandworkHit.Good)]
    [InlineData(1.2, HandworkHit.Miss)]
    [InlineData(null, HandworkHit.Miss)]
    public void TheStartCut_BeforeTheClearDropsTakesTheHead(double? offset, HandworkHit hit) => Assert.Equal(hit, Rules.JudgeStartCut(offset));

    [Theory]
    [InlineData(-1.1, HandworkHit.Miss)]
    [InlineData(-0.9, HandworkHit.Good)]
    [InlineData(-0.3, HandworkHit.Perfect)]
    [InlineData(0.4, HandworkHit.Perfect)]
    [InlineData(1.0, HandworkHit.Good)]
    [InlineData(1.1, HandworkHit.Miss)]
    [InlineData(null, HandworkHit.Miss)]
    public void TheEndCut_IsGoodWithinASecond_BeforeOrAfter(double? offset, HandworkHit hit) => Assert.Equal(hit, Rules.JudgeEndCut(offset));

    // §3.3: 40% al secondo; 85-100% buono, 92-100% perfetto, come la colata del fabbro.
    [Theory]
    [InlineData(2.3, HandworkHit.Perfect)]
    [InlineData(2.5, HandworkHit.Perfect)]
    [InlineData(2.15, HandworkHit.Good)]
    [InlineData(2.0, HandworkHit.Miss)]
    [InlineData(2.6, HandworkHit.Miss)]
    public void TheBottle_IsFilledUpToTheLine(double held, HandworkHit hit) => Assert.Equal(hit, Rules.JudgeFill(Rules.FillLevel(held)));

    // §3.3: 35% il taglio d'inizio, 35% quello di fine, 30% il riempimento.
    [Theory]
    [InlineData(HandworkHit.Perfect, HandworkHit.Perfect, HandworkHit.Perfect, 100)]
    [InlineData(HandworkHit.Good, HandworkHit.Good, HandworkHit.Good, 60)]
    [InlineData(HandworkHit.Perfect, HandworkHit.Perfect, HandworkHit.Miss, 70)]
    [InlineData(HandworkHit.Miss, HandworkHit.Perfect, HandworkHit.Perfect, 65)]
    [InlineData(HandworkHit.Miss, HandworkHit.Miss, HandworkHit.Miss, 0)]
    public void TheStillScore_IsThirtyFiveThirtyFiveThirty(HandworkHit start, HandworkHit end, HandworkHit fill, int score) =>
        Assert.Equal(score, Rules.DistillScore(start, end, fill));

    // §4: il calderone pesa 2, il mortaio e l'alambicco 1.
    [Fact]
    public void TheCauldronWeighsDouble_InTheScoreOfTheWork()
    {
        Assert.Equal((1, 2, 1), (Rules.WeightOf(Grind), Rules.WeightOf(Brew), Rules.WeightOf(Distill)));
        Assert.Equal(75, Rules.TotalScore(GreaterWork, [100, 50, 100]));
        Assert.Equal(63, Rules.TotalScore(GreaterWork, [0, 100, 50]));
    }

    // §5.1: col Fine una boccetta in più una volta su due, col Capolavoro sempre, col Comune e il Buono mai; solo un lavoro che imbottiglia.
    [Fact]
    public void TheExtraBottle_IsNeverBelowFine_HalfTheTimesWithFine_AndAlwaysWithAMasterwork()
    {
        var seeds = Enumerable.Range(0, 1000).Select(seed => (seed * 104729L) - 31L).ToList();

        Assert.All(seeds, seed => Assert.Equal(0, Rules.ExtraProductsOf(GreaterWork, ItemGrade.Common, seed)));
        Assert.All(seeds, seed => Assert.Equal(0, Rules.ExtraProductsOf(GreaterWork, ItemGrade.Good, seed)));
        Assert.All(seeds, seed => Assert.Equal(1, Rules.ExtraProductsOf(GreaterWork, ItemGrade.Masterwork, seed)));
        Assert.InRange(seeds.Sum(seed => Rules.ExtraProductsOf(GreaterWork, ItemGrade.Fine, seed)), 430, 570);
        Assert.Equal(Rules.ExtraProductsOf(VigorWork, ItemGrade.Fine, 12345), Rules.ExtraProductsOf(VigorWork, ItemGrade.Fine, 12345));

        var sword = Content.Recipes.Get(new RecipeId("forged_sword")).Handwork!;
        Assert.All(seeds, seed => Assert.Equal(0, Rules.ExtraProductsOf(sword, ItemGrade.Masterwork, seed)));
    }

    [Fact]
    public void ThePhaseScores_AreTheRulesOfEachKind_FromWhatThePlayerSays()
    {
        Assert.Equal(Rules.GrindScore(Grind, [.. Hits(13, HandworkHit.Perfect), HandworkHit.Good]),
            Rules.ScoreOf(Grind, new HandworkPhaseReport([.. Hits(13, HandworkHit.Perfect), HandworkHit.Good], 0)));
        Assert.Equal(75, Rules.ScoreOf(Brew, new HandworkPhaseReport([], 14.0, 28.0)));
        Assert.Equal(65, Rules.ScoreOf(Distill, new HandworkPhaseReport([HandworkHit.Miss, HandworkHit.Perfect, HandworkHit.Perfect], 0)));
    }

    [Fact]
    public void WhatCannotBe_HasNoScore()
    {
        Assert.Null(Rules.ScoreOf(Grind, new HandworkPhaseReport(Hits(13, HandworkHit.Perfect), 0)));
        Assert.Null(Rules.ScoreOf(Brew, new HandworkPhaseReport([], 28.5, 10)));
        Assert.Null(Rules.ScoreOf(Brew, new HandworkPhaseReport([], 10, 28.5)));
        Assert.Null(Rules.ScoreOf(Brew, new HandworkPhaseReport([], 10, -1)));
        Assert.Null(Rules.ScoreOf(Brew, new HandworkPhaseReport([], 10, double.NaN)));
        Assert.Null(Rules.ScoreOf(Brew, new HandworkPhaseReport([HandworkHit.Perfect], 10, 10)));
        Assert.Null(Rules.ScoreOf(Distill, new HandworkPhaseReport([HandworkHit.Perfect, HandworkHit.Perfect], 0)));
        Assert.Null(Rules.ScoreOf(Distill, new HandworkPhaseReport([HandworkHit.Perfect, HandworkHit.Perfect, (HandworkHit)9], 0)));
    }

    // §7: l'ospite controlla col suo orologio i minimi: la cadenza del mortaio, tutti gli stadi del calderone, la testa più corta e il cuore
    // dell'alambicco (testa 2 s, cuore 5 s, taglio buono a 1 s, riempimento buono da 0,85 a 0,40 al secondo).
    [Fact]
    public void TheLeastSeconds_OfTheMortarTheCauldronAndTheStill()
    {
        Assert.Equal(13 * 0.8, Rules.LeastSeconds(Grind, new HandworkPhaseReport(Hits(14, HandworkHit.Miss), 0)), 9);
        Assert.Equal(28.0, Rules.LeastSeconds(Brew, new HandworkPhaseReport([], 0, 0)), 9);
        Assert.Equal(0, Rules.LeastSeconds(Distill, new HandworkPhaseReport(Hits(3, HandworkHit.Miss), 0)), 9);
        Assert.Equal(2.0, Rules.LeastSeconds(Distill, new HandworkPhaseReport([HandworkHit.Good, HandworkHit.Miss, HandworkHit.Miss], 0)), 9);
        Assert.Equal(2.0 + 5.0 - 1.0, Rules.LeastSeconds(Distill, new HandworkPhaseReport([HandworkHit.Miss, HandworkHit.Good, HandworkHit.Miss], 0)), 9);
        Assert.Equal(2.0 + 5.0 - 1.0 + (0.85 / 0.40), Rules.LeastSeconds(Distill, new HandworkPhaseReport(Hits(3, HandworkHit.Perfect), 0)), 9);
    }

    // §7, passi 2 e 3: il versamento toglie gli ingredienti meno il risparmio del mortaio; la fine dà il grado, l'esperienza e la boccetta.
    [Fact]
    public void AWholePotion_PouredAndFinished_GivesItsGradeExperienceAndBottles()
    {
        var work = new HandworkWork(GreaterRecipe, Rules, seed: 77);

        var poured = work.Pour(new HandworkPhaseReport(Hits(14, HandworkHit.Perfect), 0), 11.0);
        Assert.True(poured.IsSuccess);
        Assert.Equal([new RecipeItem(Herb, 2)], poured.Value);

        var finished = work.Finish([new HandworkPhaseReport([], 28.0, 28.0), new HandworkPhaseReport(Hits(3, HandworkHit.Perfect), 0)], 40.0);

        Assert.True(finished.IsSuccess);
        Assert.Equal(new HandworkOutcome(true, ItemGrade.Masterwork, 100, 30, 1), finished.Value);
        Assert.Equal(77, work.Seed);
    }

    [Fact]
    public void AFinePotion_GetsTheBottleOfItsSeed()
    {
        var withBottle = Enumerable.Range(0, 100).Select(seed => (long)seed).First(seed => Rules.ExtraProductsOf(GreaterWork, ItemGrade.Fine, seed) == 1);
        var without = Enumerable.Range(0, 100).Select(seed => (long)seed).First(seed => Rules.ExtraProductsOf(GreaterWork, ItemGrade.Fine, seed) == 0);

        // mortaio 100, calderone 75, alambicco 60: (100 + 150 + 60) / 4 = 77,5 → 78, Fine.
        Assert.Equal(new HandworkOutcome(true, ItemGrade.Fine, 78, 20, 1), FinishFine(withBottle));
        Assert.Equal(new HandworkOutcome(true, ItemGrade.Fine, 78, 20, 0), FinishFine(without));
    }

    [Fact]
    public void ACauldronShorterThanItsStages_IsRefused()
    {
        var work = new HandworkWork(GreaterRecipe, Rules, seed: 5);
        Assert.True(work.Pour(new HandworkPhaseReport(Hits(14, HandworkHit.Good), 0), 11.0).IsSuccess);

        var finished = work.Finish([new HandworkPhaseReport([], 28.0, 28.0), new HandworkPhaseReport(Hits(3, HandworkHit.Perfect), 0)], 27.0);

        Assert.Equal(CraftingErrorCodes.HandworkRejected, Assert.Single(finished.Errors).Code);
        Assert.False(work.IsComplete);
    }

    // §7, smettere: prima del versamento niente; dopo, una boccetta Comune con l'esperienza del clic, senza boccette in più.
    [Fact]
    public void StoppingBeforeThePour_GivesNothing_AndAfter_OneCommonBottle()
    {
        Assert.Equal(HandworkOutcome.Nothing, new HandworkWork(GreaterRecipe, Rules, seed: 1).Abandon());

        var work = new HandworkWork(GreaterRecipe, Rules, seed: 1);
        Assert.True(work.Pour(new HandworkPhaseReport(Hits(14, HandworkHit.Perfect), 0), 11.0).IsSuccess);

        Assert.Equal(new HandworkOutcome(true, ItemGrade.Common, null, 10, 0), work.Abandon());
    }

    // §7, passo 1: il deposito deve avere posto per le boccette, contando quella in più possibile.
    [Fact]
    public void TheWorkStarts_OnlyWithRoomInTheStoreForTheBottleMore()
    {
        var (crafting, _) = NewCrafting();
        var bag = new TestChest(4);
        bag.Set(0, new ItemPile(InventoryTestContent.Id(1), Herb, 3));
        var room = new TestChest(1);
        var almostFull = new TestChest(1);
        almostFull.Set(0, new ItemPile(InventoryTestContent.Id(2), Greater, 9));

        Assert.Null(crafting.CanStartHandwork(new RecipeId("greater_healing_potion"), new JobId("alchemist"), bag, room));
        Assert.Equal(CraftingErrorCodes.StoreFull, crafting.CanStartHandwork(new RecipeId("greater_healing_potion"), new JobId("alchemist"), bag, almostFull)?.Code);
        Assert.Equal(["greater_healing_potion×9"], Describe(almostFull));
    }

    [Fact]
    public void TheBottleMore_ArrivesWithTheSameGrade()
    {
        var (crafting, published) = NewCrafting();
        var store = new TestChest(2);

        var delivered = crafting.Deliver(new RecipeId("vigor_potion"), ItemGrade.Masterwork, store, null, 30, extraProducts: 1);

        Assert.True(delivered.IsSuccess);
        Assert.Equal((Vigor, 2, ItemGrade.Masterwork), (store.Slots[0]!.ItemId, store.Slots[0]!.Quantity, store.Slots[0]!.Grade));
        Assert.Equal(2, Assert.IsType<ItemCrafted>(Assert.Single(published)).Quantity);
    }

    // SNZ-283, §3.2: chi guarda vede il liquido del colore di chi lavora, uno per stadio: quello della pozione, l'ultimo anche per gli stadi
    // in più, o quello dei parametri se la pozione non ne ha.
    [Fact]
    public void TheColorOfAStage_IsThePotionsOne_OrTheParametersOne()
    {
        var potion = Content.Items.Get(Vigor) with { BrewColors = ["#112233", "#445566"] };
        var plain = Content.Items.Get(Vigor) with { BrewColors = [] };
        var fallback = Content.Parameters.Crafting.Handwork.Brew.Colors;

        Assert.Equal(["#112233", "#445566", "#445566"], [Rules.BrewColorOf(potion, 0), Rules.BrewColorOf(potion, 1), Rules.BrewColorOf(potion, 2)]);
        Assert.Equal([fallback[0], fallback[1]], [Rules.BrewColorOf(plain, 0), Rules.BrewColorOf(plain, 1)]);
        Assert.Equal(fallback[0], Rules.BrewColorOf(null, 0));
    }

    [Fact]
    public void TheStagesOfAWork_AreThoseOfItsCauldron()
    {
        Assert.Equal(2, HandworkRules.BrewStagesOf(GreaterWork));
        Assert.Equal(3, HandworkRules.BrewStagesOf(new HandworkDef([new GrindPhaseDef(6), new BrewPhaseDef([BrewHeat.Low, BrewHeat.Medium, BrewHeat.High])])));
        Assert.Equal(0, HandworkRules.BrewStagesOf(Content.Recipes.Get(new RecipeId("iron_helmet")).Handwork!));
    }

    private static HandworkOutcome FinishFine(long seed)
    {
        var work = new HandworkWork(GreaterRecipe, Rules, seed);
        Assert.True(work.Pour(new HandworkPhaseReport(Hits(14, HandworkHit.Perfect), 0), 11.0).IsSuccess);
        var finished = work.Finish([new HandworkPhaseReport([], 14.0, 28.0), new HandworkPhaseReport(Hits(3, HandworkHit.Good), 0)], 40.0);
        Assert.True(finished.IsSuccess);
        return finished.Value;
    }

    private static void Press(BrewCauldron cauldron, int times)
    {
        for (var press = 0; press < times; press++)
        {
            cauldron.Press();
        }
    }

    private static HandworkHit[] Hits(int count, HandworkHit hit) => [.. Enumerable.Repeat(hit, count)];

    // Le ricette vere, con le due pozioni che hanno le fasi della proposta.
    private static (CraftingRules Crafting, List<IDomainEvent> Published) NewCrafting()
    {
        using var data = new TestDataDirectory();
        foreach (var file in Directory.GetFiles(RepositoryPaths.GameData, "*.json"))
        {
            data.Write(Path.GetFileName(file), File.ReadAllText(file));
        }

        var recipes = File.ReadAllText(Path.Combine(RepositoryPaths.GameData, "ricette.json"))
            .Replace("""
                "product": { "itemId": "greater_healing_potion", "quantity": 1 } }
                """, """
                "product": { "itemId": "greater_healing_potion", "quantity": 1 },
                  "handwork": { "phases": [ { "type": "grind", "beats": 14 }, { "type": "brew", "heat": [ "low", "medium" ] }, { "type": "distill" } ] } }
                """, StringComparison.Ordinal);
        Assert.Contains("\"grind\"", recipes, StringComparison.Ordinal);
        data.Write("ricette.json", recipes);
        var loaded = ContentLoader.Load(data.Source);
        Assert.True(loaded.IsSuccess, string.Join("\n", loaded.Errors));
        var content = loaded.Value;

        var published = new List<IDomainEvent>();
        var next = 100;
        var items = new ItemRules(content.Items, content.Parameters.Inventory, () => InventoryTestContent.Id(++next));
        return (new CraftingRules(content.Recipes, items, () => InventoryTestContent.Id(++next), published.Add), published);
    }

    private static List<string> Describe(IItemContainer container) =>
        [.. container.Slots.Select(pile => pile is null ? "-" : $"{pile.ItemId.Value}×{pile.Quantity}")];

    private static ContentDb RealContent()
    {
        var result = ContentLoader.Load(new DirectoryContentSource(RepositoryPaths.GameData));
        Assert.True(result.IsSuccess, string.Join("\n", result.Errors));
        return result.Value;
    }
}
