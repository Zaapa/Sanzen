using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Definitions.Handwork;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Rules.Crafting;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Rules.Crafting;

// SNZ-284, MINIGIOCO_ALCHIMISTA §3: il lavoro a mano come lo gioca chi sta al Laboratorio, il mortaio, il calderone e l'alambicco, col tempo
// che passa, con Lavora e con la mescolata. Coi numeri veri di parametri.json e le pozioni vere: i gesti giudicati qui sono quelli che
// l'ospite rifà (HandworkRules.ScoreOf) e ogni fase giocata dura almeno il minimo che l'ospite controlla (HandworkRules.LeastSeconds).
public class AlchemyHandworkPlayTests
{
    private const double Frame = 1.0 / 60.0;
    private static readonly ContentDb Content = RealContent();
    private static readonly HandworkRules Rules = new(Content.Parameters.Crafting);
    private static readonly Sanzen.Core.Data.Parameters.HandworkParameters Numbers = Content.Parameters.Crafting.Handwork;

    [Theory]
    [InlineData("greater_healing_potion")]
    [InlineData("vigor_potion")]
    public void ThePotionsGoFromTheMortarToTheCauldronToTheAlembic_EachWithItsNotice(string recipe)
    {
        var play = new HandworkPlay(Rules, Recipe(recipe), 3);
        (HandworkStation, HandworkPose, HandworkMoment)[] wanted =
        [
            (HandworkStation.Mortar, HandworkPose.Pestle, HandworkMoment.Beat),
            (HandworkStation.Cauldron, HandworkPose.Stir, HandworkMoment.Brew),
            (HandworkStation.Alembic, HandworkPose.Distill, HandworkMoment.Drip),
        ];
        Assert.Equal(3, play.PhaseCount);
        for (var index = 0; index < wanted.Length; index++)
        {
            Assert.Equal(wanted[index], (play.Station, play.Pose, play.Coming));
            play.Begin();
            Assert.Equal((HandworkMoment.Notice, wanted[index].Item3), (play.Moment, play.Coming));
            Run(play, Numbers.NoticeSeconds / 2);
            play.Press();
            play.Release();
            play.Stir(5);
            play.StirKey(0);
            play.StirKey(1);
            Run(play, Numbers.NoticeSeconds / 2);
            // SNZ-377: il fuoco del calderone si tiene da sé al centro della fascia del suo stadio.
            var fire = play.Phase is BrewPhaseDef ? Numbers.Brew.Bands.Of(play.StageHeat).Average() : 0.0;
            Assert.Equal((wanted[index].Item3, 0, 0.0), (play.Moment, play.Done, play.StirRate));
            Assert.Equal(fire, play.Heat, 9);
            PlayWell(play);
            play.Next();
        }

        Assert.Equal(HandworkPlayState.Done, play.State);
    }

    // §3.1: il pestello batte a cadenza fissa; Lavora sul battito è perfetto, le erbe passano dalle foglie alla polvere, e alla fine si versano
    // nel calderone da sole. Il resoconto vale 100 per chi decide, e la fase dura almeno il suo minimo.
    [Fact]
    public void AtTheMortar_PressingOnEveryBeatIsPerfect_TheHerbsTurnToPowder_AndTheyArePouredByThemselves()
    {
        var play = Begun("greater_healing_potion");
        var grind = (GrindPhaseDef)play.Phase!;
        var beat = Numbers.Grind.BeatSeconds;
        var seconds = 0.0;
        Assert.Equal(1.0, play.BeatLeft, 6);
        for (var index = 1; index <= grind.Beats; index++)
        {
            Run(play, (index * beat) - play.MomentSeconds);
            seconds = (index * beat) + Numbers.NoticeSeconds;
            Assert.True(play.BeatLeft < 0.05, $"al battito {index} il cerchio è a {play.BeatLeft}");
            play.Press();
            Assert.True(play.TryTakeGesture(out var gesture, out var hit));
            Assert.Equal((HandworkGesture.Beat, HandworkHit.Perfect), (gesture, hit));
        }

        // All'ultimo battito le erbe si versano: chi guarda vede il versamento.
        Assert.Equal((HandworkGesture.Pour, HandworkHit.Perfect), LastGesture(play));
        Assert.Equal((HandworkMoment.Tip, Numbers.Grind.Stages - 1, grind.Beats), (play.Moment, play.HerbStage, play.Done));
        Run(play, Numbers.Grind.PourSeconds);
        seconds += Numbers.Grind.PourSeconds;
        Assert.Equal(HandworkPlayState.Over, play.State);
        Assert.Equal(100, Rules.ScoreOf(grind, play.Report!));
        Assert.True(seconds >= Rules.LeastSeconds(grind, play.Report!));
    }

    // §3.1: premere lontano dal battito è fuori (uno schizzo); la seconda pressione nello stesso battito è solo uno schizzo; un battito senza
    // pressione è perso, senza schizzo.
    [Fact]
    public void AtTheMortar_AnEarlyPressSplashes_ASecondOneOnlySplashes_AndAMissedBeatIsLostSilently()
    {
        var play = Begun("vigor_potion");
        var beat = Numbers.Grind.BeatSeconds;
        Run(play, beat - (Numbers.Grind.Good * 2));
        play.Press();
        Assert.Equal((HandworkGesture.Beat, HandworkHit.Miss), LastGesture(play));
        play.Press();
        Assert.Equal((HandworkGesture.Beat, HandworkHit.Miss), LastGesture(play));
        Assert.Equal((1, HandworkHit.Miss), (play.Done, play.LastHit));

        Run(play, (2 * beat) + Numbers.Grind.Good + Frame - play.MomentSeconds);
        Assert.Equal((2, HandworkHit.Miss, 0), (play.Done, play.LastHit, play.HerbStage));
        Assert.False(play.TryTakeGesture(out _, out _));

        Run(play, (3 * beat) + (Numbers.Grind.Perfect * 1.5) - play.MomentSeconds);
        play.Press();
        Assert.Equal((HandworkGesture.Beat, HandworkHit.Good), LastGesture(play));
    }

    // §3.2: Lavora scalda (il soffietto), il termometro scende da solo; la mescolata in cerchio, col mouse o coi tasti presi in giro, ha la sua
    // velocità. Tenuti tutti e due nella fascia per tutti gli stadi, il calderone vale quasi 100 e dura i suoi stadi.
    [Fact]
    public void AtTheCauldron_StirringInCirclesWithTheFire_ScoresNearlyFull_AndTheStageChanges()
    {
        var play = AtPhase("greater_healing_potion", 1);
        play.Begin();
        Run(play, Numbers.NoticeSeconds);
        var brew = (BrewPhaseDef)play.Phase!;
        Assert.Equal((0, 2, BrewHeat.Low), (play.Stage, play.StageCount, play.StageHeat));

        // SNZ-377: Lavora al calderone non fa niente; il fuoco si tiene da sé.
        play.Press();
        Assert.False(play.TryTakeGesture(out _, out _));
        var stages = new HashSet<int>();
        var seconds = 0.0;
        while (play.State == HandworkPlayState.Playing)
        {
            Assert.Equal(BellowsHeat.Right, play.HeatState);
            play.Stir((play.StirBand[0] + play.StirBand[1]) / 2 * Frame);
            play.Advance(Frame);
            seconds += Frame;
            stages.Add(play.Stage);
        }

        Assert.Equal([0, 1], stages.Order());
        var score = Rules.ScoreOf(brew, play.Report!);
        Assert.InRange(score ?? 0, 90, 100);
        Assert.True(play.Report!.StirSeconds > 0.8 * Rules.BrewSeconds(brew), $"mescolata nella fascia {play.Report.StirSeconds} s");
        Assert.True(seconds + 1e-6 >= Rules.LeastSeconds(brew, play.Report));
    }

    // SNZ-377: ogni giro di mescolata è un gesto (il mestolo che gira, anche per chi guarda); senza girare, nessun gesto.
    [Fact]
    public void AtTheCauldron_EveryTurnIsAGesture_AndWithoutStirringThereIsNone()
    {
        var play = AtPhase("greater_healing_potion", 1);
        play.Begin();
        Run(play, Numbers.NoticeSeconds);
        while (play.TryTakeGesture(out _, out _))
        {
        }

        Run(play, 3);
        Assert.False(play.TryTakeGesture(out _, out _));

        for (var frame = 0; frame < 48; frame++)
        {
            play.Stir(0.0625);
            play.Advance(Frame);
        }

        var gestures = new List<(HandworkGesture Gesture, HandworkHit Hit)>();
        while (play.TryTakeGesture(out var gesture, out var hit))
        {
            gestures.Add((gesture, hit));
        }

        Assert.Equal(3, gestures.Count);
        Assert.All(gestures, one => Assert.Equal(HandworkGesture.Bellows, one.Gesture));
    }

    // §2: coi tasti, ognuno dopo il precedente in senso orario (W D S A) è un quarto di giro: quattro al secondo sono un giro al secondo, nella
    // fascia; due tasti opposti avanti e indietro non girano.
    [Fact]
    public void AtTheCauldron_WdsaInCircleStirs_AndBackAndForthDoesNot()
    {
        var play = AtPhase("greater_healing_potion", 1);
        play.Begin();
        Run(play, Numbers.NoticeSeconds);
        // Col fuoco dolce del primo stadio: tre quarti di giro al secondo.
        for (var key = 0; key < 12; key++)
        {
            play.StirKey(key % 4);
            Run(play, 1.0 / 3);
        }

        Assert.Equal(BrewStir.Right, play.StirState);
        Assert.InRange(play.StirRate, play.StirBand[0], play.StirBand[1]);

        for (var key = 0; key < 16; key++)
        {
            play.StirKey(key % 2 * 2);
            Run(play, 0.25);
        }

        Assert.Equal(BrewStir.Slow, play.StirState);
        play.Stir(10);
        Run(play, Frame);
        Assert.Equal(BrewStir.Fast, play.StirState);
    }

    // §3.3: le gocce torbide (la testa, dal seme), limpide (il cuore), torbide (la coda). La boccetta sotto il becco quando si fanno limpide e via
    // quando tornano torbide, poi l'avviso, poi si tiene Lavora fino alla linea: tutto perfetto, 100, e alla fine la boccetta si tappa.
    [Fact]
    public void AtTheAlembic_CuttingOnTheChangesAndFillingToTheLine_IsPerfect_AndTheBottleIsCorked()
    {
        var play = AtPhase("greater_healing_potion", 2, seed: 11);
        play.Begin();
        Run(play, Numbers.NoticeSeconds);
        var distill = (DistillPhaseDef)play.Phase!;
        var head = Rules.HeadSecondsOf(11);
        var heartEnd = head + Numbers.Distill.HeartSeconds;
        Assert.Equal((HandworkMoment.Drip, DistillDrops.Head, false), (play.Moment, play.Drops, play.IsBottled));
        Run(play, head + 0.1 - play.MomentSeconds);
        Assert.Equal(DistillDrops.Heart, play.Drops);
        play.Press();
        Assert.Equal((HandworkGesture.Cut, HandworkHit.Perfect), LastGesture(play));
        Assert.True(play.IsBottled);
        Run(play, heartEnd + 0.1 - play.MomentSeconds);
        Assert.Equal(DistillDrops.Tail, play.Drops);
        play.Press();
        Assert.Equal((HandworkGesture.Cut, HandworkHit.Perfect), LastGesture(play));
        Assert.Equal((HandworkMoment.Notice, HandworkMoment.Fill, false), (play.Moment, play.Coming, play.IsBottled));

        // Nell'avviso Lavora non conta: il clic del taglio tenuto giù non riempie.
        play.Press();
        Run(play, Numbers.NoticeSeconds);
        Assert.Equal((HandworkMoment.Fill, false, 0.0), (play.Moment, play.IsHolding, play.FillLevel));
        play.Release();
        play.Press();
        Assert.True(play.IsBottled);
        Run(play, 0.95 / Numbers.Distill.FillPerSecond);
        play.Release();
        Assert.Equal((HandworkGesture.Fill, HandworkHit.Perfect), LastGesture(play));
        Assert.Equal((HandworkPlayState.Over, HandworkPose.Cork), (play.State, play.Pose));
        Assert.Equal(100, Rules.ScoreOf(distill, play.Report!));
        Assert.True(head + Numbers.Distill.HeartSeconds + (0.95 / Numbers.Distill.FillPerSecond) >= Rules.LeastSeconds(distill, play.Report!));
    }

    // §3.3: senza premere mai, i due tagli sono fuori (il secondo dopo cutTimeout) e la boccetta non riempita è fuori; tenuta oltre la linea
    // trabocca, fuori anche lei.
    [Fact]
    public void AtTheAlembic_DoingNothingIsOffEverywhere_AndOverfillingSpills()
    {
        var play = AtPhase("vigor_potion", 2, seed: 4);
        play.Begin();
        Run(play, Numbers.NoticeSeconds + 4 + Numbers.Distill.HeartSeconds + Numbers.Distill.CutTimeout + Numbers.NoticeSeconds + Numbers.Distill.CutTimeout + 0.1);
        Assert.Equal(HandworkPlayState.Over, play.State);
        Assert.Equal([HandworkHit.Miss, HandworkHit.Miss, HandworkHit.Miss], play.Report!.Hits);

        var again = AtPhase("vigor_potion", 2, seed: 4);
        again.Begin();
        Run(again, Numbers.NoticeSeconds + 4 + Numbers.Distill.HeartSeconds + Numbers.Distill.CutTimeout + Numbers.NoticeSeconds + 0.1);
        Assert.Equal(HandworkMoment.Fill, again.Moment);
        again.Press();
        Run(again, 1.5 / Numbers.Distill.FillPerSecond);
        Assert.Equal(HandworkPlayState.Over, again.State);
        Assert.Equal(HandworkHit.Miss, again.Report!.Hits[2]);
        Assert.True(again.FillLevel > 1);
    }

    [Theory]
    [InlineData(0.0, Math.PI / 2, 0.25)]
    [InlineData(Math.PI / 2, 0.0, -0.25)]
    [InlineData(3.0, -3.0, 0.0447)]
    [InlineData(0.0, Math.PI, 0.0)]
    public void StirTurns_AreTheShortWayBetweenTwoDirections_AndNothingForAJump(double from, double to, double turns) =>
        Assert.Equal(turns, StirTurns.Between(from, to, Math.PI * 0.75), 3);

    [Theory]
    [InlineData(-1, 0, 0.0)]
    [InlineData(0, 1, 0.25)]
    [InlineData(3, 0, 0.25)]
    [InlineData(1, 0, -0.25)]
    [InlineData(0, 2, 0.0)]
    [InlineData(2, 2, 0.0)]
    public void StirTurns_OfTheFourKeys_AreQuartersInCircle(int last, int key, double turns) =>
        Assert.Equal(turns, StirTurns.OfKeys(last, key));

    // Gioca la fase in corso senza sbagliare, a 60 fotogrammi al secondo.
    private static void PlayWell(HandworkPlay play)
    {
        while (play.State == HandworkPlayState.Playing)
        {
            switch (play.Moment)
            {
                case HandworkMoment.Beat when play.BeatLeft < Frame / Numbers.Grind.BeatSeconds:
                    play.Press();
                    break;
                case HandworkMoment.Brew:
                    var band = Numbers.Brew.Bands.Of(play.StageHeat);
                    if (play.Heat < (band[0] + band[1]) / 2)
                    {
                        play.Press();
                    }

                    play.Stir(1.1 * Frame);
                    break;
                case HandworkMoment.Drip when (play.Drops == DistillDrops.Heart && !play.IsBottled) || (play.Drops == DistillDrops.Tail && play.IsBottled):
                    play.Press();
                    break;
                case HandworkMoment.Fill when !play.IsHolding:
                    play.Press();
                    break;
                case HandworkMoment.Fill when play.FillLevel >= 0.95:
                    play.Release();
                    break;
            }

            play.Advance(Frame);
        }
    }

    private static void Run(HandworkPlay play, double seconds)
    {
        for (var left = seconds; left > 1e-12; left -= Frame)
        {
            play.Advance(Math.Min(Frame, left));
        }
    }

    private static (HandworkGesture, HandworkHit) LastGesture(HandworkPlay play)
    {
        (HandworkGesture, HandworkHit)? last = null;
        while (play.TryTakeGesture(out var gesture, out var hit))
        {
            last = (gesture, hit);
        }

        Assert.NotNull(last);
        return last.Value;
    }

    private static HandworkPlay Begun(string recipe)
    {
        var play = new HandworkPlay(Rules, Recipe(recipe), 1);
        play.Begin();
        Run(play, Numbers.NoticeSeconds);
        return play;
    }

    private static HandworkPlay AtPhase(string recipe, int phase, long seed = 1)
    {
        var play = new HandworkPlay(Rules, Recipe(recipe), seed);
        while (play.PhaseIndex < phase)
        {
            play.Begin();
            PlayWell(play);
            play.Next();
        }

        while (play.TryTakeGesture(out _, out _))
        {
        }

        return play;
    }

    private static RecipeDef Recipe(string id) => Content.Recipes.Get(new RecipeId(id));

    private static ContentDb RealContent()
    {
        var result = ContentLoader.Load(new DirectoryContentSource(RepositoryPaths.GameData));
        Assert.True(result.IsSuccess, string.Join("\n", result.Errors));
        return result.Value;
    }
}
