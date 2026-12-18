using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Data.Validation;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Rules.Ai;

// SNZ-223: come combatte uno stadio sta nei dati (tactics in specie.json). Ogni specie dei dati veri combatte con lo stesso cervello e numeri suoi;
// un valore fuori misura è un errore che nomina il campo.
public class EnemyTacticsDataTests
{
    private const string Fields = """
        "dodgeChance": 0.3, "dodgeCooldownSeconds": 3, "dodgeMetres": 1.8, "dodgeSeconds": 0.3, "dodgeBackShare": 0.4, "ringMetres": 2.8,
        "circleStepDegrees": 30, "flankDegrees": 100, "retreatHealthShare": 0.3, "retreatChance": 0.4, "retreatSeconds": 6, "retreatPauseSeconds": 20, "retreatMetres": 6, "crowdMetres": 8, "spacingMetres": 1.6
        """;

    [Fact]
    public void Load_ReadsTheTactics()
    {
        var result = Read($$""", "tactics": { {{Fields}} }""");

        Assert.True(result.IsSuccess, string.Join("\n", result.Errors));
        Assert.Equal(new EnemyTactics(0.3, 3, 1.8, 0.3, 0.4, 2.8, 30, 100, 0.3, 0.4, 6, 20, 6, 8, 1.6), result.Value.Species.Get(new SpeciesId("x_grub")).Stages[0].Tactics);
    }

    [Theory]
    [InlineData("\"retreatChance\": 0.4", "\"retreatChance\": 1.5", "retreatChance")]
    [InlineData("\"retreatSeconds\": 6", "\"retreatSeconds\": 0", "retreatSeconds")]
    [InlineData("\"retreatPauseSeconds\": 20", "\"retreatPauseSeconds\": -1", "retreatPauseSeconds")]
    [InlineData("\"dodgeChance\": 0.3", "\"dodgeChance\": 1.2", "dodgeChance")]
    [InlineData("\"dodgeCooldownSeconds\": 3", "\"dodgeCooldownSeconds\": 0.1", "dodgeCooldownSeconds")]
    [InlineData("\"dodgeMetres\": 1.8", "\"dodgeMetres\": 0", "dodgeMetres")]
    [InlineData("\"retreatMetres\": 6", "\"retreatMetres\": 2", "retreatMetres")]
    [InlineData("\"flankDegrees\": 100", "\"flankDegrees\": 200", "flankDegrees")]
    public void Load_AWrongValue_IsAnErrorNamingTheField(string right, string wrong, string field)
    {
        var result = Read($$""", "tactics": { {{Fields.Replace(right, wrong, StringComparison.Ordinal)}} }""");

        Assert.False(result.IsSuccess);
        var error = Assert.Single(result.Errors.Cast<ContentError>());
        Assert.Equal(("specie.json", $"stages[0].tactics.{field}", ContentErrorCodes.OutOfRange), (error.File, error.Field, error.Code));
    }

    [Fact]
    public void RealData_EverySpeciesFightsWithTheSameBrainAndItsOwnNumbers()
    {
        var real = ContentLoader.Load(new DirectoryContentSource(RepositoryPaths.GameData)).Value;
        // Il boss (SNZ-40) combatte con le sue mosse, non con le tattiche del branco: non schiva e non aggira.
        var fighters = real.Species.All.Where(species => species.Stages.All(stage => stage.Boss is null)).ToList();
        var stages = fighters.SelectMany(species => species.Stages.Select(stage => (Name: $"{species.Id}/{stage.Id}", Stage: stage))).ToList();

        Assert.All(stages, each => Assert.True(each.Stage.Tactics is { DodgeChance: > 0 }, $"{each.Name}: senza tattiche, o non schiva mai"));
        Assert.Single(real.Species.All.SelectMany(species => species.Stages).Select(stage => stage.Brain).Distinct());
        Assert.Equal(fighters.Count, fighters.Select(species => species.Stages[0].Tactics).Distinct().Count());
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
