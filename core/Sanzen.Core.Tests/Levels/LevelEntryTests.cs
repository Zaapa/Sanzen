using Sanzen.Core.Levels;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Levels;

/// <summary>Dove arriva chi apre un luogo per provarlo (SNZ-131): al marcatore <c>inizio</c> o, se manca, in un punto calpestabile.</summary>
public class LevelEntryTests
{
    [Fact]
    public void WithTheStartMarker_ItIsThere()
    {
        var plan = LevelSample.Plan(LevelSample.Room.Replace("nemico 3 1 3", "inizio 3 1 3", StringComparison.Ordinal));

        Assert.Equal((3.5f, 0f, 3.5f), LevelEntry.Of(plan));
    }

    [Fact]
    public void WithoutTheStartMarker_ItIsOnTheFloorNearTheMiddle()
    {
        var plan = LevelSample.Plan(LevelSample.Room);

        var (x, y, z) = LevelEntry.Of(plan) ?? throw new Xunit.Sdk.XunitException("nessun punto");

        Assert.Equal(0f, y);
        Assert.InRange(x, 4f, 6f);
        Assert.InRange(z, 4f, 6f);
    }

    // Un pilastro di 4 × 4 m in mezzo alla stanza: si arriva accanto, sul pavimento, non dentro né sopra.
    [Fact]
    public void WhatStandsInTheMiddle_IsAvoided()
    {
        var text = LevelSample.Room.ReplaceLineEndings("\n").Replace("copie\n", "copie\nmuro_legno 5 0 5 0 scala 4\n", StringComparison.Ordinal);

        var (x, y, z) = LevelEntry.Of(LevelSample.Plan(text)) ?? throw new Xunit.Sdk.XunitException("nessun punto");

        Assert.Equal(0f, y);
        Assert.False(x is > 3f and < 7f && z is > 3f and < 7f, $"in {x} {z}, dentro il pilastro");
        Assert.InRange(x, 1f, 9f);
        Assert.InRange(z, 1f, 9f);
    }

    // Gli edifici non hanno l'inizio: chi apre la casa arriva sul suo pavimento, non sul tetto né in un arredo.
    [Fact]
    public void EveryLevelOfTheGame_HasAPointOnItsLowestFloor()
    {
        var folder = Path.Combine(RepositoryPaths.Root, "gioco", "livelli");
        var files = from path in Directory.EnumerateFiles(folder, "*" + LevelLibrary.Extension, SearchOption.AllDirectories)
                    select (Path.GetRelativePath(folder, path).Replace('\\', '/'), File.ReadAllText(path));
        var library = LevelLibrary.Load(files, LevelSample.Content);

        Assert.Empty(library.Errors);
        Assert.All(library.Value.All, level =>
        {
            var plan = library.Value.PlanOf(level.Name);
            var point = LevelEntry.Of(plan);
            Assert.True(point is { Y: < 0.5f }, $"{level.File}: {point}");
        });
    }

    [Fact]
    public void WithNothingToStandOn_ThereIsNoPoint()
    {
        const string Empty = """
            sanzen-livello 1
            nome sala
            tipo regione
            ambiente aperto autunno
            dimensioni 4 2 4
            strato 0
            ....
            ....
            ....
            ....
            marcatori
            luce 1 1 1 1 4
            """;

        Assert.Null(LevelEntry.Of(LevelSample.Plan(Empty)));
    }
}
