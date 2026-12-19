using Sanzen.Core.Data.Validation;
using Sanzen.Core.Levels;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Levels;

// SNZ-368: nella gilda della città la bacheca degli incarichi e il bancone delle segretarie si aprono con E dai loro marcatori, uno per tipo,
// davanti ai pezzi che si vedono (bab_bacheca sul muro a nord, bab_bancone col davanti verso la porta).
public class GuildMarkersTests
{
    private const string File = "edifici/citta_gilda.livello";

    private static Level Guild()
    {
        var errors = new List<ContentError>();
        var level = LevelReader.Read(File, System.IO.File.ReadAllText(Path.Combine(RepositoryPaths.Root, "gioco", "livelli", File)), errors);
        Assert.Empty(errors);
        return level!;
    }

    [Fact]
    public void TheGuild_HasOneBoardAndOneDesk()
    {
        var markers = Guild().Markers;

        Assert.Single(markers, marker => marker.Kind == LevelMarkerKind.QuestBoard);
        Assert.NotNull(Assert.Single(markers, marker => marker.Kind == LevelMarkerKind.QuestDesk).Id);
    }

    [Fact]
    public void TheBoardAndTheDesk_StandBesideTheirPieces()
    {
        var guild = Guild();
        var board = guild.Markers.Single(marker => marker.Kind == LevelMarkerKind.QuestBoard);
        var desk = guild.Markers.Single(marker => marker.Kind == LevelMarkerKind.QuestDesk);

        Assert.Contains(guild.Copies, copy => copy.Piece == "bab_bacheca" && Near(copy.X, copy.Z, board, 2f));
        Assert.Contains(guild.Copies, copy => copy.Piece == "bab_bancone" && Near(copy.X, copy.Z, desk, 1.5f));
    }

    private static bool Near(float x, float z, LevelMarker marker, float reach) =>
        MathF.Abs(x - (marker.X + 0.5f)) <= reach && MathF.Abs(z - (marker.Z + 0.5f)) <= reach;
}
