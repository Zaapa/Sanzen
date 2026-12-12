using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Data.Validation;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Data;

/// <summary>I pezzi d'ambiente di <c>pezzi.json</c> (ARCHITETTURA §7.5, SNZ-108).</summary>
public class PieceDefinitionTests
{
    [Fact]
    public void AWall_StopsEverythingAndCastsAShadow_UnlessItSaysOtherwise()
    {
        var wall = LevelSample.Content.Pieces.Get(new PieceId("muro_pietra_scura"));
        var floor = LevelSample.Content.Pieces.Get(new PieceId("pavimento_pietra_scura"));
        var limit = LevelSample.Content.Pieces.Get(new PieceId("limite"));

        Assert.Equal((true, true, true), (wall.BlocksWalk, wall.BlocksCamera, wall.CastsShadow));
        Assert.Equal((false, true, false), (floor.BlocksWalk, floor.BlocksCamera, floor.CastsShadow));
        Assert.Equal((true, false, null, null), (limit.BlocksWalk, limit.BlocksCamera, limit.Model, limit.Visual));
    }

    [Theory]
    [InlineData("\"model\": \"amb_a\", \"visual\": \"amb_a\"", "visual")]
    [InlineData("\"boxes\": [[0, 0, 0, 1, 1]]", "boxes[0]")]
    [InlineData("\"boxes\": [[0, 0, 0, 1, 1, 1], [1, 0, 0, 0, 1, 1]]", "boxes[1]")]
    [InlineData("\"blocksWalk\": false, \"blocksCamera\": false, \"boxes\": [[0, 0, 0, 1, 1, 1]]", "boxes")]
    [InlineData("\"ramp\": [0, 0, 0, 1, 1]", "ramp")]
    [InlineData("\"ramp\": [0, 1, 0, 1, 1, 1]", "ramp")]
    [InlineData("\"blocksWalk\": false, \"blocksCamera\": false, \"ramp\": [0, 0, 0, 1, 1, 1]", "ramp")]
    [InlineData("\"lowShare\": 1.5", "lowShare")]
    [InlineData("\"visibleTo\": 0", "visibleTo")]
    [InlineData("\"hides\": -1", "hides")]
    [InlineData("\"light\": { \"at\": [0, 1], \"color\": \"#ffffff\", \"energy\": 1, \"range\": 1 }", "light.at")]
    [InlineData("\"light\": { \"at\": [0, 1, 0], \"color\": \"giallo\", \"energy\": 1, \"range\": 1 }", "light.color")]
    [InlineData("\"light\": { \"at\": [0, 1, 0], \"color\": \"#ffffff\", \"energy\": 0, \"range\": 1 }", "light.energy")]
    [InlineData("\"light\": { \"at\": [0, 1, 0], \"color\": \"#ffffff\", \"energy\": 1, \"range\": 0 }", "light.range")]
    public void AWrongField_IsNamed(string fields, string field)
    {
        using var data = new TestDataDirectory().WriteEmptyFiles(ContentCatalog.Standard);
        data.Write("pezzi.json", $$"""{ "entries": [ { "id": "prova", {{fields}} } ] }""");

        var error = Assert.IsType<ContentError>(Assert.Single(ContentLoader.Load(data.Source).Errors));
        Assert.Equal(("pezzi.json", "prova", field), (error.File, error.EntryId, error.Field));
    }
}
