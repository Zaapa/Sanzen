using System.Numerics;
using Sanzen.Core.Rules.Characters;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Rules.Characters;

/// <summary>SNZ-112: quando ci si accovaccia e quando ci si rialza.</summary>
public sealed class PostureTests
{
    private readonly Posture _posture = new();

    [Fact]
    public void Toggle_LowersAndThenRaises()
    {
        Assert.False(Step());
        _posture.Toggle();
        Assert.True(Step());
        Assert.True(Step());
        _posture.Toggle();
        Assert.False(Step());
    }

    [Fact]
    public void Run_Raises_OnlyWhenItWouldRun()
    {
        _posture.Toggle();
        Step();
        Assert.True(Step(holdsRun: true)); // fermi, o all'indietro
        Assert.False(Step(holdsRun: true, wouldRun: true));
    }

    // Di corsa ci si abbassa, e tenere ancora giù la corsa non rialza: ci vuole una pressione nuova.
    [Fact]
    public void Toggle_WhileRunning_LowersUntilRunIsPressedAgain()
    {
        Step(holdsRun: true, wouldRun: true);
        _posture.Toggle();
        Assert.True(Step(holdsRun: true, wouldRun: true));
        Assert.True(Step(holdsRun: true, wouldRun: true));
        Assert.True(Step());
        Assert.False(Step(holdsRun: true, wouldRun: true));
    }

    // Sotto un ostacolo basso non ci si rialza, né col comando né correndo; usciti sì, senza ripetere.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void UnderAnObstacle_StaysLow_AndRisesOutside(bool byRunning)
    {
        _posture.Toggle();
        Step();
        if (!byRunning)
        {
            _posture.Toggle();
        }

        Assert.True(Step(byRunning, byRunning, fits: false));
        Assert.True(Step(fits: false));
        Assert.False(Step());
    }

    [Fact]
    public void StandingWhereItDoesNotFit_LowersByItself_AndRisesOutside()
    {
        Assert.True(Step(fits: false));
        Assert.False(Step());
    }

    [Fact]
    public void Forget_AfterDeath_StandsUpIfThereIsRoom()
    {
        _posture.Toggle();
        Step();
        _posture.Forget();
        Assert.True(_posture.IsLow); // il corpo resta com'è caduto
        Assert.True(Step(fits: false));
        Assert.False(Step());
    }

    [Fact]
    public void Pace_WhenLow_SlowsDownToTheCrouchSpeedWithoutJumps()
    {
        var parameters = TestMovement.Walking(5f);
        var pace = new Pace();
        var ahead = new Vector2(0f, -1f);
        var before = 0f;
        for (var step = 0; step < 60; step++)
        {
            before = pace.Step(ahead, true, parameters, 1f / 60f);
        }

        Assert.Equal(8f, before);
        foreach (var (isLow, end) in new[] { (true, 2.5f), (false, 5f) })
        {
            for (var step = 0; step < 30; step++)
            {
                var now = pace.Step(ahead, isLow, parameters, 1f / 60f, isLow);
                Assert.InRange(MathF.Abs(now - before), 0f, 0.26f);
                before = now;
            }

            Assert.Equal(end, before);
        }
    }

    private bool Step(bool holdsRun = false, bool wouldRun = false, bool fits = true)
    {
        _posture.Step(holdsRun, wouldRun, fits);
        return _posture.IsLow;
    }
}
