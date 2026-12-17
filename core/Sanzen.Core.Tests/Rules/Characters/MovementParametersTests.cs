using Sanzen.Core.Rules.Characters;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Rules.Characters;

// T-004: la velocità è un parametro (RNF-05), letto dal file provvisorio finché T-002 non porta
// parametri.json.
public class MovementParametersTests
{
    [Fact]
    public void FromJson_ReadsThePlayerSection()
    {
        var parsed = MovementParameters.FromJson("""{ "player": { "moveSpeed": 4.5, "runSpeed": 8, "runMaxDegrees": 100, "gaitAcceleration": 15, "strikeSeconds": 0.5, "standHeight": 1.8, "crouchHeight": 1.45, "crouchSpeed": 2.5, "slideStartShare": 1.1, "slideEndShare": 0.3, "slideSeconds": 0.8, "slideRestSeconds": 0.5, "dashStartShare": 3.05, "dashEndShare": 0.3, "dashSeconds": 0.3, "dashRestSeconds": 1.0, "dashWalkSeconds": 0.5, "dashDodgeSeconds": 0.15, "jumpHeight": 1.1, "jumpEarlySeconds": 0.12, "jumpLateSeconds": 0.1, "airAcceleration": 6, "gravity": 15, "maxFallSpeed": 20, "maxSlopeDegrees": 45, "mapSpeed": 2 } }""");

        Assert.True(parsed.IsSuccess);
        Assert.Equal(new MovementParameters(4.5f, 8f, 100f, 15f, 0.5f, 1.8f, 1.45f, 2.5f, TestMovement.Slide, TestMovement.Dash, TestMovement.Jump, 15f, 20f, 45f, 2f), parsed.Value);
    }

    [Theory]
    [InlineData("""{ "player": { "moveSpeed": 0 } }""")]
    [InlineData("""{ "player": { "moveSpeed": -2 } }""")]
    [InlineData("""{ "player": { } }""")]
    [InlineData("""{ "player": { "moveSpeed": "5" } }""")]
    [InlineData("""{ "player": { "moveSpeed": 5, "flySpeed": 8 } }""")]
    [InlineData("""{ "player": """)]
    public void FromJson_WithAMissingOrInvalidSpeed_FailsNamingThePath(string json)
    {
        var parsed = MovementParameters.FromJson(json);

        Assert.False(parsed.IsSuccess);
        Assert.Contains(parsed.Errors, error => error.Detail.Contains("player.moveSpeed", StringComparison.Ordinal));
    }

    // SNZ-110: la caduta e la pendenza. SNZ-111: la corsa. SNZ-112: chi si accovaccia è più basso e più lento. SNZ-119: scivolando non si guadagna sulla corsa. SNZ-113: il dash frena, e non si schiva dopo la fine.
    [Theory]
    [InlineData("\"gravity\": 15", "\"gravity\": 0", "player.gravity")]
    [InlineData("\"maxFallSpeed\": 20", "\"maxFallSpeed\": -1", "player.maxFallSpeed")]
    [InlineData("\"maxSlopeDegrees\": 45", "\"maxSlopeDegrees\": 90", "player.maxSlopeDegrees")]
    [InlineData(", \"maxSlopeDegrees\": 45", "", "player.maxSlopeDegrees")]
    [InlineData("\"runSpeed\": 8, ", "", "player.runSpeed")]
    [InlineData("\"runSpeed\": 8", "\"runSpeed\": 4", "player.runSpeed")]
    [InlineData("\"runMaxDegrees\": 100", "\"runMaxDegrees\": 181", "player.runMaxDegrees")]
    [InlineData("\"gaitAcceleration\": 15", "\"gaitAcceleration\": 0", "player.gaitAcceleration")]
    [InlineData("\"strikeSeconds\": 0.5", "\"strikeSeconds\": -1", "player.strikeSeconds")]
    [InlineData("\"standHeight\": 1.8, ", "", "player.standHeight")]
    [InlineData("\"crouchHeight\": 1.45", "\"crouchHeight\": 1.8", "player.crouchHeight")]
    [InlineData("\"crouchHeight\": 1.45", "\"crouchHeight\": 0", "player.crouchHeight")]
    [InlineData("\"crouchSpeed\": 2.5", "\"crouchSpeed\": 6", "player.crouchSpeed")]
    [InlineData("\"mapSpeed\": 2", "\"mapSpeed\": 6", "player.mapSpeed")]
    [InlineData("\"mapSpeed\": 2", "\"mapSpeed\": 0", "player.mapSpeed")]
    [InlineData("\"slideSeconds\": 0.8", "\"slideSeconds\": 0", "player.slideSeconds")]
    [InlineData("\"slideRestSeconds\": 0.5, ", "", "player.slideRestSeconds")]
    [InlineData("\"jumpHeight\": 1.1", "\"jumpHeight\": 0", "player.jumpHeight")]
    [InlineData("\"jumpEarlySeconds\": 0.12, ", "", "player.jumpEarlySeconds")]
    [InlineData("\"jumpLateSeconds\": 0.1, ", "", "player.jumpLateSeconds")]
    [InlineData("\"airAcceleration\": 6, ", "", "player.airAcceleration")]
    [InlineData("\"slideEndShare\": 0.3", "\"slideEndShare\": 1.2", "player.slideEndShare")]
    [InlineData("\"slideStartShare\": 1.1", "\"slideStartShare\": 1.8", "player.slideStartShare")]
    [InlineData("\"dashSeconds\": 0.3, ", "", "player.dashSeconds")]
    [InlineData("\"dashStartShare\": 3.05", "\"dashStartShare\": 0", "player.dashStartShare")]
    [InlineData("\"dashEndShare\": 0.3", "\"dashEndShare\": 4", "player.dashEndShare")]
    [InlineData("\"dashRestSeconds\": 1.0, ", "", "player.dashRestSeconds")]
    [InlineData("\"dashWalkSeconds\": 0.5, ", "", "player.dashWalkSeconds")]
    [InlineData("\"dashDodgeSeconds\": 0.15", "\"dashDodgeSeconds\": 0.4", "player.dashDodgeSeconds")]
    public void FromJson_WithAnInvalidValue_FailsNamingIt(string good, string bad, string path)
    {
        const string json = """{ "player": { "moveSpeed": 5, "runSpeed": 8, "runMaxDegrees": 100, "gaitAcceleration": 15, "strikeSeconds": 0.5, "standHeight": 1.8, "crouchHeight": 1.45, "crouchSpeed": 2.5, "slideStartShare": 1.1, "slideEndShare": 0.3, "slideSeconds": 0.8, "slideRestSeconds": 0.5, "dashStartShare": 3.05, "dashEndShare": 0.3, "dashSeconds": 0.3, "dashRestSeconds": 1.0, "dashWalkSeconds": 0.5, "dashDodgeSeconds": 0.15, "jumpHeight": 1.1, "jumpEarlySeconds": 0.12, "jumpLateSeconds": 0.1, "airAcceleration": 6, "gravity": 15, "maxFallSpeed": 20, "maxSlopeDegrees": 45, "mapSpeed": 2 } }""";
        Assert.True(MovementParameters.FromJson(json).IsSuccess);

        var parsed = MovementParameters.FromJson(json.Replace(good, bad, StringComparison.Ordinal));

        Assert.Contains(parsed.Errors, error => error.Detail.Contains(path, StringComparison.Ordinal));
    }

    [Fact]
    public void FromJson_TheRepositoryFile_IsValid()
    {
        var text = File.ReadAllText(Path.Combine(RepositoryPaths.GameData, MovementParameters.ProvisionalFile));

        var parsed = MovementParameters.FromJson(text);

        Assert.True(parsed.IsSuccess, string.Join("; ", parsed.Errors));
    }
}
