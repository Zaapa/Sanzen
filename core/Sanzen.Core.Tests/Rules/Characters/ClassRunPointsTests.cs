using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Parameters;
using Sanzen.Core.Events;
using Sanzen.Core.Rules.Characters;

namespace Sanzen.Core.Tests.Rules.Characters;

// SNZ-347: la regola dei punti di classe a fine run, con gli esempi della proposta approvata (docs/proposte/ALBERI_CLASSE.md §3): 1 per piano nuovo,
// 1 ogni 10 nemici per difetto, 5 il boss; +2 all'uscita solo se la run ha già dato punti; con la morte la metà per difetto, senza bonus.
public class ClassRunPointsTests
{
    private static readonly ClassPointsParameters Approved = new(PerFloor: 1, KillsPerPoint: 10, Boss: 5, ExitBonus: 2, DeathShare: 0.5);
    private static readonly ClassId Warrior = new("warrior");

    [Theory]
    [InlineData(1, 15, false, RunEnding.Exit, 4)]
    [InlineData(1, 15, false, RunEnding.Death, 1)]
    [InlineData(3, 35, false, RunEnding.Exit, 8)]
    [InlineData(3, 35, false, RunEnding.Death, 3)]
    [InlineData(6, 60, false, RunEnding.Exit, 14)]
    [InlineData(9, 90, true, RunEnding.Exit, 25)]
    [InlineData(9, 90, true, RunEnding.Devoured, 11)]
    public void TheExamplesOfTheApprovedProposal(int floors, int kills, bool boss, RunEnding ending, int points)
    {
        Assert.Equal(points, ClassRunPoints.Of(new ClassRun(Warrior, floors, kills, boss), ending, Approved));
    }

    [Theory]
    [InlineData(RunEnding.Exit)]
    [InlineData(RunEnding.Death)]
    [InlineData(RunEnding.Devoured)]
    public void ARunThatGaveNothing_GivesNothing_NotEvenTheExitBonus(RunEnding ending)
    {
        Assert.Equal(0, ClassRunPoints.Of(new ClassRun(Warrior, 0, 9, false), ending, Approved));
        Assert.Equal(0, ClassRunPoints.Of(ClassRun.Begin(Warrior), ending, Approved));
    }

    [Fact]
    public void TheKills_GivePointsRoundedDown()
    {
        Assert.Equal(1, ClassRunPoints.Earned(new ClassRun(Warrior, 0, 19, false), Approved));
        Assert.Equal(2, ClassRunPoints.Earned(new ClassRun(Warrior, 0, 20, false), Approved));
    }

    [Fact]
    public void WithDeath_HalfRoundedDown_WithoutTheBonus()
    {
        // 1 piano + 1 per 10 nemici + 5 del boss = 7: morendo 3.
        Assert.Equal(3, ClassRunPoints.Of(new ClassRun(Warrior, 1, 10, true), RunEnding.Death, Approved));
    }

    [Fact]
    public void TheNumbersComeFromTheParameters()
    {
        var other = new ClassPointsParameters(PerFloor: 2, KillsPerPoint: 5, Boss: 10, ExitBonus: 3, DeathShare: 0.25);

        Assert.Equal(2 + 2 + 10 + 3, ClassRunPoints.Of(new ClassRun(Warrior, 1, 12, true), RunEnding.Exit, other));
        Assert.Equal(3, ClassRunPoints.Of(new ClassRun(Warrior, 1, 12, true), RunEnding.Death, other));
    }
}
