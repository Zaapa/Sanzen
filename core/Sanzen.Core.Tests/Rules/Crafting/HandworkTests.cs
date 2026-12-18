using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Definitions.Handwork;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Rules.Crafting;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Rules.Crafting;

// SNZ-274, MINIGIOCO_FABBRO §3-§6: le regole del lavoro a mano coi numeri veri di parametri.json e le ricette vere della Fucina. I casi
// sono quelli della proposta: le finestre delle fasi, la media pesata con la martellatura doppia, i gradi, la tabella del risparmio,
// l'esperienza, lo smettere prima e dopo la colata (D-1) e il pavimento Comune (D-2).
public class HandworkTests
{
    // Il seme dell'ospite: il fabbro non imbottiglia, quindi qui non decide niente.
    private const long Seed = 42;

    private static readonly ContentDb Content = RealContent();
    private static readonly HandworkRules Rules = new(Content.Parameters.Crafting);
    private static readonly ItemId Ore = new("iron_ore");

    [Theory]
    [InlineData(HandworkHit.Perfect, 100)]
    [InlineData(HandworkHit.Good, 60)]
    [InlineData(HandworkHit.Miss, 0)]
    public void AGestureIsWorthAHundredSixtyOrNothing(HandworkHit hit, int score) => Assert.Equal(score, Rules.ScoreOf(hit));

    // §3.1: il mantice tiene il termometro nella fascia 55-75%; sale del 12% a pressione e scende del 18% al secondo.
    [Fact]
    public void TheBellowsCountTheSecondsInTheBand_AndTellColdRightOrHot()
    {
        var bellows = Rules.NewBellows();
        Assert.Equal((0.0, BellowsHeat.Cold), (bellows.Heat, bellows.State));

        Press(bellows, 5);
        Assert.Equal(0.60, bellows.Heat, 9);
        Assert.Equal(BellowsHeat.Right, bellows.State);

        bellows.Advance(1.0);
        Assert.Equal(0.42, bellows.Heat, 9);
        Assert.Equal(0.05 / 0.18, bellows.SecondsInBand, 9);
        Assert.Equal(BellowsHeat.Cold, bellows.State);

        Press(bellows, 7);
        Assert.Equal((1.0, BellowsHeat.Hot), (bellows.Heat, bellows.State));
        bellows.Advance(1.0);
        Assert.Equal(0.05 / 0.18, bellows.SecondsInBand, 9);
    }

    [Fact]
    public void TheBellowsLastEightSeconds_AndTheirCountDoesNotDependOnTheStep()
    {
        var coarse = Rules.NewBellows();
        var fine = Rules.NewBellows();
        Press(coarse, 4);
        Press(fine, 4);
        for (var second = 0; second < 10; second++)
        {
            coarse.Advance(1.0);
            for (var step = 0; step < 100; step++)
            {
                fine.Advance(0.01);
            }

            if (second < 7)
            {
                Press(coarse, 2);
                Press(fine, 2);
            }
        }

        Assert.True(coarse.IsOver && fine.IsOver);
        Assert.Equal(8.0, coarse.ElapsedSeconds, 9);
        Assert.Equal(coarse.SecondsInBand, fine.SecondsInBand, 6);
        Assert.Equal(coarse.Heat, fine.Heat, 9);
        var heat = coarse.Heat;
        Press(coarse, 1);
        Assert.Equal(heat, coarse.Heat);
    }

    [Fact]
    public void BellowsPressedAtTheRightPace_StayInTheBandForTheWholeTime()
    {
        var bellows = Rules.NewBellows();
        Press(bellows, 5);
        while (!bellows.IsOver)
        {
            bellows.Advance(0.05);
            if (bellows.Heat < 0.58)
            {
                bellows.Press();
            }
        }

        Assert.Equal(8.0, bellows.SecondsInBand, 6);
        Assert.Equal(100, Rules.SmeltScore(bellows.SecondsInBand, HandworkHit.Perfect));
    }

    // §3.1: la colata riempie lo stampo del 40% al secondo, per al più 3 s; 85-100% è buona, 92-100% perfetta.
    [Theory]
    [InlineData(2.3, 0.92, HandworkHit.Perfect)]
    [InlineData(2.5, 1.0, HandworkHit.Perfect)]
    [InlineData(2.25, 0.9, HandworkHit.Good)]
    [InlineData(2.125, 0.85, HandworkHit.Good)]
    [InlineData(2.0, 0.8, HandworkHit.Miss)]
    [InlineData(2.75, 1.1, HandworkHit.Miss)]
    [InlineData(9.0, 1.2, HandworkHit.Miss)]
    public void ThePourFillsTheMould_AndIsJudgedAtTheMark(double heldSeconds, double level, HandworkHit hit)
    {
        Assert.Equal(level, Rules.PourLevel(heldSeconds), 9);
        Assert.Equal(hit, Rules.JudgePour(Rules.PourLevel(heldSeconds)));
    }

    // §3.1: 70% il tempo nella fascia sugli 8 s, 30% la colata.
    [Theory]
    [InlineData(8.0, HandworkHit.Perfect, 100)]
    [InlineData(8.0, HandworkHit.Good, 88)]
    [InlineData(8.0, HandworkHit.Miss, 70)]
    [InlineData(4.0, HandworkHit.Perfect, 65)]
    [InlineData(0.0, HandworkHit.Miss, 0)]
    public void TheSmeltScoreIsSeventyPercentTheBandAndThirtyThePour(double secondsInBand, HandworkHit pour, int score) =>
        Assert.Equal(score, Rules.SmeltScore(secondsInBand, pour));

    // §3.2: perfetto entro ±0,08 s, buono entro ±0,18 s; l'anello che passa senza colpo è fuori.
    [Theory]
    [InlineData(0.0, HandworkHit.Perfect)]
    [InlineData(0.08, HandworkHit.Perfect)]
    [InlineData(-0.08, HandworkHit.Perfect)]
    [InlineData(0.1, HandworkHit.Good)]
    [InlineData(-0.18, HandworkHit.Good)]
    [InlineData(0.2, HandworkHit.Miss)]
    [InlineData(-0.5, HandworkHit.Miss)]
    [InlineData(null, HandworkHit.Miss)]
    public void AStrikeIsJudgedByHowFarFromTheRing(double? offset, HandworkHit hit) => Assert.Equal(hit, Rules.JudgeStrike(offset));

    [Fact]
    public void TheHammerScoreIsTheMeanOfTheStrikes_TheMissingOnesMissed()
    {
        var phase = new HammerPhaseDef(8, 4);

        Assert.Equal(80, Rules.HammerScore(phase, [.. Enumerable.Repeat(HandworkHit.Perfect, 4), .. Enumerable.Repeat(HandworkHit.Good, 4)]));
        Assert.Equal(50, Rules.HammerScore(phase, [.. Enumerable.Repeat(HandworkHit.Perfect, 4)]));
        Assert.Throws<ArgumentException>(() => Rules.HammerScore(phase, [.. Enumerable.Repeat(HandworkHit.Perfect, 9)]));
    }

    // §3.3: la finestra paglia, 0,4 s perfetta e 0,5 s buona da ogni lato; prima si crepa, dopo resta tenero.
    [Theory]
    [InlineData(2.5, HandworkHit.Perfect)]
    [InlineData(2.3, HandworkHit.Perfect)]
    [InlineData(2.7, HandworkHit.Perfect)]
    [InlineData(2.8, HandworkHit.Good)]
    [InlineData(1.8, HandworkHit.Good)]
    [InlineData(1.7, HandworkHit.Miss)]
    [InlineData(3.3, HandworkHit.Miss)]
    [InlineData(null, HandworkHit.Miss)]
    public void TheDipIsJudgedByTheStrawWindow(double? cooledSeconds, HandworkHit hit) => Assert.Equal(hit, Rules.JudgeDip(cooledSeconds));

    // §3.3: 70% il momento, 30% il tenere; alzarlo prima della fine del vapore dimezza la parte del tenere.
    [Theory]
    [InlineData(HandworkHit.Perfect, 1.5, 100)]
    [InlineData(HandworkHit.Perfect, 1.0, 85)]
    [InlineData(HandworkHit.Good, 2.0, 72)]
    [InlineData(HandworkHit.Miss, 1.5, 30)]
    public void TheQuenchScoreIsSeventyPercentTheMomentAndThirtyTheHold(HandworkHit dip, double heldSeconds, int score) =>
        Assert.Equal(score, Rules.QuenchScore(dip, heldSeconds));

    // §3.4: perfetto nella prima metà della barra, buono nella seconda, fuori col segno sbagliato o la barra vuota.
    [Theory]
    [InlineData(SequenceSign.Up, 0.3, HandworkHit.Perfect)]
    [InlineData(SequenceSign.Up, 0.5, HandworkHit.Perfect)]
    [InlineData(SequenceSign.Up, 0.7, HandworkHit.Good)]
    [InlineData(SequenceSign.Up, 1.0, HandworkHit.Good)]
    [InlineData(SequenceSign.Up, 1.1, HandworkHit.Miss)]
    [InlineData(SequenceSign.Left, 0.3, HandworkHit.Miss)]
    [InlineData(null, 1.0, HandworkHit.Miss)]
    public void APromptIsJudgedByTheSignAndTheBar(SequenceSign? pressed, double elapsed, HandworkHit hit) =>
        Assert.Equal(hit, Rules.JudgePrompt(SequenceSign.Up, pressed, elapsed));

    [Fact]
    public void TheSequenceScoreIsTheMeanOfThePrompts_AndTheSignsComeFromTheHostSeed()
    {
        var phase = new SequencePhaseDef(SequenceTool.Grindstone, 6);

        Assert.Equal(80, Rules.SequenceScore(phase, [HandworkHit.Perfect, HandworkHit.Good, HandworkHit.Perfect, HandworkHit.Good, HandworkHit.Perfect, HandworkHit.Good]));
        Assert.Equal(6, HandworkRules.SignsOf(phase, 42).Count);
        Assert.Equal(HandworkRules.SignsOf(phase, 42), HandworkRules.SignsOf(phase, 42));
        Assert.NotEqual(HandworkRules.SignsOf(phase, 42), HandworkRules.SignsOf(phase, 43));
        Assert.Equal(4, Enumerable.Range(0, 20).SelectMany(seed => HandworkRules.SignsOf(phase, seed)).Distinct().Count());
    }

    // §4: S è la media pesata delle fasi; la martellatura pesa 2, le altre 1.
    [Fact]
    public void TheWorkScoreIsTheWeightedMean_WithTheHammerCountingTwice()
    {
        var sword = Recipe("forged_sword").Handwork!;

        Assert.Equal(70, Rules.TotalScore(sword, [100, 50, 80, 70]));
        Assert.Equal(40, Rules.TotalScore(sword, [0, 100, 0, 0]));
        Assert.Equal(20, Rules.TotalScore(sword, [100, 0, 0, 0]));
        Assert.Equal(60, Rules.TotalScore(sword, [150, 100, -10, 0]));
        Assert.Throws<ArgumentException>(() => Rules.TotalScore(sword, [100, 100, 100]));
    }

    // §4.1: Comune sotto 50, Buono 50-74, Fine 75-91, Capolavoro 92-100.
    [Theory]
    [InlineData(0, ItemGrade.Common)]
    [InlineData(49, ItemGrade.Common)]
    [InlineData(50, ItemGrade.Good)]
    [InlineData(74, ItemGrade.Good)]
    [InlineData(75, ItemGrade.Fine)]
    [InlineData(91, ItemGrade.Fine)]
    [InlineData(92, ItemGrade.Masterwork)]
    [InlineData(100, ItemGrade.Masterwork)]
    public void TheGradeComesFromTheWorkScore(int score, ItemGrade grade) => Assert.Equal(grade, Rules.GradeOf(score));

    // §4.2: sotto 75 niente, 75-94 il 15%, 95-100 il 30%, per eccesso e mai sotto 1. La tabella delle ricette di oggi.
    [Theory]
    [InlineData("forged_sword", 74, 4)]
    [InlineData("forged_sword", 75, 3)]
    [InlineData("forged_sword", 94, 3)]
    [InlineData("forged_sword", 95, 2)]
    [InlineData("reinforced_bow", 75, 2)]
    [InlineData("reinforced_bow", 100, 2)]
    [InlineData("iron_breastplate", 80, 5)]
    [InlineData("iron_breastplate", 95, 4)]
    [InlineData("iron_helmet", 75, 2)]
    [InlineData("iron_helmet", 95, 2)]
    public void AGoodSmeltSavesOre_AsInTheTableOfTheProposal(string recipe, int smeltScore, int ore) =>
        Assert.Equal([new RecipeItem(Ore, ore)], Rules.MaterialsToTake(Recipe(recipe), smeltScore));

    [Fact]
    public void TheSavingIsAtMostThirtyPercent_RoundedUp_NeverBelowOne_AndOnlyWhenTheWorkStartsWithTheSmelt()
    {
        var ten = TestRecipe([new SmeltPhaseDef(), new HammerPhaseDef(3, 1)], 10, 1);
        Assert.Equal([7, 1], Rules.MaterialsToTake(ten, 100).Select(item => item.Quantity));
        Assert.Equal([8, 1], Rules.MaterialsToTake(ten, 80).Select(item => item.Quantity));
        Assert.Equal([10, 1], Rules.MaterialsToTake(ten, 0).Select(item => item.Quantity));

        var noSmelt = TestRecipe([new HammerPhaseDef(3, 1)], 10, 1);
        Assert.Equal([10, 1], Rules.MaterialsToTake(noSmelt, 100).Select(item => item.Quantity));
        Assert.Equal(0.30, Rules.SavingOf(100));
    }

    // §4.3 e §6: un lavoro finito dà il grado del suo punteggio e l'esperienza del grado; la colata toglie i materiali meno il risparmio.
    [Fact]
    public void AFinishedSwordIsAMasterworkWithThirtyExperience_AndThePourTookTwoOre()
    {
        var work = new HandworkWork(Recipe("forged_sword"), Rules, Seed);
        Assert.IsType<SmeltPhaseDef>(work.CurrentPhase);
        Assert.False(work.IsPoured);

        Assert.Equal([new RecipeItem(Ore, 2)], work.CompletePhase(96));
        Assert.True(work.IsPoured);
        Assert.IsType<HammerPhaseDef>(work.CurrentPhase);
        Assert.Empty(work.CompletePhase(100));
        Assert.Empty(work.CompletePhase(90));
        Assert.Empty(work.CompletePhase(92));

        Assert.True(work.IsComplete);
        Assert.Null(work.CurrentPhase);
        Assert.Equal(new HandworkOutcome(true, ItemGrade.Masterwork, 96, 30), work.Finish());
        Assert.Throws<InvalidOperationException>(() => work.CompletePhase(100));
    }

    [Theory]
    [InlineData(60, ItemGrade.Good, 15)]
    [InlineData(80, ItemGrade.Fine, 20)]
    public void EachGradeGivesItsExperience(int everyPhase, ItemGrade grade, int experience)
    {
        var work = new HandworkWork(Recipe("iron_helmet"), Rules, Seed);
        while (!work.IsComplete)
        {
            work.CompletePhase(everyPhase);
        }

        Assert.Equal(new HandworkOutcome(true, grade, everyPhase, experience), work.Finish());
    }

    // D-2: un lavoro andato male dà comunque un Comune, con l'esperienza del Comune, e i punteggi fuori scala si tengono fra 0 e 100.
    [Fact]
    public void AWorkGoneWrongIsStillCommon()
    {
        var work = new HandworkWork(Recipe("reinforced_bow"), Rules, Seed);

        Assert.Equal([new RecipeItem(Ore, 3)], work.CompletePhase(-40));
        work.CompletePhase(0);
        work.CompletePhase(0);

        Assert.Equal([0, 0, 0], work.Scores);
        Assert.Equal(new HandworkOutcome(true, ItemGrade.Common, 0, 10), work.Finish());
    }

    // D-1: prima della colata smettere non toglie e non dà niente; dopo, il pezzo esce Comune con l'esperienza del clic.
    [Fact]
    public void StoppingBeforeThePourLosesNothing_AfterItTheWorkEndsCommon()
    {
        var before = new HandworkWork(Recipe("forged_sword"), Rules, Seed);
        Assert.Equal(HandworkOutcome.Nothing, before.Abandon());
        Assert.Equal((false, 0), (before.Abandon().HasProduct, before.Abandon().Experience));

        var after = new HandworkWork(Recipe("forged_sword"), Rules, Seed);
        after.CompletePhase(100);
        after.CompletePhase(100);
        Assert.Equal(new HandworkOutcome(true, ItemGrade.Common, null, 10), after.Abandon());
    }

    [Fact]
    public void AWorkIsFinishedOnlyAfterEveryPhase_AndOnlyForARecipeWithHandwork()
    {
        var work = new HandworkWork(Recipe("forged_sword"), Rules, Seed);
        work.CompletePhase(100);

        Assert.Throws<InvalidOperationException>(work.Finish);
        Assert.Throws<ArgumentException>(() => new HandworkWork(Recipe("greater_healing_potion") with { Handwork = null }, Rules, Seed));
    }

    private static void Press(SmeltBellows bellows, int times)
    {
        for (var press = 0; press < times; press++)
        {
            bellows.Press();
        }
    }

    private static RecipeDef Recipe(string id) => Content.Recipes.Get(new RecipeId(id));

    private static RecipeDef TestRecipe(IReadOnlyList<HandworkPhaseDef> phases, int ore, int other) =>
        new(new RecipeId("test_blade"), new StructureId("forge"), new JobId("blacksmith"), "weapons",
            [new RecipeItem(Ore, ore), new RecipeItem(new ItemId("test_coal"), other)], new RecipeItem(new ItemId("test_blade"), 1), new HandworkDef(phases));

    private static ContentDb RealContent()
    {
        var result = ContentLoader.Load(new DirectoryContentSource(RepositoryPaths.GameData));
        Assert.True(result.IsSuccess, string.Join("\n", result.Errors));
        return result.Value;
    }
}
