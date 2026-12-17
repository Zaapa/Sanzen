using System.Globalization;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Levels;

/// <summary>SNZ-261: ogni baule delle stanze del dungeon ha il suo marcatore <c>baule</c>, nella sua cella, e si apre.</summary>
public class RoomChestsTests
{
    private static string Rooms => Path.Combine(RepositoryPaths.Root, "gioco", "livelli", "stanze");

    [Fact]
    public void EveryTrunkOfTheRooms_HasItsMarker_OnItsCell()
    {
        var files = Directory.GetFiles(Rooms, "*.livello", SearchOption.AllDirectories);
        var trunks = 0;
        foreach (var file in files)
        {
            var lines = File.ReadAllLines(file).Select(line => line.Trim()).ToList();
            var split = lines.IndexOf("marcatori");
            Assert.True(split > 0, file);
            var markers = lines.Skip(split + 1).Where(line => line.StartsWith("baule ", StringComparison.Ordinal)).ToList();
            var pieces = lines.Take(split).Where(line => line.StartsWith("baule ", StringComparison.Ordinal)).Select(line => line.Split(' ')).ToList();
            foreach (var piece in pieces)
            {
                var cell = $"baule {(int)Math.Floor(double.Parse(piece[1], CultureInfo.InvariantCulture))} 1 {(int)Math.Floor(double.Parse(piece[3], CultureInfo.InvariantCulture))}";
                Assert.True(markers.Contains(cell), $"{Path.GetFileName(file)}: manca «{cell}»");
                trunks++;
            }

            Assert.Equal(pieces.Count, markers.Count);
        }

        Assert.True(trunks >= 30, $"{trunks} bauli nelle stanze");
    }
}
