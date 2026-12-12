using System.Numerics;
using Sanzen.Core.Data.Parameters;
using Sanzen.Core.Events;
using Sanzen.Core.Rules.Characters;

namespace Sanzen.Core.Tests.Rules.Characters;

// T-014, RF-12: soglie, salita di livello (anche più livelli in un colpo), aumenti per livello e
// distanza dell'esperienza, coi numeri di progression in parametri.json.
public class ProgressionTests
{
    private static readonly ProgressionParameters Parameters = new(
        ShareRadius: 10.0,
        ExperiencePerKill: 30,
        LevelThresholds: [100, 250, 450],
        MaxHealthPerLevel: 12,
        DamagePerLevel: 3);

    [Theory]
    [InlineData(0, 1)]
    [InlineData(99, 1)]
    [InlineData(100, 2)]
    [InlineData(249, 2)]
    [InlineData(250, 3)]
    [InlineData(450, 4)]
    [InlineData(100_000, 4)]
    public void LevelFor_CountsTheThresholdsReached(int experience, int level)
    {
        Assert.Equal(level, Progression.LevelFor(experience, Parameters));
    }

    [Fact]
    public void Gain_BelowTheThreshold_AddsExperienceAndKeepsTheLevel()
    {
        Assert.Equal(new CharacterProgress(1, 90), Progression.Gain(new CharacterProgress(1, 60), 30, Parameters));
    }

    [Fact]
    public void Gain_ReachingTheThreshold_RaisesTheLevel()
    {
        Assert.Equal(new CharacterProgress(2, 100), Progression.Gain(new CharacterProgress(1, 90), 10, Parameters));
    }

    [Fact]
    public void Gain_EnoughForSeveralThresholds_RaisesSeveralLevelsAtOnce()
    {
        Assert.Equal(new CharacterProgress(4, 460), Progression.Gain(new CharacterProgress(1, 60), 400, Parameters));
    }

    [Fact]
    public void Gain_NeverLowersASavedLevel()
    {
        // Un livello salvato più alto di quello che le soglie di oggi darebbero (il Game designer le ha alzate) resta.
        Assert.Equal(new CharacterProgress(3, 130), Progression.Gain(new CharacterProgress(3, 100), 30, Parameters));
    }

    [Fact]
    public void Gain_OfNothing_ChangesNothing()
    {
        Assert.Equal(new CharacterProgress(2, 120), Progression.Gain(new CharacterProgress(2, 120), 0, Parameters));
    }

    [Fact]
    public void Gain_Negative_IsADefect()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Progression.Gain(CharacterProgress.Start, -1, Parameters));
    }

    [Theory]
    [InlineData(1, 0, 0)]
    [InlineData(2, 12, 3)]
    [InlineData(4, 36, 9)]
    public void Bonus_AddsTheValuesForEveryLevelAfterTheFirst(int level, int maxHealth, int damage)
    {
        Assert.Equal(new LevelBonus(maxHealth, damage), Progression.Bonus(level, Parameters));
    }

    // T-016: la schermata dell'inventario mostra l'esperienza che porta al livello seguente.
    [Theory]
    [InlineData(1, 100)]
    [InlineData(2, 250)]
    [InlineData(3, 450)]
    public void ExperienceForNextLevel_IsTheThresholdOfTheCurrentLevel(int level, int threshold)
    {
        Assert.Equal(threshold, Progression.ExperienceForNextLevel(level, Parameters));
    }

    [Fact]
    public void ExperienceForNextLevel_AtTheLastLevel_IsNone()
    {
        Assert.Null(Progression.ExperienceForNextLevel(4, Parameters));
        Assert.Null(Progression.ExperienceForNextLevel(9, Parameters));
    }

    [Fact]
    public void ExperienceForNextLevel_BelowTheFirstLevel_IsADefect()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Progression.ExperienceForNextLevel(0, Parameters));
    }

    [Fact]
    public void MaxHealth_IsTheBaseOfThePlayerPlusTheLevel()
    {
        var player = new PlayerParameters(MaxHealth: 100, Damage: 5);

        Assert.Equal(100, Progression.MaxHealth(1, player, Parameters));
        Assert.Equal(124, Progression.MaxHealth(3, player, Parameters));
    }

    [Theory]
    [InlineData(0f, 0f, true)]
    [InlineData(6f, 8f, true)]
    [InlineData(6f, 8.01f, false)]
    [InlineData(30f, 0f, false)]
    public void SharesKill_WithinTheRadiusInTheSameLocation(float x, float z, bool shares)
    {
        var kill = new EnemyKilled("region_valley", new Vector3(0f, 0f, 0f), 30);

        Assert.Equal(shares, Progression.SharesKill(new CharacterPlace("region_valley", new Vector3(x, 0f, z)), kill, Parameters));
    }

    [Fact]
    public void SharesKill_NeverFromAnotherLocation()
    {
        // D-40: due luoghi diversi hanno coordinate proprie; lo stesso punto in un altro luogo non è vicino.
        var kill = new EnemyKilled("dungeon_valley", Vector3.Zero, 30);

        Assert.False(Progression.SharesKill(new CharacterPlace("region_valley", Vector3.Zero), kill, Parameters));
    }
}
