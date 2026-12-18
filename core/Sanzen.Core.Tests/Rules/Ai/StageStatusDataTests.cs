using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Data.Parameters;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Data.Validation;
using Sanzen.Core.Sim;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Rules.Ai;

// SNZ-298: il rango e la resistenza agli stati stanno nello stadio (rank e statusResist in specie.json), facoltativi: senza, un nemico normale che non
// resiste a niente. Il nemico come combattente li porta con sé.
public class StageStatusDataTests
{
    [Fact]
    public void Load_ReadsTheRankAndTheResistance_AndTheEnemyCarriesThem()
    {
        var result = Read(""", "rank": "boss", "statusResist": { "burn": 1, "freeze": 0.5 }""");

        Assert.True(result.IsSuccess, string.Join("\n", result.Errors));
        var species = result.Value.Species.Get(new SpeciesId("x_grub"));
        var stage = species.Stages[0];
        Assert.Equal((StageRank.Boss, new StatusResistDef { Burn = 1, Freeze = 0.5 }), (stage.Rank, stage.StatusResist));

        var enemy = EnemyCombatants.Create(Guid.NewGuid(), species, stage, result.Value.Parameters.Progression);
        Assert.Equal((StageRank.Boss, 1.0, 0.5, 0.0), (enemy.Rank, enemy.StatusResist.Burn, enemy.StatusResist.Freeze, enemy.StatusResist.Taunt));
    }

    [Fact]
    public void Load_WithoutThem_IsANormalEnemyThatResistsNothing()
    {
        var result = Read(string.Empty);

        Assert.True(result.IsSuccess, string.Join("\n", result.Errors));
        var species = result.Value.Species.Get(new SpeciesId("x_grub"));
        var enemy = EnemyCombatants.Create(Guid.NewGuid(), species, species.Stages[0], result.Value.Parameters.Progression);
        Assert.Equal((StageRank.Normal, StatusResistDef.None), (enemy.Rank, enemy.StatusResist));
    }

    [Theory]
    [InlineData(""", "statusResist": { "burn": 1.5 }""", "stages[0].statusResist.burn", ContentErrorCodes.OutOfRange)]
    [InlineData(""", "statusResist": { "taunt": -0.1 }""", "stages[0].statusResist.taunt", ContentErrorCodes.OutOfRange)]
    [InlineData(""", "statusResist": { "poison": 1 }""", "stages[0].statusResist.poison", ContentErrorCodes.UnknownField)]
    public void Load_AWrongResistance_IsAnErrorNamingTheField(string fields, string field, string code)
    {
        var result = Read(fields);

        Assert.False(result.IsSuccess);
        var error = Assert.Single(result.Errors.Cast<ContentError>());
        Assert.Equal(("specie.json", field, code), (error.File, error.Field, error.Code));
    }

    [Fact]
    public void Load_AnUnknownRank_IsAnError()
    {
        var result = Read(""", "rank": "king" """);

        Assert.False(result.IsSuccess);
        Assert.Equal("specie.json", Assert.Single(result.Errors.Cast<ContentError>()).File);
    }

    [Fact]
    public void RealData_OnlyTheBossOfADungeonIsABoss_AndOnlyHeResists()
    {
        // SNZ-40: il Re dei Lumi è il boss del primo dungeon, e resiste alla spinta; gli altri sono nemici normali che non resistono a niente.
        var real = ContentLoader.Load(new DirectoryContentSource(RepositoryPaths.GameData)).Value;
        var bosses = real.Biomes.All.Select(biome => biome.Boss).OfType<SpeciesId>().ToHashSet();

        Assert.NotEmpty(bosses);
        Assert.All(real.Species.All.Where(species => !bosses.Contains(species.Id)).SelectMany(species => species.Stages),
            stage => Assert.Equal((StageRank.Normal, (StatusResistDef?)null), (stage.Rank, stage.StatusResist)));
        Assert.All(real.Species.All.Where(species => bosses.Contains(species.Id)).SelectMany(species => species.Stages),
            stage => Assert.Equal((StageRank.Boss, true), (stage.Rank, stage.Boss is not null)));
    }

    private static Sanzen.Core.Common.Result<ContentDb> Read(string stageFields)
    {
        var species = $$"""
            { "entries": [ { "id": "x_grub", "stages": [ { "id": "base", "visual": "x_grub", "brain": "chaser",
              "baseStats": { "maxHealth": 12, "damage": 3, "moveSpeed": 2 },
              "senses": { "sightDistance": 8, "sightDegrees": 120, "hearing": 1, "giveUpDistance": 16, "alertRadius": 6, "grudgeSeconds": 0 },
              "abilities": ["x_bite"]{{stageFields}} } ] } ] }
            """;
        using var data = new TestDataDirectory().WriteEmptyFiles(ContentCatalog.Standard)
            .Write("abilita.json", """{ "entries": [ { "id": "x_bite", "targeting": { "shape": "melee_arc", "range": 1.2, "arcDegrees": 60 }, "cooldownSeconds": 2, "effects": [ { "type": "damage" } ] } ] }""")
            .Write("specie.json", species);
        return ContentLoader.Load(data.Source);
    }
}
