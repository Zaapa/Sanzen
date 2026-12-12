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
    public void WhatALevelNames_MustExist(string right, string wrong, int line, string code)
    {
        var text = LevelSample.Room.ReplaceLineEndings("\n");
        Assert.Contains(right, text);
        var library = LevelSample.Load(("prova/sala.livello", text.Replace(right, wrong)), ("edifici/capanna.livello", Hut));

        var error = Assert.IsType<ContentError>(Assert.Single(library.Errors));
        Assert.Equal(($"prova/sala.livello:{line}", code), (error.File, error.Code));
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
