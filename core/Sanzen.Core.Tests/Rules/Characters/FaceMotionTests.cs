using Sanzen.Core.Common;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Models;
using Sanzen.Core.Net.Protocol;
using Sanzen.Core.Rules.Characters;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Rules.Characters;

/// <summary>SNZ-147: che faccia ha un personaggio nel tempo, che cosa l'ospite accetta, i colori della faccia e i dati veri.</summary>
public sealed class FaceMotionTests
{
    private const double Frame = 1.0 / 60;
    private static readonly ContentDb Content = ContentLoader.Load(new DirectoryContentSource(RepositoryPaths.GameData)).Value;
    private static readonly ExpressionId Happy = new("happy");
    private static readonly ExpressionId Sad = new("sad");
    private static readonly ExpressionId Angry = new("angry");

    [Fact]
    public void ATimedExpression_GivesWayToTheOneBefore_WithItsLook()
    {
        var face = Create();
        Assert.True(face.Show(Sad, look: FaceLook.Left));
        Assert.True(face.Show(Happy, 10, FaceLook.Right));
        Assert.True(face.Show(Angry, 2));

        Assert.Equal((Angry, FaceLook.Ahead), (face.Shown.Id, face.Look));
        face.Step(2.1);
        Assert.Equal((Happy, FaceLook.Right), (face.Shown.Id, face.Look));
        face.Step(8);
        Assert.Equal((Sad, FaceLook.Left), (face.Shown.Id, face.Look));
        face.Step(1000);
        Assert.Equal(Sad, face.Shown.Id);
    }

    [Fact]
    public void AnExpressionWithoutATime_StaysAndEndsTheTimedOnes()
    {
        var face = Create();
        face.Show(Happy, 10);
        face.Show(Angry);
        Assert.Equal(Angry, face.Shown.Id);
        face.Step(11);
        Assert.Equal(Angry, face.Shown.Id);
    }

    [Fact]
    public void TooManyTimedExpressions_LoseTheOldest_NotTheLast()
    {
        var face = Create();
        face.Show(Sad, 100);
        for (var turn = 0; turn < FaceMotion.MaxTimed; turn++)
        {
            face.Show(Angry, 50);
        }

        Assert.Equal(Angry, face.Shown.Id);
        face.Step(60);
        Assert.Equal(FaceMotion.Neutral, face.Shown.Id);
    }

    [Theory]
    [InlineData("grin", 1)]
    [InlineData("happy", -1)]
    [InlineData("happy", double.NaN)]
    [InlineData("happy", double.PositiveInfinity)]
    public void AWrongExpression_ChangesNothing(string id, double seconds)
    {
        var face = Create();
        Assert.False(face.Show(new(id), seconds));
        Assert.Equal(FaceMotion.Neutral, face.Shown.Id);
    }

    [Fact]
    public void TheBlink_IsShort_AndNeverRegular()
    {
        var face = Create(147);
        var starts = new List<double>();
        var closed = 0;
        var wasClosed = false;
        for (var frame = 0; frame < 60 * 120; frame++)
        {
            face.Step(Frame);
            var isClosed = face.Eyes == FaceMotion.ClosedEyes;
            closed += isClosed ? 1 : 0;
            if (isClosed && !wasClosed)
            {
                starts.Add(frame * Frame);
            }

            wasClosed = isClosed;
        }

        var parameters = Content.Parameters.Face;
        var gaps = starts.Zip(starts.Skip(1), (first, second) => second - first).ToList();
        Assert.InRange(starts.Count, 18, 40);
        Assert.All(gaps, gap => Assert.InRange(gap, parameters.BlinkMinSeconds, parameters.BlinkMaxSeconds + parameters.BlinkSeconds + (2 * Frame)));
        Assert.True(gaps.Max() - gaps.Min() > 1, $"il battito è regolare: da {gaps.Min()} a {gaps.Max()}");
        Assert.InRange(closed * Frame / starts.Count, parameters.BlinkSeconds - (2 * Frame), parameters.BlinkSeconds + (2 * Frame));
    }

    [Fact]
    public void AnExpressionThatDoesNotBlink_KeepsItsEyes()
    {
        var face = Create();
        face.Show(Happy);
        for (var frame = 0; frame < 60 * 20; frame++)
        {
            face.Step(Frame);
            Assert.Equal("happy", face.Eyes);
        }
    }

    [Fact]
    public void Talking_MovesTheMouth_ForItsTime_AndNeverRepeats()
    {
        var face = Create(5);
        face.Show(Angry);
        Assert.True(face.Talk(1));
        var mouths = new List<string>();
        for (var frame = 0; frame < 70; frame++)
        {
            face.Step(Frame);
            Assert.Equal("angry", face.Brows);
            if (face.IsTalking && (frame % 6 == 0))
            {
                mouths.Add(face.Mouth);
            }
        }

        Assert.Equal(3, mouths.Distinct().Count());
        Assert.Subset(Content.Parameters.Face.TalkMouths.ToHashSet(), mouths.ToHashSet());
        Assert.False(face.IsTalking);
        Assert.Equal("angry", face.Mouth);
        Assert.False(face.Talk(double.NaN));
    }

    [Fact]
    public void ABlow_ShowsPain_AndDeathClosesTheEyes()
    {
        var face = Create();
        face.Show(Happy, 60);
        face.Talk(60);
        face.Hurt();
        Assert.Equal(("hurt", "hurt"), (face.Eyes, face.Mouth));
        face.Step(Content.Parameters.Face.HurtSeconds + Frame);
        Assert.Equal(Happy, face.Shown.Id);

        face.IsDead = true;
        face.Hurt();
        face.Step(Frame);
        Assert.Equal((FaceMotion.ClosedEyes, "open"), (face.Eyes, face.Mouth));
        face.IsDead = false;
        face.Step(1);
        Assert.Equal(Happy, face.Shown.Id);
    }

    [Fact]
    public void WhoArrivesLater_SeesTheSameFace()
    {
        var face = Create();
        Assert.Empty(face.Running(out _));
        face.Show(Sad);
        face.Show(Happy, 10, FaceLook.Left);
        face.Talk(3);
        face.Step(1);

        var late = Create();
        foreach (var (expression, seconds, look) in face.Running(out var talk))
        {
            late.Show(expression, seconds, look);
            late.Talk(talk);
        }

        Assert.Equal((face.Shown, face.Look, face.Resting, face.IsTalking), (late.Shown, late.Look, late.Resting, late.IsTalking));
        face.Step(9.1);
        late.Step(9.1);
        Assert.Equal((Sad, Sad), (face.Shown.Id, late.Shown.Id));
    }

    [Fact]
    public void Step_DoesNotAllocate()
    {
        var face = Create();
        face.Talk(100000);
        face.Show(Sad, 5);

        // Più giri, e conta il migliore: nei primi può allocare il runtime, che ricompila il metodo.
        var least = long.MaxValue;
        for (var round = 0; round < 5; round++)
        {
            var before = GC.GetAllocatedBytesForCurrentThread();
            for (var frame = 0; frame < 10000; frame++)
            {
                face.Step(Frame);
                _ = face.Brows.Length + face.Eyes.Length + face.Mouth.Length;
            }

            least = Math.Min(least, GC.GetAllocatedBytesForCurrentThread() - before);
        }

        Assert.Equal(0, least);
    }

    [Theory]
    [InlineData("happy", 2, FaceLook.Left, 0, true)]
    [InlineData("happy", 0, FaceLook.Ahead, 0, true)]
    [InlineData(null, 0, FaceLook.Ahead, 3, true)]
    [InlineData(null, 0, FaceLook.Ahead, 0, false)]
    [InlineData("grin", 2, FaceLook.Ahead, 0, false)]
    [InlineData("happy", 61, FaceLook.Ahead, 0, false)]
    [InlineData("happy", -1, FaceLook.Ahead, 0, false)]
    [InlineData("happy", 2, FaceLook.Ahead, double.NaN, false)]
    [InlineData("happy", 2, (FaceLook)9, 0, false)]
    public void TheHost_AcceptsOnlyWhatExists(string? expression, double seconds, FaceLook look, double talk, bool accepted) =>
        Assert.Equal(accepted, new FaceRequests(Content).WhyNot(2, expression, seconds, look, talk, 1000) is null);

    [Fact]
    public void TheHost_LimitsHowOften_ForEachPlayer()
    {
        var requests = new FaceRequests(Content);
        var accepted = Enumerable.Range(0, 100).Count(index => requests.WhyNot(2, "happy", 1, FaceLook.Ahead, 0, 5000 + (index * 10)) is null);
        Assert.Equal(5, accepted);
        Assert.Null(requests.WhyNot(3, "happy", 1, FaceLook.Ahead, 0, 5990));
        Assert.NotNull(requests.WhyNot(2, "happy", 1, FaceLook.Ahead, 0, 5990));
        requests.Forget(2);
        Assert.Null(requests.WhyNot(2, "happy", 1, FaceLook.Ahead, 0, 5990));
    }

    [Fact]
    public void TheFace_GoesThroughTheNet()
    {
        var request = new FaceRequest("happy", 2.5, FaceLook.Right, 1);
        Assert.Equal(request, FaceRequest.FromBytes(request.ToBytes()));
        var shown = new FaceShown(0, 7, request with { Expression = null });
        Assert.Equal(shown, FaceShown.FromBytes(shown.ToBytes()));
        Assert.Null(FaceRequest.FromBytes(shown.ToBytes()));
        Assert.Null(FaceRequest.FromBytes([FaceRequest.TypeId, .. "{}"u8]));
    }

    [Fact]
    public void TheColorsOfTheFace_ComeFromSkinHairAndEyes()
    {
        var look = Appearances.Starting(Content) with { Skin = new("skin_dark"), HairDye = new("hair_blond"), EyesDye = new("eyes_violet") };
        var dark = FaceTints.Of(Content, look);
        Assert.Equal(("#9a7abb", "#c19d45", "#1b1c22", "#604737"), (dark["#4a9bd0"], dark["#babac2"], dark["#7c4a35"], dark["#d29e8e"]));

        // Senza una riga per quella pelle vale quella di tutte.
        Assert.Equal("#8e6f2c", FaceTints.Of(Content, look with { Skin = new("skin_light") })["#babac2"]);
        Assert.Equal(11, dark.Count);
    }

    // Una riga nuova di espressioni.json deve avere le sue pose in ogni forma degli occhi: qui la prova con le righe che ci sono.
    [Fact]
    public void EveryExpression_HasItsPoses_InEveryModel()
    {
        Assert.All(new[] { FaceMotion.Neutral, FaceMotion.Pain, FaceMotion.Dead }, id => Assert.Contains(Content.Expressions.All, expression => expression.Id == id));
        var needed = Content.Expressions.All.SelectMany(expression => new[] { $"brows_{expression.Brows}", $"eyes_{expression.Eyes}", $"mouth_{expression.Mouth}" })
            .Concat(Content.Parameters.Face.TalkMouths.Select(mouth => $"mouth_{mouth}")).Append($"eyes_{FaceMotion.ClosedEyes}").ToHashSet();
        Assert.NotEmpty(Content.Eyes.All);
        foreach (var eyes in Content.Eyes.All)
        {
            var model = BlockModelReader.Read(eyes.Model, File.ReadAllText(Path.Combine(RepositoryPaths.Models, $"{eyes.Model}.bbmodel"))).Value;
            Assert.Subset(model.Animations.Select(animation => animation.Name).ToHashSet(), needed);
        }
    }

    [Fact]
    public void ANewExpression_ComesFromTheData()
    {
        using var data = new TestDataDirectory().WriteEmptyFiles(ContentCatalog.Standard)
            .Write("espressioni.json", """{ "entries": [ { "id": "neutral", "brows": "neutral", "eyes": "open", "mouth": "neutral" }, { "id": "smug", "brows": "suspicious", "eyes": "half", "mouth": "smile" } ] }""");
        var face = new FaceMotion(ContentLoader.Load(data.Source).Value, () => 0.5);

        Assert.True(face.Show(new("smug")));
        Assert.Equal(("suspicious", "half", "smile"), (face.Brows, face.Eyes, face.Mouth));
    }

    private static FaceMotion Create(int seed = 1) => new(Content, new Random(seed).NextDouble);
}
