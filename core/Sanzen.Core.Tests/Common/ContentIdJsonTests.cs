using System.Text.Json;
using Sanzen.Core.Common;
using Sanzen.Core.Data.Ids;

namespace Sanzen.Core.Tests.Common;

// ARCHITETTURA §11.2: gli ID tipizzati si leggono e si scrivono in JSON come testo, col convertitore comune.
public class ContentIdJsonTests
{
    private sealed record Holder(ItemId Item, IReadOnlyDictionary<SpeciesId, int> Weights);

    [Fact]
    public void TypedId_RoundTripsAsJsonString()
    {
        var json = JsonSerializer.Serialize(new ItemId("goblin_ear"), JsonDefaults.Strict);

        Assert.Equal("\"goblin_ear\"", json);
        Assert.Equal(new ItemId("goblin_ear"), JsonSerializer.Deserialize<ItemId>(json, JsonDefaults.Strict));
    }

    [Fact]
    public void TypedId_RoundTripsInsideRecordsAndAsDictionaryKey()
    {
        var holder = new Holder(new ItemId("sword"), new Dictionary<SpeciesId, int> { [new SpeciesId("goblin")] = 3 });

        var json = JsonSerializer.Serialize(holder, JsonDefaults.Strict);
        var back = JsonSerializer.Deserialize<Holder>(json, JsonDefaults.Strict)!;

        Assert.Equal("{\"item\":\"sword\",\"weights\":{\"goblin\":3}}", json);
        Assert.Equal(holder.Item, back.Item);
        Assert.Equal(3, back.Weights[new SpeciesId("goblin")]);
    }

    [Fact]
    public void TypedId_NotAString_IsAJsonError()
    {
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<ItemId>("12", JsonDefaults.Strict));
    }

    [Theory]
    [InlineData("goblin", true)]
    [InlineData("goblin_ear_2", true)]
    [InlineData("ab", true)]
    [InlineData("a", false)]
    [InlineData("Goblin", false)]
    [InlineData("2goblin", false)]
    [InlineData("_goblin", false)]
    [InlineData("goblin-ear", false)]
    [InlineData("goblin\n", false)]
    [InlineData("", false)]
    public void ContentIdFormat_FollowsThePattern(string value, bool expected)
    {
        Assert.Equal(expected, ContentIdFormat.IsValid(value));
    }

    [Fact]
    public void ContentIdFormat_AcceptsAtMostFortyCharacters()
    {
        Assert.True(ContentIdFormat.IsValid("a" + new string('b', 39)));
        Assert.False(ContentIdFormat.IsValid("a" + new string('b', 40)));
    }
}
