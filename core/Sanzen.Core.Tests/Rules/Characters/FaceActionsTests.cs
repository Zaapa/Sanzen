using Sanzen.Core.Common;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Data.Validation;
using Sanzen.Core.Rules.Characters;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Rules.Characters;

/// <summary>SNZ-152: che faccia fa chi compie un'azione, per quanto, e che cosa le passa davanti.</summary>
public sealed class FaceActionsTests
{
    private const double Frame = 1.0 / 60;

    // Dati di prova: i tempi del gioco si cambiano senza toccare questi test.
    private const string Actions = """
        { "entries": [
          { "id": "low_health", "priority": 1, "faces": [ { "expression": "tired", "seconds": 0.5 } ] },
          { "id": "attack", "priority": 2, "faces": [ { "expression": "angry", "seconds": 1.0 } ] },
          { "id": "dash", "priority": 2, "faces": [ { "expression": "determined", "seconds": 0.5 } ] },
          { "id": "run_jump", "priority": 2, "faces": [ { "expression": "determined", "seconds": 0.4 } ] },
          { "id": "potion", "priority": 2, "faces": [ { "expression": "disgusted", "seconds": 1.0 }, { "expression": "happy", "seconds": 1.0 } ] },
          { "id": "pick_up", "priority": 2, "faces": [ { "expression": "happy", "seconds": 1.0 } ] },
          { "id": "high_fall", "priority": 3, "faces": [ { "expression": "scared", "seconds": 0.5 } ] }
        ] }
        """;

    private static readonly ContentDb Content = Load(Actions).Value;

    private readonly FaceMotion _face = new(Content, () => 0.5);
    private readonly FaceActions _actions;

    public FaceActionsTests() => _actions = new FaceActions(_face, Content.Parameters.Face);

    private string Shown => _face.Shown.Id.Value;

    [Fact]
    public void AnAttack_ShowsItsFace_ThenTheOneBefore()
    {
        _actions.Attack();
        Assert.Equal("angry", Shown);
        _face.Step(0.9);
        Assert.Equal("angry", Shown);
        _face.Step(0.2);
        Assert.Equal("neutral", Shown);
    }

    [Fact]
    public void RepeatedAttacks_KeepOneFace()
    {
        var seen = Watch(5, frame =>
        {
            if (frame % 30 == 0)
            {
                _actions.Attack();
            }
        });
        Assert.Equal(["angry"], seen);
    }

    [Fact]
    public void ActionsOneAfterTheOther_NeverChangeFaceTooSoon()
    {
        // Il caso peggiore: colpo e scatto a fotogrammi alterni.
        var (last, since, least) = (string.Empty, 1.0, double.MaxValue);
        for (var frame = 0; frame < 600; frame++)
        {
            if (frame % 2 == 0)
            {
                _actions.Attack();
            }
            else
            {
                _face.Act(FaceActionDef.Dash);
            }

            if (Shown != last)
            {
                (least, last, since) = (last.Length == 0 ? least : Math.Min(least, since), Shown, 0);
            }

            _face.Step(Frame);
            since += Frame;
        }

        Assert.InRange(least, Content.Parameters.Face.ActionLeastSeconds - Frame, 5);
    }

    [Fact]
    public void TheLastAction_IsSeen_EvenIfTheOneBeforeGoesOn()
    {
        _actions.Body(isDashing: true, isAirborne: false, 0);
        _face.Step(0.35);
        _actions.Attack();
        _actions.Body(isDashing: true, isAirborne: false, 0);
        Assert.Equal("angry", Shown);
        _face.Step(0.35);
        _actions.PickUp();
        Assert.Equal("happy", Shown);
        _face.Step(0.35);
        _actions.Attack();
        Assert.Equal("angry", Shown);
    }

    [Fact]
    public void APotion_IsDisgustingThenGood()
    {
        _actions.Life(50, 100);
        _actions.Life(80, 100);
        Assert.Equal(["disgusted", "happy", "neutral"], Watch(3, _ => { }));
    }

    [Theory]
    [InlineData(0, 100, 50, 100)] // torna in vita
    [InlineData(100, 100, 110, 110)] // sale di livello o cambia equipaggiamento
    [InlineData(80, 100, 70, 100)]
    [InlineData(80, 100, 80, 100)]
    public void OtherChangesOfLife_AreNotAPotion(int before, int mostBefore, int after, int mostAfter)
    {
        _actions.Life(before, mostBefore);
        _actions.Life(after, mostAfter);
        Assert.Equal("neutral", Shown);
    }

    [Fact]
    public void LittleLife_IsTiring_UntilItIsMore_AndTheOtherActionsAreSeen()
    {
        var life = 25;
        var seen = Watch(6, frame =>
        {
            if (frame == 60)
            {
                _actions.Attack();
            }

            life = frame == 240 ? 26 : life;
            _actions.Life(life, life == 26 ? 101 : 100);
        });
        Assert.Equal(["tired", "angry", "tired", "neutral"], seen);
        _actions.Life(0, 100);
        Assert.Equal("neutral", Shown);
    }

    [Fact]
    public void ADash_LastsAsLongAsItDoes()
    {
        Assert.Equal(["determined", "neutral"], Watch(3, frame => _actions.Body(isDashing: frame < 60, isAirborne: false, 0)));
        _actions.Body(isDashing: true, isAirborne: false, 0);
        _face.Step(0.4);
        Assert.Equal("determined", Shown);
    }

    [Theory]
    [InlineData(6f, true)]
    [InlineData(3f, false)]
    [InlineData(0f, false)]
    public void OnlyARunningJump_IsDetermined_AsLongAsItLasts(float speed, bool isDetermined)
    {
        _actions.Jump(speed, walkSpeed: 3f, runSpeed: 6f);
        var seen = Watch(2, frame => _actions.Body(isDashing: false, isAirborne: frame < 48, 0));
        Assert.Equal(isDetermined ? ["determined", "neutral"] : ["neutral"], seen);

        // Cadere poi da un gradino non è un salto.
        _actions.Body(isDashing: false, isAirborne: true, 0);
        Assert.Equal("neutral", Shown);
    }

    [Fact]
    public void AHighFall_IsScary_FromTheHighestPoint_AndAJumpIsNot()
    {
        _actions.Body(false, false, 10);
        _actions.Body(false, true, 11.2f);
        _actions.Body(false, true, 9.5f);
        Assert.Equal("neutral", Shown);
        _actions.Body(false, true, 9.1f);
        Assert.Equal("scared", Shown);
        _actions.Attack();
        _face.Step(0.3);
        _actions.Body(false, true, 5);
        _face.Step(0.3);
        Assert.Equal("scared", Shown);
        _actions.Body(false, false, 4);
        _face.Step(0.25);
        Assert.Equal("angry", Shown);

        // Scendere a piedi non conta, e la caduta dopo riparte da lì.
        _actions.Body(false, false, 0);
        _actions.Body(false, true, -1);
        _face.Step(5);
        Assert.Equal("neutral", Shown);
    }

    [Fact]
    public void DeathPainAndARequestedFace_WinOverTheActions()
    {
        _face.Show(new("sad"), 2);
        _actions.Attack();
        Assert.Equal("sad", Shown);
        _face.Step(0.5);
        _face.Hurt();
        Assert.Equal("hurt", Shown);
        _face.IsDead = true;
        Assert.Equal("dead", Shown);
        _face.IsDead = false;
        _face.Step(2);
        Assert.Equal("neutral", Shown);

        // Anche una faccia senza tempo, finché non si torna a quella neutra.
        _face.Show(new("sad"));
        _actions.Attack();
        Assert.Equal("sad", Shown);
        _face.Show(FaceMotion.Neutral);
        Assert.Equal("angry", Shown);
    }

    [Fact]
    public void TheDead_DoNothing()
    {
        _face.IsDead = true;
        _actions.Attack();
        _actions.PickUp();
        _face.IsDead = false;
        Assert.Equal("neutral", Shown);
    }

    [Fact]
    public void AnActionWithoutARow_ChangesNothing()
    {
        using var data = new TestDataDirectory().WriteEmptyFiles(ContentCatalog.Standard);
        var face = new FaceMotion(ContentLoader.Load(data.Source).Value, () => 0.5);
        face.Act(FaceActionDef.Attack);
        Assert.Equal(FaceMotion.Neutral, face.Shown.Id);
    }

    [Theory]
    [InlineData("\"id\": \"attack\"", "\"id\": \"atack\"", "id")]
    [InlineData("\"angry\"", "\"grin\"", "faces[0].expression")]
    [InlineData("\"angry\", \"seconds\": 1.0", "\"angry\", \"seconds\": 0", "faces[0].seconds")]
    [InlineData("[ { \"expression\": \"angry\", \"seconds\": 1.0 } ]", "[]", "faces")]
    public void AWrongRow_IsNamed(string before, string after, string field)
    {
        var text = Actions.Replace(before, after, StringComparison.Ordinal);
        Assert.NotEqual(Actions, text);
        var error = Assert.IsType<ContentError>(Assert.Single(Load(text).Errors));
        Assert.Equal(("azioni_faccia.json", field), (error.File, error.Field));
    }

    [Fact]
    public void TheGame_HasAFaceForEveryAction()
    {
        var real = ContentLoader.Load(new DirectoryContentSource(RepositoryPaths.GameData)).Value;
        Assert.Equal(FaceActionDef.Actions.Select(action => action.Value).Order(), real.FaceActions.All.Select(action => action.Id.Value).Order());

        // Un colpo dietro l'altro non deve far tornare la faccia di prima. Le facce sono dei personaggi: contano le loro abilità, non quelle dei
        // nemici (SNZ-21).
        var slowest = real.Classes.All.Where(each => each.BasicAttack is not null).Max(each => real.Abilities.Get(each.BasicAttack!.Value).CooldownSeconds);
        Assert.True(real.FaceActions.Get(FaceActionDef.Attack).Faces.Sum(face => face.Seconds) > slowest);
    }

    [Fact]
    public void NothingIsAllocated()
    {
        var least = long.MaxValue;
        for (var round = 0; round < 5; round++)
        {
            var before = GC.GetAllocatedBytesForCurrentThread();
            for (var frame = 0; frame < 1000; frame++)
            {
                _actions.Body(isDashing: frame % 2 == 0, isAirborne: frame % 100 > 50, -frame);
                _actions.Life(frame % 100, 100);
                _actions.Attack();
                _face.Step(Frame);
                _ = _face.Shown;
            }

            least = Math.Min(least, GC.GetAllocatedBytesForCurrentThread() - before);
        }

        Assert.Equal(0, least);
    }

    private List<string> Watch(double seconds, Action<int> act)
    {
        var seen = new List<string>();
        for (var frame = 0; frame < seconds * 60; frame++)
        {
            act(frame);
            if (seen.LastOrDefault() != Shown)
            {
                seen.Add(Shown);
            }

            _face.Step(Frame);
        }

        return seen;
    }

    private static Result<ContentDb> Load(string actions)
    {
        using var data = new TestDataDirectory().WriteEmptyFiles(ContentCatalog.Standard)
            .Write("espressioni.json", File.ReadAllText(Path.Combine(RepositoryPaths.GameData, "espressioni.json")))
            .Write("azioni_faccia.json", actions);
        return ContentLoader.Load(data.Source);
    }
}
