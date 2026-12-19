using Sanzen.Core.Data.Ids;
using Sanzen.Core.Levels;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Levels;

/// <summary>
/// Che cosa si può fare in un luogo (SNZ-30, RF-40, RF-41): in città né si costruisce né si distrugge, e il baule non si apre;
/// i rompibili restano dove sono e fermano come prima. Negli altri luoghi tutto come prima.
/// </summary>
public class PlaceUseTests
{
    private static readonly string Folder = Path.Combine(RepositoryPaths.Root, "gioco", "livelli");

    private static IEnumerable<(string File, string Text)> GameFiles =>
        from path in Directory.EnumerateFiles(Folder, "*" + LevelLibrary.Extension, SearchOption.AllDirectories)
        select (Path.GetRelativePath(Folder, path).Replace('\\', '/'), File.ReadAllText(path));

    public static TheoryData<LevelKind> OtherKinds => [.. Enum.GetValues<LevelKind>().Where(kind => kind != LevelKind.Town)];

    [Theory]
    [InlineData(PlaceAct.Build)]
    [InlineData(PlaceAct.Break)]
    [InlineData(PlaceAct.OpenChest)]
    public void InTown_NothingIsBuiltBrokenOrOpened(PlaceAct act) => Assert.False(PlaceUse.Allows(LevelKind.Town, act));

    [Theory]
    [MemberData(nameof(OtherKinds))]
    public void ElsewhereEverythingIsAsBefore(LevelKind kind) =>
        Assert.All(Enum.GetValues<PlaceAct>(), act => Assert.True(PlaceUse.Allows(kind, act), $"{kind}: {act}"));

    [Theory]
    [InlineData(LevelMarkerKind.Chest)]
    [InlineData(LevelMarkerKind.Breakable)]
    [InlineData(LevelMarkerKind.Plot)]
    [InlineData(LevelMarkerKind.OreNode)]
    [InlineData(LevelMarkerKind.HerbNode)]
    public void InTown_AMarkerThatBuildsBreaksOrOpens_OffersNothing(LevelMarkerKind marker)
    {
        Assert.False(PlaceUse.Offers(LevelKind.Town, marker));
        Assert.True(PlaceUse.Offers(LevelKind.BaseCamp, marker));
        Assert.True(PlaceUse.Offers(LevelKind.Building, marker));
    }

    [Theory]
    [InlineData(LevelMarkerKind.Merchant)]
    [InlineData(LevelMarkerKind.Bed)]
    [InlineData(LevelMarkerKind.Portal)]
    [InlineData(LevelMarkerKind.Start)]
    public void InTown_TheOtherMarkersStay(LevelMarkerKind marker) => Assert.True(PlaceUse.Offers(LevelKind.Town, marker));

    // SNZ-351 (ND-09, D-98): l'albero della classe si apre alla gilda, col suo marcatore; nelle stanze del dungeon il marcatore non offre niente.
    [Theory]
    [InlineData(LevelKind.EntranceRoom)]
    [InlineData(LevelKind.Room)]
    [InlineData(LevelKind.BossRoom)]
    public void InTheDungeon_TheClassTreeMarker_OffersNothing(LevelKind room) => Assert.False(PlaceUse.Offers(room, LevelMarkerKind.ClassTree));

    [Theory]
    [InlineData(LevelKind.Town)]
    [InlineData(LevelKind.Building)]
    [InlineData(LevelKind.BaseCamp)]
    public void OutsideTheDungeon_TheClassTreeMarker_IsOffered(LevelKind place) => Assert.True(PlaceUse.Offers(place, LevelMarkerKind.ClassTree));

    [Fact]
    public void TheClassTreeMarker_IsReadFromItsLine()
    {
        var errors = new List<Sanzen.Core.Data.Validation.ContentError>();
        var room = LevelSample.Room.ReplaceLineEndings("\n").Replace("marcatori\n", "marcatori\nalbero_classe 2 1 3\n");

        var level = LevelReader.Read("prova/sala.livello", room, errors);

        Assert.Empty(errors);
        var marker = Assert.Single(level!.Markers, marker => marker.Kind == LevelMarkerKind.ClassTree);
        Assert.Equal((2, 1, 3), (marker.X, marker.Layer, marker.Z));
    }

    [Fact]
    public void ABreakablePiece_BreaksOnlyOutsideTheTown()
    {
        var barrel = LevelSample.Content.Pieces.Get(new PieceId("barile"));
        var wall = LevelSample.Content.Pieces.Get(new PieceId("muro_pietra_chiara"));
        Assert.True(barrel.Breakable);

        Assert.False(PlaceUse.Breaks(LevelKind.Town, barrel));
        Assert.True(PlaceUse.Breaks(LevelKind.Region, barrel));
        Assert.True(PlaceUse.Breaks(LevelKind.Building, barrel));
        Assert.False(PlaceUse.Breaks(LevelKind.Region, wall));
    }

    // La città vera (SNZ-30): il portale verso la regione, in fondo alla strada, e lo spazio libero per l'orologio (SNZ-135).
    [Fact]
    public void TheRealTown_HasThePortal_AndLeavesTheClockSpaceFree()
    {
        var town = LevelLibrary.Load(GameFiles, LevelSample.Content).Value.PlanOf("citta");

        var portal = Assert.Single(town.Markers, marker => marker.Kind == LevelMarkerKind.Portal);
        Assert.Contains(town.Pieces, placed => placed.Piece.Id.Value == "portale" && MathF.Abs(placed.X - portal.X) <= 2f && placed.Z < portal.Z);
        Assert.True(PlaceUse.Offers(town.Level.Kind, LevelMarkerKind.Portal));
        Assert.DoesNotContain(town.Boxes, box => (box.Walk || box.Camera) && box.X1 > 33f && box.X0 < 37f && box.Z1 > 21f && box.Z0 < 25f && box.Y1 > 0f);
        Assert.DoesNotContain(town.Pieces, placed => placed.Piece.BlocksWalk && placed.X > 33f && placed.X < 37f && placed.Z > 21f && placed.Z < 25f);
    }

    // La città vera: la bottega del fabbro ci porta i suoi barili e il suo baule. Restano e fermano, ma non si rompono né si aprono.
    [Fact]
    public void TheRealTown_KeepsTheSmithsBarrelsAndChest_ButNothingBreaksOrOpens()
    {
        var library = LevelLibrary.Load(GameFiles, LevelSample.Content).Value;
        var town = library.PlanOf("citta");
        var smithy = library.PlanOf("bottega_fabbro");
        Assert.Equal(LevelKind.Town, town.Level.Kind);

        var barrels = town.Pieces.Where(placed => placed.Piece.Breakable).ToList();
        Assert.NotEmpty(barrels);
        Assert.Contains(town.Boxes, box => box.Breakable && box.Walk);
        Assert.DoesNotContain(barrels, placed => PlaceUse.Breaks(town.Level.Kind, placed.Piece));
        Assert.Contains(town.Markers, marker => marker.Kind == LevelMarkerKind.Chest);
        Assert.False(PlaceUse.Offers(town.Level.Kind, LevelMarkerKind.Chest));
        Assert.All(town.Markers.Where(marker => marker.Kind == LevelMarkerKind.Merchant), marker => Assert.True(PlaceUse.Offers(town.Level.Kind, marker.Kind)));
        Assert.Equal(["blacksmith", "herbalist"], town.Markers.Where(marker => marker.Kind == LevelMarkerKind.Merchant).Select(marker => marker.Id).Order(StringComparer.Ordinal));

        // La stessa bottega da sola, che non è una città: i barili si rompono e il baule si apre come prima.
        Assert.All(smithy.Pieces.Where(placed => placed.Piece.Breakable), placed => Assert.True(PlaceUse.Breaks(smithy.Level.Kind, placed.Piece)));
        Assert.Contains(smithy.Markers, marker => marker.Kind == LevelMarkerKind.Chest && PlaceUse.Offers(smithy.Level.Kind, marker.Kind));
    }
}
