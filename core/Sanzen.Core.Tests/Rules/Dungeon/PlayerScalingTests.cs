using Sanzen.Core.Data.Loading;
using Sanzen.Core.Data.Parameters;
using Sanzen.Core.Data.Validation;
using Sanzen.Core.Rules.Dungeon;
using Sanzen.Core.Sim;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Rules.Dungeon;

/// <summary>
/// SNZ-22, RF-07: vita e numero dei nemici che compaiono secondo i giocatori collegati, dalla tabella di <c>difficolta_giocatori.json</c>,
/// e più nemici per punto nei piani 1-10.
/// </summary>
public sealed class PlayerScalingTests
{
    private static PlayerDifficulty Table { get; } = new(
        [new PlayerRow(1, 1.0, 1.0), new PlayerRow(2, 1.6, 1.5), new PlayerRow(3, 2.2, 2.0), new PlayerRow(4, 2.8, 2.5)],
        [new DensityBand([1, 2], [2, 3], 0.75), new DensityBand([9, 10], [3, 6], 0.9)],
        1.2);

    private static PlayerDifficulty RealTable => ContentLoader.Load(new DirectoryContentSource(RepositoryPaths.GameData)).Value.Difficulty;

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 1)]
    [InlineData(2, 2)]
    [InlineData(4, 4)]
    [InlineData(7, 4)]
    public void TheRow_IsThatOfTheConnectedPlayers_FromOneToTheLast(int players, int row) =>
        Assert.Equal(row, PlayerScaling.RowFor(Table, players).Players);

    [Fact]
    public void AloneTheEnemiesHaveTheSpeciesHealth_AndInAGroupMore()
    {
        Assert.Equal(1.0, PlayerScaling.HealthMultiplier(Table, 1));
        Assert.Equal(40, PlayerScaling.MaxHealth(40, PlayerScaling.HealthMultiplier(Table, 1)));
        Assert.Equal(64, PlayerScaling.MaxHealth(40, PlayerScaling.HealthMultiplier(Table, 2)), 6);
        Assert.Equal(112, PlayerScaling.MaxHealth(40, PlayerScaling.HealthMultiplier(Table, 4)), 6);
    }

    [Theory]
    [InlineData(1, 0.0, 2)]
    [InlineData(1, 0.99, 3)]
    [InlineData(2, 0.0, 3)]
    [InlineData(2, 0.99, 5)]
    [InlineData(4, 0.0, 5)]
    [InlineData(4, 0.99, 8)]
    public void APoint_OfTheFirstFloors_BringsMoreEnemies_AndMoreWithMorePlayers(int players, double fraction, int expected) =>
        Assert.Equal(expected, PlayerScaling.EnemiesAt(Table, 1, players, fraction));

    [Fact]
    public void OutsideTheBands_APointBringsOneEnemy_TimesThePlayers()
    {
        Assert.Equal(1, PlayerScaling.EnemiesAt(Table, 5, 1, 0.5));
        Assert.Equal(2, PlayerScaling.EnemiesAt(Table, 5, 2, 0.5));
        Assert.Equal(3, PlayerScaling.EnemiesAt(Table, 5, 4, 0.5));
        Assert.Equal(1, PlayerScaling.EnemiesAt(Table, 0, 1, 0.5));
        Assert.Equal(0.6, PlayerScaling.EnemyChanceOn(Table, 5, 0.6));
        Assert.Equal(0.9, PlayerScaling.EnemyChanceOn(Table, 10, 0.6));
    }

    [Fact]
    public void TheDraw_CoversTheWholeInterval()
    {
        var drawn = Enumerable.Range(0, 100).Select(step => PlayerScaling.EnemiesAt(Table, 9, 1, step / 100.0)).Distinct().Order().ToList();
        Assert.Equal([3, 4, 5, 6], drawn);
    }

    [Fact]
    public void AnEnemyBornInAGroup_HasMoreHealth_AndOneBornBeforeKeepsItsOwn()
    {
        var content = ContentLoader.Load(new DirectoryContentSource(RepositoryPaths.GameData)).Value;
        var species = content.Species.All.First(one => one.Stages.Count > 0);
        var stage = species.Stages[0];

        var alone = EnemyCombatants.Create(Guid.NewGuid(), species, stage, content.Parameters.Progression, PlayerScaling.HealthMultiplier(content.Difficulty, 1));
        var inFour = EnemyCombatants.Create(Guid.NewGuid(), species, stage, content.Parameters.Progression, PlayerScaling.HealthMultiplier(content.Difficulty, 4));

        Assert.Equal(stage.BaseStats.MaxHealth, alone.Health.Max);
        Assert.Equal((int)Math.Round(stage.BaseStats.MaxHealth * 2.8, MidpointRounding.AwayFromZero), inFour.Health.Max);
        Assert.Equal(stage.BaseStats.MaxHealth, alone.Health.Current);
    }

    [Fact]
    public void TheRealTable_HasTheRowsOfTheDesigner()
    {
        var table = RealTable;

        Assert.Equal([1, 2, 3, 4], table.PerPlayers.Select(row => row.Players));
        Assert.Equal([1.0, 1.6, 2.2, 2.8], table.PerPlayers.Select(row => row.HealthMultiplier));
        Assert.Equal([1.0, 1.5, 2.0, 2.5], table.PerPlayers.Select(row => row.EnemyCountMultiplier));

        // Nei piani 1-10 un punto fa nascere, in media e anche da soli, più nemici di oggi (un nemico con la probabilità di parametri.json).
        var today = ContentLoader.Load(new DirectoryContentSource(RepositoryPaths.GameData)).Value.Parameters.Dungeon.Floor.EnemyChance;
        for (var floor = 1; floor <= 10; floor++)
        {
            var perPoint = Enumerable.Range(0, 100).Average(step => PlayerScaling.EnemiesAt(table, floor, 1, step / 100.0));
            Assert.True(perPoint * PlayerScaling.EnemyChanceOn(table, floor, today) > today, $"piano {floor}: {perPoint} per punto");
        }
    }

    [Fact]
    public void TheRealFile_EntersTheContentHash()
    {
        using var data = new TestDataDirectory();
        foreach (var file in Directory.GetFiles(RepositoryPaths.GameData, "*.json"))
        {
            data.Write(Path.GetFileName(file), File.ReadAllText(file));
        }

        var before = ContentLoader.Load(data.Source).Value.ContentHash;
        data.Write(PlayerDifficulty.FileName, File.ReadAllText(Path.Combine(RepositoryPaths.GameData, PlayerDifficulty.FileName)).Replace("0.75", "0.7", StringComparison.Ordinal));

        Assert.NotEqual(before, ContentLoader.Load(data.Source).Value.ContentHash);
    }

    [Theory]
    [InlineData("{ \"perPlayers\": [], \"density\": [], \"spreadMeters\": 1 }", "perPlayers")]
    [InlineData("{ \"perPlayers\": [ { \"players\": 2, \"healthMultiplier\": 1, \"enemyCountMultiplier\": 1 } ], \"density\": [], \"spreadMeters\": 1 }", "perPlayers[0].players")]
    [InlineData("{ \"perPlayers\": [ { \"players\": 1, \"healthMultiplier\": 0.5, \"enemyCountMultiplier\": 1 } ], \"density\": [], \"spreadMeters\": 1 }", "perPlayers[0].healthMultiplier")]
    [InlineData("{ \"perPlayers\": [ { \"players\": 1, \"healthMultiplier\": 1, \"enemyCountMultiplier\": 0 } ], \"density\": [], \"spreadMeters\": 1 }", "perPlayers[0].enemyCountMultiplier")]
    [InlineData("{ \"perPlayers\": [ { \"players\": 1, \"healthMultiplier\": 1, \"enemyCountMultiplier\": 1 } ], \"density\": [ { \"floors\": [3, 2], \"enemiesPerPoint\": [1, 2], \"enemyChance\": 0.5 } ], \"spreadMeters\": 1 }", "density[0].floors")]
    [InlineData("{ \"perPlayers\": [ { \"players\": 1, \"healthMultiplier\": 1, \"enemyCountMultiplier\": 1 } ], \"density\": [ { \"floors\": [1, 2], \"enemiesPerPoint\": [0, 2], \"enemyChance\": 0.5 } ], \"spreadMeters\": 1 }", "density[0].enemiesPerPoint")]
    [InlineData("{ \"perPlayers\": [ { \"players\": 1, \"healthMultiplier\": 1, \"enemyCountMultiplier\": 1 } ], \"density\": [ { \"floors\": [1, 2], \"enemiesPerPoint\": [1, 2], \"enemyChance\": 1.5 } ], \"spreadMeters\": 1 }", "density[0].enemyChance")]
    [InlineData("{ \"perPlayers\": [ { \"players\": 1, \"healthMultiplier\": 1, \"enemyCountMultiplier\": 1 } ], \"density\": [ { \"floors\": [1, 3], \"enemiesPerPoint\": [1, 2], \"enemyChance\": 0.5 }, { \"floors\": [3, 4], \"enemiesPerPoint\": [1, 2], \"enemyChance\": 0.5 } ], \"spreadMeters\": 1 }", "density[1].floors")]
    [InlineData("{ \"perPlayers\": [ { \"players\": 1, \"healthMultiplier\": 1, \"enemyCountMultiplier\": 1 } ], \"density\": [], \"spreadMeters\": -1 }", "spreadMeters")]
    [InlineData("{ \"perPlayers\": [ { \"players\": 1, \"healthMultiplier\": 1, \"enemyCountMultiplier\": 1 } ], \"density\": [], \"spreadMeters\": 1, \"note\": \"x\" }", "note")]
    [InlineData("{ \"perPlayers\": [ { \"players\": 1, \"healthMultiplier\": 1, \"enemyCountMultiplier\": 1 } ], \"density\": [] }", "spreadMeters")]
    [InlineData("{ \"perPlayers\": [null], \"density\": [], \"spreadMeters\": 1 }", "perPlayers[0]")]
    [InlineData("{ \"perPlayers\": [ { \"players\": 1, \"healthMultiplier\": 1, \"enemyCountMultiplier\": 1 } ], \"density\": [null], \"spreadMeters\": 1 }", "density[0]")]
    [InlineData("{ \"perPlayers\": [ { \"players\": 1, \"healthMultiplier\": 1e999, \"enemyCountMultiplier\": 1 } ], \"density\": [], \"spreadMeters\": 1 }", "perPlayers[0].healthMultiplier")]
    [InlineData("{ \"perPlayers\": [ { \"players\": 1, \"healthMultiplier\": 1, \"enemyCountMultiplier\": 1e999 } ], \"density\": [], \"spreadMeters\": 1 }", "perPlayers[0].enemyCountMultiplier")]
    [InlineData("{ \"perPlayers\": [ { \"players\": 1, \"healthMultiplier\": 1, \"enemyCountMultiplier\": 1e300 } ], \"density\": [], \"spreadMeters\": 1 }", "perPlayers[0].enemyCountMultiplier")]
    [InlineData("{ \"perPlayers\": [ { \"players\": 1, \"healthMultiplier\": 1e300, \"enemyCountMultiplier\": 1 } ], \"density\": [], \"spreadMeters\": 1 }", "perPlayers[0].healthMultiplier")]
    [InlineData("{ \"perPlayers\": [ { \"players\": 1, \"healthMultiplier\": 1, \"enemyCountMultiplier\": 1 } ], \"density\": [], \"spreadMeters\": 1e999 }", "spreadMeters")]
    [InlineData("{ \"perPlayers\": [ { \"players\": 1, \"healthMultiplier\": 1, \"enemyCountMultiplier\": 1 } ], \"density\": [ { \"floors\": [1, 2], \"enemiesPerPoint\": [1, 2], \"enemyChance\": 1e999 } ], \"spreadMeters\": 1 }", "density[0].enemyChance")]
    [InlineData("{ \"perPlayers\": [ { \"players\": 1, \"healthMultiplier\": 1, \"enemyCountMultiplier\": 1 } ], \"density\": [ { \"floors\": [1, 2], \"enemiesPerPoint\": [1, 2147483647], \"enemyChance\": 0.5 } ], \"spreadMeters\": 1 }", "density[0].enemiesPerPoint")]
    [InlineData("{ \"perPlayers\": [ { \"players\": 1, \"healthMultiplier\": 1, \"enemyCountMultiplier\": 1 } ], \"density\": [ { \"floors\": null, \"enemiesPerPoint\": [1, 2], \"enemyChance\": 0.5 } ], \"spreadMeters\": 1 }", "density[0].floors")]
    public void AWrongFile_StopsTheStart_NamingTheField(string text, string field)
    {
        using var data = new TestDataDirectory().WriteEmptyFiles(ContentCatalog.Standard).Write(PlayerDifficulty.FileName, text);

        var loaded = ContentLoader.Load(data.Source);

        Assert.False(loaded.IsSuccess);
        Assert.Contains(loaded.Errors.OfType<ContentError>(), error => error.File == PlayerDifficulty.FileName && error.Field == field);
    }

    [Fact]
    public void WithoutTheFile_NothingAdapts()
    {
        using var data = new TestDataDirectory().WriteEmptyFiles(ContentCatalog.Standard);

        var content = ContentLoader.Load(data.Source).Value;

        Assert.Same(PlayerDifficulty.Neutral, content.Difficulty);
        Assert.Equal(1, PlayerScaling.EnemiesAt(content.Difficulty, 1, 4, 0.5));
        Assert.Equal(1.0, PlayerScaling.HealthMultiplier(content.Difficulty, 4));
    }
}
