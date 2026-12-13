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
        var parsed = MovementParameters.FromJson("""{ "player": { "moveSpeed": 4.5, "runSpeed": 8, "runMaxDegrees": 100, "gaitAcceleration": 15, "strikeSeconds": 0.5, "gravity": 15, "maxFallSpeed": 20, "maxSlopeDegrees": 45 } }""");

        Assert.True(parsed.IsSuccess);
        Assert.Equal(new MovementParameters(4.5f, 8f, 100f, 15f, 0.5f, 15f, 20f, 45f), parsed.Value);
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

    // SNZ-110: la caduta e la pendenza. SNZ-111: la corsa.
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
    public void FromJson_WithAnInvalidValue_FailsNamingIt(string good, string bad, string path)
    {
        const string json = """{ "player": { "moveSpeed": 5, "runSpeed": 8, "runMaxDegrees": 100, "gaitAcceleration": 15, "strikeSeconds": 0.5, "gravity": 15, "maxFallSpeed": 20, "maxSlopeDegrees": 45 } }""";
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
