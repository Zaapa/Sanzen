using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Data.Validation;
using Sanzen.Core.Levels;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Levels;

/// <summary>
/// SNZ-399: la grata della sala del boss è la copia posata nel vano della chiusura di un pezzo che ha la sua chiusa (<c>closed</c>): aperta la
/// disegna il livello, e il gioco ci mette la chiusa allo scontro. Un vano senza quella copia non ne ha una.
/// </summary>
public class BossGratesTests
{
    private static readonly PieceId Open = new("cancello_arena_aperto");
    private static readonly PieceId Closed = new("cancello_arena");

    [Fact]
    public void TheOpenGrate_HasItsClosedPiece_InTheData()
    {
        var open = LevelSample.Content.Pieces.Get(Open);
        Assert.Equal(Closed, open.Closed);
        Assert.False(open.BlocksWalk);
        Assert.True(LevelSample.Content.Pieces.Get(Closed).BlocksWalk);
        Assert.Null(LevelSample.Content.Pieces.Get(Closed).Closed);
    }

    // Un «closed» che punta a un pezzo che non c'è è un errore del suo campo, con la sua voce.
    [Fact]
    public void AClosedPiece_ThatDoesNotExist_IsAnUnknownReference()
    {
        using var data = new TestDataDirectory()
            .Write("pezzi.json", """{ "entries": [ { "id": "grata_aperta", "blocksWalk": false, "blocksCamera": false, "closed": "grata_chiusa" }, { "id": "grata_buona", "blocksWalk": false, "blocksCamera": false, "closed": "grata_aperta" } ] }""");

        var errors = ContentLoader.Load(data.Source, new ContentCatalog([new ContentFile<PieceId, PieceDef>("pezzi.json")])).Errors.OfType<ContentError>().ToList();

        Assert.Contains(errors, error => error.File == "pezzi.json" && error.EntryId == "grata_aperta" && error.Field == "closed" && error.Code == ContentErrorCodes.UnknownReference);
        Assert.DoesNotContain(errors, error => error.EntryId == "grata_buona");
    }

    [Fact]
    public void TheGrate_IsTheCopyInTheDoorway_OfAPieceThatCloses()
    {
        // La chiusura sul bordo sud (celle 4 e 5, z 9); la grata aperta posata sul mezzo del vano, come l'arco della sala del trono.
        var plan = Room("cancello_arena_aperto 5 0 9 0\ncancello_arena_aperto 2 0 2 0\nbarile 5 0 8.5 0\n", "chiusura 4 1 9\n");
        var door = Door(plan);
        var grate = BossGrates.Find(plan, door);
        Assert.NotNull(grate);
        Assert.Equal(Open, grate.Value.Piece.Id);
        Assert.Equal((5f, 0f, 9f), (grate.Value.X, grate.Value.Y, grate.Value.Z));
    }

    [Fact]
    public void ADoorway_WithoutTheGrate_HasNone()
    {
        // Una grata lontana dal vano, e nel vano un pezzo che non si chiude: nessuna grata.
        var plan = Room("cancello_arena_aperto 2 0 2 0\ncancello_arena 5 0 9 0\n", "chiusura 4 1 9\n");
        Assert.Null(BossGrates.Find(plan, Door(plan)));
    }

    private static LevelPlan Room(string copies, string markers) =>
        LevelSample.Plan(LevelSample.Room.ReplaceLineEndings("\n").Replace("copie\n", "copie\n" + copies).Replace("marcatori\n", "marcatori\n" + markers));

    private static LevelMarker Door(LevelPlan plan) =>
        plan.Markers.Single(marker => marker.Kind == LevelMarkerKind.Point && marker.Id == BossPoints.Closure);
}
