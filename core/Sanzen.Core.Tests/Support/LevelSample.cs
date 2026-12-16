using Sanzen.Core.Common;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Levels;

namespace Sanzen.Core.Tests.Support;

/// <summary>I luoghi delle prove, scritti nel testo, coi pezzi veri di <c>gioco/dati/pezzi.json</c>.</summary>
internal static class LevelSample
{
    /// <summary>Una stanza a posto: 8 × 8, alta 4, con la porta di 2 × 3 a sud, un nemico e una torcia; della tipologia <c>prova</c> (SNZ-168).</summary>
    public static readonly string Room = $"""
        sanzen-livello 1
        nome sala            // il nome del file
        tipo stanza prova
        ambiente chiuso cripta
        seme 5
        dimensioni 10 6 10

        legenda
        # pavimento_pietra_scura
        M muro_pietra_scura

        {RoomLayers}

        copie
        torcia 5 1.5 1.5 180 luce 2.2 8 ombra

        marcatori
        uscita sud 4 1 9
        nemico 3 1 3

        """;

    private static string RoomLayers => string.Join('\n', Enumerable.Range(0, 6).Select(layer =>
    {
        var wall = new string('M', 10);
        var door = layer is >= 1 and <= 3 ? "MMMM..MMMM" : layer == 0 ? "MMMM##MMMM" : wall;
        var row = layer is 0 or 5 ? "M########M" : "M........M";
        return $"strato {layer}\n{wall}\n{string.Concat(Enumerable.Repeat(row + "\n", 8))}{door}";
    }));

    public static ContentDb Content { get; } = ContentLoader.Load(new DirectoryContentSource(RepositoryPaths.GameData)).Value;

    public static Result<LevelLibrary> Load(params (string File, string Text)[] files) => LevelLibrary.Load(files, Content);

    public static LevelPlan Plan(string text, params (string File, string Text)[] others)
    {
        var library = Load([("sala.livello", text), .. others]);
        Assert.Empty(library.Errors);
        return library.Value.PlanOf("sala");
    }
}
