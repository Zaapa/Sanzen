using Sanzen.Core.Data.Validation;
using Sanzen.Core.Levels;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Levels;

/// <summary>La lettura di un <c>.livello</c> (ARCHITETTURA §7.5, SNZ-108): ogni errore dice il file, la riga e il motivo.</summary>
public class LevelReaderTests
{
    private const string File = "prova/sala.livello";

    [Fact]
    public void AGoodFile_IsRead()
    {
        var errors = new List<ContentError>();
        var level = LevelReader.Read(File, LevelSample.Room, errors);

        Assert.Empty(errors);
        Assert.NotNull(level);
        Assert.Equal(("sala", LevelKind.Room, true, "cripta", 5), (level.Name, level.Kind, level.Indoor, level.Surroundings, level.Seed));
        Assert.Equal((10, 6, 10), (level.Width, level.Layers, level.Depth));
        Assert.Equal(100, level.Cells.Count(cell => cell.Layer == 0));
        Assert.Contains(new LevelCell(4, 0, 9, "pavimento_pietra_scura", null), level.Cells);
        Assert.DoesNotContain(level.Cells, cell => cell is { X: 4, Layer: 1, Z: 9 });
        var torch = Assert.Single(level.Copies);
        Assert.Equal(("torcia", 5f, 1.5f, 1.5f, 180f, 1f), (torch.Piece, torch.X, torch.Y, torch.Z, torch.Degrees, torch.Scale));
        Assert.Equal(new LevelLightSpec(2.2f, 8f, true), torch.Light);
        var exit = level.Markers[0];
        Assert.Equal((LevelMarkerKind.Exit, LevelSide.South, 2), (exit.Kind, exit.Side, exit.Width));
        Assert.Equal([(4, 9), (5, 9)], exit.Cells);
    }

    // SNZ-165: i luoghi in cui si passa in prima persona sono scritti, nella scena della camera, con le parole della riga «tipo».
    [Theory]
    [InlineData("citta", LevelKind.Town)]
    [InlineData("campo_base", LevelKind.BaseCamp)]
    [InlineData("stanza_boss", LevelKind.BossRoom)]
    public void AKindWord_IsTheKindOfTheTipoLine(string word, LevelKind kind)
    {
        Assert.True(LevelReader.TryKind(word, out var read));
        Assert.Equal(kind, read);
    }

    [Theory]
    [InlineData("dungeon")]
    [InlineData("Citta")]
    [InlineData("")]
    public void AnUnknownKindWord_IsNotAKind(string word) => Assert.False(LevelReader.TryKind(word, out _));

    // SNZ-30: il mercante dice chi è, con l'id di mercanti.json; gli altri marcatori col solo posto non hanno id.
    [Fact]
    public void AMerchant_SaysWhoItIs()
    {
        var level = Read(LevelSample.Room.ReplaceLineEndings("\n").Replace("nemico 3 1 3", "mercante 3 1 3 blacksmith  // dietro il bancone"));

        var merchant = Assert.Single(level.Markers, marker => marker.Kind == LevelMarkerKind.Merchant);
        Assert.Equal((3, 1, 3, "blacksmith"), (merchant.X, merchant.Layer, merchant.Z, merchant.Id));
        Assert.All(level.Markers.Where(marker => marker.Kind != LevelMarkerKind.Merchant), marker => Assert.Null(marker.Id));
    }

    // SNZ-368: la bacheca della gilda è un marcatore col solo posto, come il baule; il bancone delle segretarie dice il dialogo che apre.
    [Fact]
    public void TheBoardAndTheDesk_AreMarkersWithTheirPlace()
    {
        var level = Read(LevelSample.Room.ReplaceLineEndings("\n").Replace("nemico 3 1 3", "bacheca 3 1 1  // gli annunci\nbancone 6 1 2 guild_clerk"));

        var board = Assert.Single(level.Markers, marker => marker.Kind == LevelMarkerKind.QuestBoard);
        var desk = Assert.Single(level.Markers, marker => marker.Kind == LevelMarkerKind.QuestDesk);
        Assert.Equal((3, 1, 1, null), (board.X, board.Layer, board.Z, board.Id));
        Assert.Equal((6, 1, 2, "guild_clerk"), (desk.X, desk.Layer, desk.Z, desk.Id));
    }

    // SNZ-40: i punti della sala del boss hanno la loro parola, e il nome è la parola; la chiusura prende il lato del bordo su cui sta e la
    // larghezza di un'uscita; una copia può dire il suo gruppo in coda, dopo la luce.
    [Fact]
    public void TheMarkersOfTheBossRoom_AreNamedPoints_AndACopySaysItsGroup()
    {
        var level = Read(LevelSample.Room.ReplaceLineEndings("\n")
            .Replace("nemico 3 1 3", "boss 3 1 3 180\nrinforzo 1 1 1\nrinforzo 8 1 1\nchiusura 4 1 9\nchiusura 0 1 4 larga 3\nportale_vittoria 5 1 2")
            .Replace("torcia 5 1.5 1.5 180 luce 2.2 8 ombra", "torcia 5 1.5 1.5 180 luce 2.2 8 ombra gruppo buio\ntorcia 6 1.5 1.5 180 gruppo buio\ntorcia 7 1.5 1.5 180"));

        var points = level.Markers.Where(marker => marker.Kind == LevelMarkerKind.Point).ToList();
        Assert.Equal([BossPoints.Boss, BossPoints.Summon, BossPoints.Summon, BossPoints.Closure, BossPoints.Closure, BossPoints.Exit], points.Select(point => point.Id));
        Assert.Equal((3, 3, 2), (points[0].X, points[0].Z, points[0].Quarter));
        Assert.Equal((LevelSide.South, 2), (points[3].Side, points[3].Width));
        Assert.Equal([(4, 9), (5, 9)], points[3].Cells);
        Assert.Equal((LevelSide.West, 3), (points[4].Side, points[4].Width));
        Assert.Equal([(0, 4), (0, 5), (0, 6)], points[4].Cells);
        Assert.Equal([BossPoints.DarkGroup, BossPoints.DarkGroup, null], level.Copies.Select(copy => copy.Group));
        Assert.Equal(new LevelLightSpec(2.2f, 8f, true), level.Copies[0].Light);
    }

    [Theory]
    [InlineData("nemico 3 1 3", "chiusura 3 1 3")] // non sta sul bordo
    [InlineData("nemico 3 1 3", "boss 3 1 3 45")]
    [InlineData("nemico 3 1 3", "rinforzo 3 1 3 goblin")]
    [InlineData("torcia 5 1.5 1.5 180 luce 2.2 8 ombra", "torcia 5 1.5 1.5 180 luce 2.2 8 ombra gruppo")]
    [InlineData("torcia 5 1.5 1.5 180 luce 2.2 8 ombra", "torcia 5 1.5 1.5 180 gruppo Buio!")]
    public void AWrongBossMarkerOrGroup_IsAnError(string right, string wrong)
    {
        var errors = new List<ContentError>();
        LevelReader.Read(File, LevelSample.Room.ReplaceLineEndings("\n").Replace(right, wrong), errors);

        Assert.Contains(errors, error => error.Code == LevelErrorCodes.Line);
    }

    // SNZ-27: una struttura in cui si lavora dice quale, con l'id di strutture.json.
    [Fact]
    public void AStructure_SaysWhichItIs()
    {
        var level = Read(LevelSample.Room.ReplaceLineEndings("\n").Replace("nemico 3 1 3", "struttura 3 1 3 forge  // l'incudine"));

        var structure = Assert.Single(level.Markers, marker => marker.Kind == LevelMarkerKind.Structure);
        Assert.Equal((3, 1, 3, "forge"), (structure.X, structure.Layer, structure.Z, structure.Id));
    }

    [Fact]
    public void TheTurnsOfALayer_WinOverTheLegend()
    {
        var level = Read("""
            sanzen-livello 1
            nome sala
            tipo edificio
            dimensioni 3 1 2
            legenda
            f finestra 90
            strato 0
            fff
            f.f
            giri 0
            .2.
            3.0
            """);

        Assert.Equal([1, 2, 1, 3, 0], level.Cells.Select(cell => cell.Quarter));
    }

    [Fact]
    public void WindowsLineEndings_AreTheSame() =>
        Assert.Equal(Read(LevelSample.Room).Cells, Read(LevelSample.Room.ReplaceLineEndings("\r\n")).Cells);

    [Theory]
    [InlineData("sanzen-livello 1", "sanzen-livello 2", 1, LevelErrorCodes.Header)]
    [InlineData("tipo stanza", "tipo castello", 3, LevelErrorCodes.Line)]
    [InlineData("tipo stanza", "colore rosso", 3, LevelErrorCodes.Line)]
    [InlineData("seme 5", "tipo stanza", 5, LevelErrorCodes.Repeated)]
    [InlineData("dimensioni 10 6 10", "dimensioni 10 6", 6, LevelErrorCodes.Line)]
    [InlineData("M muro_pietra_scura", "# muro_pietra_scura", 10, LevelErrorCodes.Repeated)]
    [InlineData("M muro_pietra_scura", "M muro_pietra_scura 45", 10, LevelErrorCodes.Line)]
    [InlineData("strato 3\nMMMMMMMMMM", "strato 3\nMMMMM?MMMM", 46, LevelErrorCodes.UnknownSymbol)]
    [InlineData("strato 3\nMMMMMMMMMM", "strato 3\nMMMMMMMMM", 46, LevelErrorCodes.LayerSize)]
    [InlineData("strato 3\nMMMMMMMMMM", "strato 3", 45, LevelErrorCodes.LayerSize)]
    [InlineData("strato 3\nMMMMMMMMMM", "strato 3\nMMMMMMMMMM\nMMMMMMMMMM", 56, LevelErrorCodes.LayerSize)]
    [InlineData("strato 3\n", "strato 2\n", 45, LevelErrorCodes.Repeated)]
    [InlineData("strato 3\n", "strato 9\n", 45, LevelErrorCodes.Line)]
    [InlineData("strato 3\n", "giri 3\n", 46, LevelErrorCodes.Line)]
    [InlineData("torcia 5 1.5 1.5 180", "torcia 5 1,5 1.5 180", 80, LevelErrorCodes.Line)]
    [InlineData("torcia 5 1.5 1.5 180", "torcia 50 1.5 1.5 180", 80, LevelErrorCodes.Outside)]
    [InlineData("luce 2.2 8 ombra", "luce 2.2", 80, LevelErrorCodes.Line)]
    [InlineData("nemico 3 1 3", "drago 3 1 3", 84, LevelErrorCodes.UnknownMarker)]
    [InlineData("nemico 3 1 3", "nemico 3 1 10", 84, LevelErrorCodes.Outside)]
    [InlineData("nemico 3 1 3", "nemico 3 1", 84, LevelErrorCodes.Line)]
    [InlineData("nemico 3 1 3", "nemico 3 1 3 blacksmith", 84, LevelErrorCodes.Line)]
    [InlineData("nemico 3 1 3", "mercante 3 1 3", 84, LevelErrorCodes.Line)]
    [InlineData("nemico 3 1 3", "mercante 3 1 3 Fabbro", 84, LevelErrorCodes.Line)]
    [InlineData("nemico 3 1 3", "mercante 3 1 3 blacksmith herbalist", 84, LevelErrorCodes.Line)]
    [InlineData("nemico 3 1 3", "struttura 3 1 3", 84, LevelErrorCodes.Line)]
    [InlineData("uscita sud 4 1 9", "uscita 4 1 9", 83, LevelErrorCodes.Line)]
    [InlineData("uscita sud 4 1 9", "uscita sud 9 1 9", 83, LevelErrorCodes.Outside)]
    public void AMistake_NamesFileLineAndReason(string right, string wrong, int line, string code)
    {
        Assert.Contains(right, LevelSample.Room.ReplaceLineEndings("\n"));
        var errors = new List<ContentError>();
        var level = LevelReader.Read(File, LevelSample.Room.ReplaceLineEndings("\n").Replace(right, wrong), errors);

        Assert.Null(level);
        Assert.Contains(errors, error => error.File == $"{File}:{line}" && error.Code == code);
    }

    // Un numero che non è un numero passa ogni confronto, e uno enorme costa minuti e gigabyte.
    [Theory]
    [InlineData("torcia 5 1.5 1.5 180", "torcia NaN 1.5 1.5 180", 80)]
    [InlineData("torcia 5 1.5 1.5 180", "torcia Infinity 1.5 1.5 180", 80)]
    [InlineData("torcia 5 1.5 1.5 180", "torcia 5 NaN 1.5 180", 80)]
    [InlineData("torcia 5 1.5 1.5 180", "torcia 5 -Infinity 1.5 180", 80)]
    [InlineData("torcia 5 1.5 1.5 180", "torcia 5 99999999999999999999999999999999999999999999999999 1.5 180", 80)]
    [InlineData("torcia 5 1.5 1.5 180", "torcia 5 33 1.5 180", 80)]
    [InlineData("torcia 5 1.5 1.5 180", "torcia 5 -2 1.5 180", 80)]
    [InlineData("torcia 5 1.5 1.5 180", "torcia 5 1.5 NaN 180", 80)]
    [InlineData("torcia 5 1.5 1.5 180", "torcia 5 1.5 1.5 NaN", 80)]
    [InlineData("torcia 5 1.5 1.5 180", "torcia 5 1.5 1.5 3600000000", 80)]
    [InlineData("torcia 5 1.5 1.5 180", "torcia 5 1.5 1.5 180 scala NaN", 80)]
    [InlineData("torcia 5 1.5 1.5 180", "torcia 5 1.5 1.5 180 scala 301", 80)]
    [InlineData("torcia 5 1.5 1.5 180", "torcia 5 1.5 1.5 180 scala 0", 80)]
    [InlineData("torcia 5 1.5 1.5 180", "torcia 5 1.5 1.5 180 scala 0.00001", 80)]
    [InlineData("luce 2.2 8", "luce NaN 8", 80)]
    [InlineData("luce 2.2 8", "luce 2.2 Infinity", 80)]
    [InlineData("luce 2.2 8", "luce 1000 8", 80)]
    [InlineData("luce 2.2 8", "luce 2.2 1000", 80)]
    [InlineData("luce 2.2 8", "luce 0 8", 80)]
    [InlineData("marcatori\n", "semina\nerba_alta NaN su pavimento_pietra_scura\nmarcatori\n", 83)]
    [InlineData("marcatori\n", "semina\nerba_alta Infinity su pavimento_pietra_scura\nmarcatori\n", 83)]
    [InlineData("marcatori\n", "semina\nerba_alta 20000 su pavimento_pietra_scura\nmarcatori\n", 83)]
    [InlineData("marcatori\n", "semina\nerba_alta 0 su pavimento_pietra_scura\nmarcatori\n", 83)]
    [InlineData("marcatori\n", "semina\nerba_alta -1 su pavimento_pietra_scura\nmarcatori\n", 83)]
    [InlineData("nemico 3 1 3", "luce 3 1 3 NaN 8", 84)]
    public void ANumberOutOfItsRange_NamesFileAndLine(string right, string wrong, int line)
    {
        var errors = new List<ContentError>();
        var level = LevelReader.Read(File, LevelSample.Room.ReplaceLineEndings("\n").Replace(right, wrong), errors);

        Assert.Null(level);
        var error = Assert.Single(errors);
        Assert.Equal($"{File}:{line}", error.File);
        Assert.Contains(error.Code, new[] { ContentErrorCodes.OutOfRange, LevelErrorCodes.Outside });
        Assert.Contains("∉", error.Detail, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("nome sala            // il nome del file\n", "nome")]
    [InlineData("ambiente chiuso cripta\n", "ambiente")]
    [InlineData("dimensioni 10 6 10\n", "dimensioni")]
    public void AMissingLineOfTheHeader_IsNamed(string line, string part)
    {
        var errors = new List<ContentError>();
        LevelReader.Read(File, LevelSample.Room.ReplaceLineEndings("\n").Replace(line, string.Empty), errors);

        Assert.Contains(errors, error => error.Code == LevelErrorCodes.MissingPart && error.Field == part);
    }

    [Theory]
    [InlineData("")]
    [InlineData("sanzen-livello 1")]
    [InlineData("sanzen-livello 1\nnome a\ntipo stanza\nambiente chiuso cripta\ndimensioni 2 1 2")]
    [InlineData("sanzen-livello 1\nnome\ntipo\nambiente\ndimensioni 2 1 2\nstrato\nstrato 0\naa")]
    [InlineData("sanzen-livello 1\ndimensioni 99999999999999999999 1 1")]
    [InlineData("{ \"entries\": [] }")]
    public void ATruncatedOrStrangeFile_IsAnErrorAndNotACrash(string text)
    {
        var errors = new List<ContentError>();

        Assert.Null(LevelReader.Read(File, text, errors));
        Assert.NotEmpty(errors);
        Assert.All(errors, error => Assert.Matches(@"^prova/sala\.livello:[1-9]\d*$", error.File));
    }

    [Fact]
    public void AllTheMistakes_AreReportedTogether()
    {
        var errors = new List<ContentError>();
        LevelReader.Read(File, LevelSample.Room.Replace("nemico 3 1 3", "drago 3 1 3").Replace("seme 5", "seme cinque"), errors);

        Assert.Equal([$"{File}:5", $"{File}:84"], errors.Select(error => error.File));
    }

    private static Level Read(string text)
    {
        var errors = new List<ContentError>();
        var level = LevelReader.Read(File, text, errors);
        Assert.Empty(errors);
        return level!;
    }
}
