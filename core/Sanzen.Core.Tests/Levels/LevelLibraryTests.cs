using System.Reflection;
using Sanzen.Core.Data.Localization;
using Sanzen.Core.Data.Validation;
using Sanzen.Core.Levels;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Levels;

/// <summary>Tutti i luoghi insieme (SNZ-108): ciò che uno nomina c'è, e l'impronta cambia se cambia un muro.</summary>
public class LevelLibraryTests
{
    private const string Hut = """
        sanzen-livello 1
        nome capanna
        tipo edificio
        dimensioni 4 2 2
        legenda
        m muro_legno
        strato 1
        mmmm
        m..m
        """;

    [Theory]
    [InlineData("M muro_pietra_scura", "M muro_di_gelato", 10, ContentErrorCodes.UnknownReference)]
    [InlineData("torcia 5", "lampada 5", 80, ContentErrorCodes.UnknownReference)]
    [InlineData("torcia 5", "cassa 5", 80, LevelErrorCodes.Line)]
    [InlineData("marcatori\n", "semina\nerba_alta 1 su prato\nmarcatori\n", 83, ContentErrorCodes.UnknownReference)]
    [InlineData("marcatori\n", "semina\nroccia 1 su pavimento_pietra_scura\nmarcatori\n", 83, LevelErrorCodes.Line)]
    [InlineData("marcatori\n", "edifici\nreggia 1 1 0\nmarcatori\n", 83, LevelErrorCodes.UnknownBuilding)]
    [InlineData("marcatori\n", "edifici\nsala 0 0 0\nmarcatori\n", 83, LevelErrorCodes.UnknownBuilding)]
    [InlineData("marcatori\n", "edifici\ncapanna 7 1 0\nmarcatori\n", 83, LevelErrorCodes.Outside)]
    [InlineData("marcatori\n", "edifici\ncapanna 1 7 90\nmarcatori\n", 83, LevelErrorCodes.Outside)]
    [InlineData("marcatori\n", "edifici\ncapanna 1 1 0\ncapanna 4 1 0\nmarcatori\n", 84, LevelErrorCodes.Overlap)]
    [InlineData("nome sala ", "nome salone ", 1, LevelErrorCodes.Line)]
    [InlineData("nemico 3 1 3", "mercante 3 1 3 goblin_king", 84, ContentErrorCodes.UnknownReference)]
    [InlineData("nemico 3 1 3", "struttura 3 1 3 throne", 84, ContentErrorCodes.UnknownReference)]
    public void WhatALevelNames_MustExist(string right, string wrong, int line, string code)
    {
        var text = LevelSample.Room.ReplaceLineEndings("\n");
        Assert.Contains(right, text);
        var library = LevelSample.Load(("prova/sala.livello", text.Replace(right, wrong)), ("edifici/capanna.livello", Hut));

        var error = Assert.IsType<ContentError>(Assert.Single(library.Errors));
        Assert.Equal(($"prova/sala.livello:{line}", code), (error.File, error.Code));
    }

    // Un prato di 256 × 256 con 16 copie per cella supera il tetto; e così le copie di tanti edifici insieme.
    [Fact]
    public void APlaceHasACeilingOnItsPieces_BuildingsAndSownOnesIncluded()
    {
        var ground = string.Join('\n', Enumerable.Repeat(new string('e', 256), 256));
        string Meadow(string rest) => $"sanzen-livello 1\nnome prato\ntipo regione\nambiente aperto autunno\nseme 1\ndimensioni 256 2 256\nlegenda\ne terreno_erba\nstrato 0\n{ground}\n{rest}\n";
        var packed = $"{Hut.ReplaceLineEndings("\n")}\ncopie\n{string.Join('\n', Enumerable.Repeat("cassa 1 0 1 0", 5000))}\n";
        var huts = string.Join('\n', Enumerable.Range(0, 100).Select(i => $"capanna {i % 10 * 5} {i / 10 * 5} 0"));

        Assert.Empty(LevelSample.Load(("prato.livello", Meadow("semina\nerba_alta 2 su terreno_erba"))).Errors);
        var sown = Assert.IsType<ContentError>(Assert.Single(LevelSample.Load(("prato.livello", Meadow("semina\nerba_alta 16 su terreno_erba"))).Errors));
        Assert.Equal(("prato.livello:267", LevelErrorCodes.TooMany), (sown.File, sown.Code));
        var built = Assert.IsType<ContentError>(Assert.Single(LevelSample.Load(("prato.livello", Meadow($"edifici\n{huts}")), ("capanna.livello", packed)).Errors));
        Assert.Equal(("prato.livello:358", LevelErrorCodes.TooMany), (built.File, built.Code));

        // Ciò che è sparso cade anche sul pavimento degli edifici.
        var floor = $"sanzen-livello 1\nnome capanna\ntipo edificio\ndimensioni 250 2 250\nlegenda\ne terreno_erba\nstrato 0\n{string.Join('\n', Enumerable.Repeat(new string('e', 250), 250))}\n";
        var bare = Meadow("edifici\ncapanna 1 1 0\nsemina\nerba_alta 7 su terreno_erba").Replace(ground, string.Join('\n', Enumerable.Repeat(new string('.', 256), 256)));
        Assert.Empty(LevelSample.Load(("prato.livello", bare), ("capanna.livello", floor)).Errors);
        var inside = Assert.Single(LevelSample.Load(("prato.livello", bare.Replace("erba_alta 7", "erba_alta 8")), ("capanna.livello", floor)).Errors);
        Assert.Equal(LevelErrorCodes.TooMany, inside.Code);
    }

    [Fact]
    public void TwoFilesWithTheSameName_AreAnError()
    {
        var library = LevelSample.Load(("a/sala.livello", LevelSample.Room), ("b/sala.livello", LevelSample.Room));

        Assert.Equal(LevelErrorCodes.Repeated, Assert.Single(library.Errors).Code);
    }

    [Fact]
    public void TheHash_FollowsTheLevels_NotTheirOrderNorTheLineEndings()
    {
        var room = LevelSample.Room.ReplaceLineEndings("\n");
        var hash = LevelSample.Load(("sala.livello", room), ("capanna.livello", Hut)).Value.ContentHash;

        Assert.NotEqual(LevelSample.Content.ContentHash, hash);
        Assert.Equal(hash, LevelSample.Load(("capanna.livello", Hut.ReplaceLineEndings("\r\n")), ("sala.livello", room.ReplaceLineEndings("\r\n"))).Value.ContentHash);
        Assert.NotEqual(hash, LevelSample.Load(("sala.livello", room.Replace("seme 5", "seme 6")), ("capanna.livello", Hut)).Value.ContentHash);
    }

    [Fact]
    public void EveryErrorCode_IsTranslated()
    {
        var table = TranslationTable.Parse(File.ReadAllText(Path.Combine(RepositoryPaths.Root, "gioco", "testi", "testi.csv"))).Value;
        var codes = typeof(LevelErrorCodes).GetFields(BindingFlags.Public | BindingFlags.Static).Select(field => (string)field.GetValue(null)!).ToList();

        Assert.NotEmpty(codes);
        Assert.Empty(from code in codes from language in Languages.Supported where !table.Has($"error.content.{code}", language) select $"{code} {language}");
    }
}
