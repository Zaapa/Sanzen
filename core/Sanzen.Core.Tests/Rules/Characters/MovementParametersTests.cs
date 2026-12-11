using Sanzen.Core.Rules.Characters;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Rules.Characters;

// T-004: la velocità è un parametro (RNF-05), letto dal file provvisorio finché T-002 non porta
// parametri.json.
public class MovementParametersTests
{
    [Fact]
    public void FromJson_ReadsPlayerMoveSpeed()
    {
        var parsed = MovementParameters.FromJson("""{ "player": { "moveSpeed": 4.5 } }""");

        Assert.True(parsed.IsSuccess);
        Assert.Equal(4.5f, parsed.Value.MoveSpeed);
    }

    [Theory]
    [InlineData("""{ "player": { "moveSpeed": 0 } }""")]
    [InlineData("""{ "player": { "moveSpeed": -2 } }""")]
    [InlineData("""{ "player": { } }""")]
    [InlineData("""{ "player": { "moveSpeed": "5" } }""")]
    [InlineData("""{ "player": { "moveSpeed": 5, "runSpeed": 8 } }""")]
    [InlineData("""{ "player": """)]
    public void FromJson_WithAMissingOrInvalidSpeed_FailsNamingThePath(string json)
    {
        var parsed = MovementParameters.FromJson(json);

        Assert.False(parsed.IsSuccess);
        Assert.Contains(parsed.Errors, error => error.Detail.Contains("player.moveSpeed", StringComparison.Ordinal));
    }

    [Fact]
    public void FromJson_TheRepositoryFile_IsValid()
    {
        var text = File.ReadAllText(Path.Combine(RepositoryPaths.GameData, MovementParameters.ProvisionalFile));

        var parsed = MovementParameters.FromJson(text);

        Assert.True(parsed.IsSuccess, string.Join("; ", parsed.Errors));
    }
}
