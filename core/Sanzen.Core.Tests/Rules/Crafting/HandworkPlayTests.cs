using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Definitions.Handwork;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Rules.Crafting;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Rules.Crafting;

// SNZ-276, MINIGIOCO_FABBRO §2-§3: il lavoro a mano come lo gioca chi sta alla Fucina, fase per fase, col tempo che passa e coi due comandi
// (Lavora e i quattro segni). Coi numeri veri di parametri.json e le ricette vere: i gesti giudicati qui sono quelli che l'ospite rifà
// (HandworkRules.ScoreOf) e ogni fase giocata dura almeno il minimo che l'ospite controlla (HandworkRules.LeastSeconds).
public class HandworkPlayTests
{
    private const double Frame = 1.0 / 60.0;
    private static readonly ContentDb Content = RealContent();
    private static readonly HandworkRules Rules = new(Content.Parameters.Crafting);
    private static readonly HandworkParametersView Numbers = new(Content.Parameters.Crafting.Handwork);

    [Fact]
    public void BeforeBeginningAPhaseNothingMoves_AndThePhasesComeInTheOrderOfTheRecipe()
    {
        var play = new HandworkPlay(Rules, Recipe("forged_sword"), 7);

        Assert.Equal(4, play.PhaseCount);
        Assert.Equal((0, HandworkPlayState.Ready, HandworkStation.Forge, HandworkPose.Bellows), (play.PhaseIndex, play.State, play.Station, play.Pose));
        play.Press();
        play.Advance(3.0);
        Assert.Equal((HandworkPlayState.Ready, 0.0), (play.State, play.Heat));
        Assert.False(play.TryTakeGesture(out _, out _));

        Assert.Equal(HandworkMoment.Bellows, play.Coming);
        play.Begin();
        Assert.Equal((HandworkPlayState.Playing, HandworkMoment.Notice, HandworkMoment.Bellows), (play.State, play.Moment, play.Coming));
        Run(play, Numbers.NoticeSeconds);
        Assert.Equal((HandworkMoment.Bellows, HandworkMoment.None), (play.Moment, play.Coming));
    }

    // SNZ-338: ogni fase comincia con l'avviso di che cosa viene; per noticeSeconds Lavora e i segni non contano.
    [Theory]
    [InlineData("forged_sword")]
    [InlineData("reinforced_bow")]
    [InlineData("iron_helmet")]
    public void EveryPhaseBeginsWithANotice_WhereNoCommandCounts(string recipeId)
    {
        var recipe = Recipe(recipeId);
        var play = new HandworkPlay(Rules, recipe, 5);
        HandworkMoment[] firsts = [.. recipe.Handwork!.Phases.Select(phase => phase switch
        {
            SmeltPhaseDef => HandworkMoment.Bellows,
            HammerPhaseDef => HandworkMoment.Ring,
            QuenchPhaseDef => HandworkMoment.Cool,
            _ => HandworkMoment.Prompt,
        })];
        for (var index = 0; index < firsts.Length; index++)
        {
            while (play.TryTakeGesture(out _, out _))
            {
            }

            play.Begin();
            Assert.Equal((HandworkMoment.Notice, firsts[index]), (play.Moment, play.Coming));
            Run(play, Numbers.NoticeSeconds / 2);
            play.Press();
            for (var sign = 0; sign < 4; sign++)
            {
                play.PressSign((SequenceSign)sign);
            }

            Run(play, Numbers.NoticeSeconds / 2);
            play.Release();
            Assert.Equal((firsts[index], 0, false, 0.0), (play.Moment, play.Done, play.IsHolding, play.Phase is SmeltPhaseDef ? play.Heat : 0.0));
            Assert.False(play.TryTakeGesture(out _, out _));
            PlayWell(play);
            play.Next();
        }
    }

    // SNZ-338 (la persona, 18/12): finito il mantice non si passa subito alla colata. C'è l'avviso, con la posa della colata (la vista va sul
    // crogiolo); un clic per la fiamma che cade nell'avviso, anche tenuto giù oltre, non versa: la colata parte solo con una pressione nuova.
    [Fact]
    public void AfterTheBellows_ANoticeComesFirst_AndOnlyANewPressPours()
    {
        var play = Begun("forged_sword");
        Run(play, Numbers.BellowsSeconds + 0.001);
        Assert.Equal((HandworkMoment.Notice, HandworkMoment.Pour, HandworkPose.Pour), (play.Moment, play.Coming, play.Pose));
        play.Press();
        Run(play, Numbers.NoticeSeconds);
        Assert.Equal((HandworkMoment.Pour, false, 0.0), (play.Moment, play.IsHolding, play.PourLevel));
        Run(play, 0.5);
        play.Release();
        Assert.Equal((HandworkMoment.Pour, 0.0), (play.Moment, play.PourLevel));
        play.Press();
        Run(play, 2.4);
        play.Release();
        Assert.Equal(HandworkHit.Perfect, play.Report!.Hits[0]);
    }

    // §3.1-§3.4 giocati bene: ogni gesto è perfetto e ogni fase dura almeno il minimo che controlla l'ospite.
    [Theory]
    [InlineData("forged_sword")]
    [InlineData("reinforced_bow")]
    [InlineData("iron_breastplate")]
    [InlineData("iron_helmet")]
    public void APerfectPlay_GivesPerfectGestures_InPhasesNoShorterThanTheHostAccepts(string recipeId)
    {
        var recipe = Recipe(recipeId);
        var play = new HandworkPlay(Rules, recipe, 12345);
        var phases = recipe.Handwork!.Phases;
        for (var index = 0; index < phases.Count; index++)
        {
            Assert.Equal(index, play.PhaseIndex);
            play.Begin();
            var seconds = PlayWell(play);
            Assert.Equal(HandworkPlayState.Over, play.State);
            var report = play.Report!;
            Assert.All(report.Hits, hit => Assert.Equal(HandworkHit.Perfect, hit));
            Assert.NotNull(Rules.ScoreOf(phases[index], report));
            Assert.True(seconds + 1e-6 >= Rules.LeastSeconds(phases[index], report), $"{phases[index].TypeName}: {seconds} s, ne servono {Rules.LeastSeconds(phases[index], report)}");
            play.Next();
        }

        Assert.Equal(HandworkPlayState.Done, play.State);
    }

    [Fact]
    public void TheSmelt_CountsTheBellowsInTheBand_ThenPoursWhileHeld_AndIsJudgedAtTheRelease()
    {
        var play = Begun("forged_sword");
        Run(play, 1.0);
        Assert.Equal((HandworkMoment.Bellows, BellowsHeat.Cold), (play.Moment, play.HeatState));
        Press(play, 5);
        Assert.Equal(0.60, play.Heat, 6);
        Assert.Equal(BellowsHeat.Right, play.HeatState);
        Assert.True(play.TryTakeGesture(out var gesture, out _));
        Assert.Equal(HandworkGesture.Bellows, gesture);

        Run(play, Numbers.BellowsSeconds + Numbers.NoticeSeconds);
        Assert.Equal(HandworkMoment.Pour, play.Moment);
        Assert.Equal(0.0, play.PourLevel);

        // Un pulsante tenuto giù dal mantice non versa: serve una pressione nuova.
        play.Press();
        Run(play, 2.4);
        Assert.Equal(0.96, play.PourLevel, 2);
        play.Release();
        Assert.Equal(HandworkPlayState.Over, play.State);
        Assert.Equal(HandworkHit.Perfect, play.Report!.Hits[0]);
        Assert.True(play.Report.Seconds > 0.0);
        Assert.Equal(HandworkPiece.Raw, play.Piece);
        Assert.Equal((HandworkGesture.Pour, HandworkHit.Perfect), LastGesture(play));
    }

    [Fact]
    public void ThePour_NeverStarted_OrHeldTooLong_IsAMiss()
    {
        var never = Begun("forged_sword");
        Run(never, Numbers.BellowsSeconds + Numbers.NoticeSeconds + Numbers.PourSeconds + 0.1);
        Assert.Equal(HandworkPlayState.Over, never.State);
        Assert.Equal(HandworkHit.Miss, never.Report!.Hits[0]);

        var spilled = Begun("forged_sword");
        Run(spilled, Numbers.BellowsSeconds + Numbers.NoticeSeconds + 0.1);
        spilled.Press();
        Run(spilled, Numbers.PourSeconds + 0.1);
        Assert.Equal(HandworkPlayState.Over, spilled.State);
        Assert.Equal(HandworkHit.Miss, spilled.Report!.Hits[0]);
    }

    // §3.2: un anello alla volta; il colpo quando tocca il segno, poi la pausa; l'anello passato senza colpo è fuori, e un colpo nella pausa
    // non conta.
    [Fact]
    public void TheHammer_JudgesEachStrikeAgainstItsRing_AndTheRingPassedIsAMiss()
    {
        var play = AtPhase("forged_sword", 1);
        Assert.Equal((HandworkStation.Anvil, HandworkPose.Hammer, HandworkPiece.Raw), (play.Station, play.Pose, play.Piece));
        Begin(play);
        Assert.Equal((HandworkMoment.Ring, 8, 0, 1.0), (play.Moment, play.Count, play.Done, play.RingLeft));

        Run(play, Numbers.RingSeconds - 0.12);
        play.Press();
        Assert.Equal((HandworkGesture.Strike, HandworkHit.Good), LastGesture(play));
        Assert.Equal((HandworkMoment.Rest, 1), (play.Moment, play.Done));
        play.Press();
        Assert.Equal(1, play.Done);

        Run(play, Numbers.HammerPause + Numbers.RingSeconds + Numbers.HammerGood + 0.05);
        Assert.Equal(2, play.Done);
        Assert.Equal(HandworkHit.Miss, play.LastHit);
        Assert.False(play.TryTakeGesture(out _, out _));

        for (var strike = 2; strike < 8; strike++)
        {
            Run(play, play.Moment == HandworkMoment.Rest ? Numbers.HammerPause - play.MomentSeconds + 1e-6 : 0);
            Run(play, Numbers.RingSeconds - play.MomentSeconds);
            play.Press();
        }

        Assert.Equal(HandworkPlayState.Over, play.State);
        Assert.Equal([HandworkHit.Good, HandworkHit.Miss, .. Enumerable.Repeat(HandworkHit.Perfect, 6)], play.Report!.Hits);
        Assert.Equal(HandworkPiece.Straw, play.Piece);
    }

    // §3.2: il pezzo cambia forma coi colpi buoni, dal lingotto alla forma finita, in tanti stadi quanti dice la ricetta.
    [Fact]
    public void ThePieceChangesShapeWithTheGoodStrikes()
    {
        var play = AtPhase("forged_sword", 1);
        Begin(play);
        var pieces = new List<HandworkPiece> { play.Piece };
        while (play.State == HandworkPlayState.Playing)
        {
            Run(play, play.Moment == HandworkMoment.Rest ? Numbers.HammerPause - play.MomentSeconds + 1e-6 : 0);
            Run(play, Numbers.RingSeconds - play.MomentSeconds);
            play.Press();
            pieces.Add(play.Piece);
        }

        Assert.Equal(HandworkPiece.Raw, pieces[0]);
        Assert.Contains(HandworkPiece.Hot, pieces);
        Assert.Equal(HandworkPiece.Straw, pieces[^1]);
        Assert.Equal(pieces.OrderBy(piece => piece), pieces);
    }

    // §3.3: il pezzo si raffredda; l'immersione si giudica sul colore, poi si tiene giù finché il vapore si ferma.
    [Fact]
    public void TheQuench_JudgesTheDipOnTheColour_AndCountsTheHold()
    {
        var play = AtPhase("forged_sword", 2);
        Assert.Equal((HandworkStation.Tub, HandworkPose.Quench), (play.Station, play.Pose));
        Begin(play);
        Assert.Equal(HandworkMoment.Cool, play.Moment);
        Run(play, Numbers.StrawSeconds);
        Assert.Equal(Numbers.StrawSeconds, play.CooledSeconds, 6);
        play.Press();
        Assert.Equal((HandworkMoment.Steam, true), (play.Moment, play.IsDipped));
        Assert.Equal((HandworkGesture.Dip, HandworkHit.Perfect), LastGesture(play));
        Run(play, 0.5);
        play.Release();
        Assert.Equal(HandworkPlayState.Over, play.State);
        Assert.Equal(HandworkHit.Perfect, play.Report!.Hits[0]);
        Assert.Equal(0.5, play.Report.Seconds, 2);
        Assert.Equal(HandworkPiece.Tempered, play.Piece);
        Assert.Equal(85, Rules.ScoreOf(Recipe("forged_sword").Handwork!.Phases[2], play.Report));

        var early = AtPhase("forged_sword", 2);
        Begin(early);
        Run(early, 0.5);
        early.Press();
        Run(early, Numbers.HoldSeconds + 0.1);
        Assert.Equal(HandworkPlayState.Over, early.State);
        Assert.Equal(HandworkHit.Miss, early.Report!.Hits[0]);
        Assert.Equal(Numbers.HoldSeconds, early.Report.Seconds, 1);

        var never = AtPhase("forged_sword", 2);
        Begin(never);
        Run(never, Numbers.CoolSeconds + 0.1);
        Assert.Equal(HandworkPlayState.Over, never.State);
        Assert.Equal((HandworkHit.Miss, 0.0), (never.Report!.Hits[0], never.Report.Seconds));
    }

    // §3.4: i segni sono quelli del seme dell'ospite; il segno sbagliato o la barra vuota sono fuori, e Lavora qui non fa niente.
    [Fact]
    public void TheSequence_ShowsTheSignsOfTheSeed_AndJudgesEachPress()
    {
        var recipe = Recipe("forged_sword");
        var phase = (SequencePhaseDef)recipe.Handwork!.Phases[3];
        var signs = HandworkRules.SignsOf(phase, 99);
        var play = AtPhase("forged_sword", 3, 99);
        Assert.Equal((HandworkStation.Grindstone, HandworkPose.Grind), (play.Station, play.Pose));
        Begin(play);
        Assert.Equal((HandworkMoment.Prompt, signs[0], 1.0), (play.Moment, play.Sign, play.BarLeft));

        play.Press();
        Assert.Equal(0, play.Done);
        play.PressSign(Other(signs[0]));
        Assert.Equal((HandworkGesture.Sign, HandworkHit.Miss), LastGesture(play));
        Run(play, Numbers.PromptPause + 1e-6);
        Assert.Equal(signs[1], play.Sign);
        Run(play, Numbers.PromptSeconds * 0.75);
        play.PressSign(signs[1]);
        Assert.Equal(HandworkHit.Good, play.LastHit);
        Run(play, Numbers.PromptPause + Numbers.PromptSeconds + 0.05);
        Assert.Equal((3, HandworkHit.Miss), (play.Done, play.LastHit));

        Assert.Equal(new[] { HandworkStation.Anvil, HandworkStation.Bench }, new[] { "iron_helmet", "reinforced_bow" }.Select(id => HandworkPlay.StationOf(Recipe(id).Handwork!.Phases[^1])));
    }

    [Fact]
    public void TheGesturesWaitInOrder_UntilTaken()
    {
        var play = Begun("forged_sword");
        Press(play, 3);
        var taken = 0;
        while (play.TryTakeGesture(out var gesture, out _))
        {
            Assert.Equal(HandworkGesture.Bellows, gesture);
            taken++;
        }

        Assert.Equal(3, taken);
    }

    // SNZ-377, la barra degli step: la qualità fin qui è la media pesata dei punteggi delle fasi finite, gli stessi che rifà chi decide;
    // prima della fine della prima fase non c'è.
    [Fact]
    public void TheQualitySoFar_IsTheWeightedScoreOfThePhasesDone_AsTheHostCountsThem()
    {
        var recipe = Recipe("forged_sword");
        var play = new HandworkPlay(Rules, recipe, 3);
        Assert.Null(play.Quality);
        Assert.Empty(play.Scores);

        var reports = new List<int>();
        for (var phase = 0; phase < play.PhaseCount; phase++)
        {
            play.Begin();
            if (phase == 1)
            {
                // La martellatura giocata male: nessun colpo, tutti fuori.
                while (play.State == HandworkPlayState.Playing)
                {
                    play.Advance(Frame);
                }
            }
            else
            {
                PlayWell(play);
            }

            reports.Add(Rules.ScoreOf(play.Phase!, play.Report!)!.Value);
            Assert.Equal(reports, play.Scores);
            Assert.Equal(Rules.QualityOf(recipe.Handwork!, reports), play.Quality);
            play.Next();
        }

        Assert.Equal(Rules.TotalScore(recipe.Handwork!, reports), play.Quality);
        Assert.True(play.Quality < 100);
    }

    // Gioca la fase in corso senza sbagliare, a 60 fotogrammi al secondo; dice quanti secondi è durata.
    private static double PlayWell(HandworkPlay play)
    {
        var seconds = 0.0;
        void Step(double time)
        {
            play.Advance(time);
            seconds += time;
        }

        while (play.State == HandworkPlayState.Playing)
        {
            switch (play.Moment)
            {
                case HandworkMoment.Bellows:
                    if (play.Heat < 0.58)
                    {
                        play.Press();
                    }

                    Step(Frame);
                    break;
                case HandworkMoment.Pour:
                    play.Press();
                    Step(0.96 / Numbers.PourPerSecond);
                    play.Release();
                    break;
                case HandworkMoment.Ring:
                    Step(Math.Max(0, Numbers.RingSeconds - play.MomentSeconds));
                    play.Press();
                    break;
                case HandworkMoment.Cool:
                    Step(Math.Max(0, Numbers.StrawSeconds - play.CooledSeconds));
                    play.Press();
                    break;
                case HandworkMoment.Steam:
                    Step(Numbers.HoldSeconds + Frame);
                    break;
                case HandworkMoment.Prompt:
                    Step(Frame);
                    play.PressSign(play.Sign!.Value);
                    break;
                default:
                    Step(Frame);
                    break;
            }
        }

        return seconds;
    }

    private static void Run(HandworkPlay play, double seconds)
    {
        for (var left = seconds; left > 1e-12; left -= Frame)
        {
            play.Advance(Math.Min(Frame, left));
        }
    }

    private static void Press(HandworkPlay play, int times)
    {
        for (var press = 0; press < times; press++)
        {
            play.Press();
            play.Release();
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

    private static SequenceSign Other(SequenceSign sign) => (SequenceSign)(((int)sign + 1) % 4);

    private static HandworkPlay Begun(string recipe)
    {
        var play = new HandworkPlay(Rules, Recipe(recipe), 1);
        Begin(play);
        return play;
    }

    // Comincia la fase e lascia passare l'avviso (SNZ-338).
    private static void Begin(HandworkPlay play)
    {
        play.Begin();
        Run(play, Numbers.NoticeSeconds);
    }

    // Le fasi prima di quella data giocate bene, e la fase data pronta da cominciare.
    private static HandworkPlay AtPhase(string recipe, int phase, long seed = 1)
    {
        var play = new HandworkPlay(Rules, Recipe(recipe), seed);
        while (play.PhaseIndex < phase)
        {
            play.Begin();
            PlayWell(play);
            play.Next();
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

    // I numeri del lavoro, coi nomi corti delle prove.
    private sealed record HandworkParametersView(Sanzen.Core.Data.Parameters.HandworkParameters Handwork)
    {
        public double NoticeSeconds => Handwork.NoticeSeconds;

        public double BellowsSeconds => Handwork.Smelt.BellowsSeconds;

        public double PourSeconds => Handwork.Smelt.PourSeconds;

        public double PourPerSecond => Handwork.Smelt.PourPerSecond;

        public double RingSeconds => Handwork.Hammer.RingSeconds;

        public double HammerPause => Handwork.Hammer.PauseSeconds;

        public double HammerGood => Handwork.Hammer.Good;

        public double CoolSeconds => Handwork.Quench.CoolSeconds;

        public double StrawSeconds => Handwork.Quench.StrawSeconds;

        public double HoldSeconds => Handwork.Quench.HoldSeconds;

        public double PromptSeconds => Handwork.Sequence.PromptSeconds;

        public double PromptPause => Handwork.Sequence.PauseSeconds;
    }
}
