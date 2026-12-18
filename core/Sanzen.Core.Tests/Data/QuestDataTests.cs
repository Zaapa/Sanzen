using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Data.Localization;
using Sanzen.Core.Data.Validation;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Data;

/// <summary>
/// Gli annunci della bacheca nei dati (SNZ-364, <c>quest.json</c>, docs/BACHECA_QUEST.md §5): i quattro tipi della prima versione, e la
/// validazione all'avvio di ciò che citano (specie che vivono nei piani, boss di un dungeon, oggetti, piani che esistono) e dei premi.
/// </summary>
public class QuestDataTests
{
    private const string Quests = "quest.json";

    [Fact]
    public void TheGameData_HaveTheFourKindsOfTheFirstVersion()
    {
        var content = ContentLoader.Load(new DirectoryContentSource(RepositoryPaths.GameData));

        Assert.True(content.IsSuccess, string.Join("\n", content.Errors));
        var all = content.Value.Quests.All;
        Assert.All(Enum.GetValues<QuestKind>(), kind => Assert.Contains(all, quest => quest.Kind == kind));
        var king = Assert.Single(all, quest => quest.Kind == QuestKind.DefeatBoss);
        Assert.Equal((QuestBand.Contract, 4, "goblin_king", 1), (king.Band, king.Stars, king.Goal.SpeciesId?.Value, king.Reward.ClassPoints));
        Assert.All(all.Where(quest => quest.Kind != QuestKind.DefeatBoss), quest => Assert.Equal(0, quest.Reward.ClassPoints));
    }

    [Fact]
    public void EveryQuest_HasItsNameAndDescription()
    {
        var keys = ContentTextKeys.For(ContentLoader.Load(new DirectoryContentSource(RepositoryPaths.GameData)).Value).Select(key => key.Key).ToList();

        Assert.Contains(ContentTextKeys.NameKey(ContentTextKeys.QuestType, "king_of_lights"), keys);
        Assert.Contains(ContentTextKeys.DescriptionKey(ContentTextKeys.QuestType, "king_of_lights"), keys);
    }

    [Fact]
    public void GoodQuests_OfEveryKind_HaveNoErrors()
    {
        var errors = LoadQuests("""
            { "id": "hunt", "kind": "hunt", "band": "notice", "stars": 2, "goal": { "speciesId": "goblin", "count": 10 }, "floors": [5, 10], "reward": { "coins": 50 } },
            { "id": "deliver", "kind": "deliver", "band": "notice", "stars": 1, "goal": { "itemId": "healing_herb", "count": 9 }, "reward": { "coins": 25 } },
            { "id": "depth", "kind": "reach_floor", "band": "contract", "stars": 3, "goal": { "floor": 10 }, "reward": { "coins": 100 } },
            { "id": "boss", "kind": "defeat_boss", "band": "bounty", "stars": 4, "goal": { "speciesId": "goblin_king" },
              "reward": { "coins": 250, "classPoints": 1, "items": [ { "itemId": "greater_healing_potion", "count": 2 } ] } }
            """);

        Assert.Empty(errors);
    }

    [Theory]
    [InlineData("""{ "id": "probe", "kind": "hunt", "band": "notice", "stars": 1, "goal": { "speciesId": "drago", "count": 8 }, "reward": { "coins": 25 } }""", "goal.speciesId", ContentErrorCodes.UnknownReference)]
    [InlineData("""{ "id": "probe", "kind": "hunt", "band": "notice", "stars": 1, "goal": { "count": 8 }, "reward": { "coins": 25 } }""", "goal.speciesId", ContentErrorCodes.MissingField)]
    [InlineData("""{ "id": "probe", "kind": "hunt", "band": "notice", "stars": 1, "goal": { "speciesId": "goblin", "count": 8 }, "floors": [1, 4], "reward": { "coins": 25 } }""", "goal.speciesId", ContentErrorCodes.InvalidValue)]
    [InlineData("""{ "id": "probe", "kind": "hunt", "band": "notice", "stars": 1, "goal": { "speciesId": "goblin_king", "count": 1 }, "reward": { "coins": 25 } }""", "goal.speciesId", ContentErrorCodes.InvalidValue)]
    [InlineData("""{ "id": "probe", "kind": "hunt", "band": "notice", "stars": 1, "goal": { "speciesId": "pit_grub", "count": 0 }, "reward": { "coins": 25 } }""", "goal.count", ContentErrorCodes.OutOfRange)]
    [InlineData("""{ "id": "probe", "kind": "hunt", "band": "notice", "stars": 1, "goal": { "speciesId": "pit_grub", "count": 8 }, "floors": [3, 11], "reward": { "coins": 25 } }""", "floors", ContentErrorCodes.OutOfRange)]
    [InlineData("""{ "id": "probe", "kind": "hunt", "band": "notice", "stars": 1, "goal": { "speciesId": "pit_grub", "count": 8, "itemId": "iron_ore" }, "reward": { "coins": 25 } }""", "goal.itemId", ContentErrorCodes.InvalidValue)]
    [InlineData("""{ "id": "probe", "kind": "deliver", "band": "notice", "stars": 1, "goal": { "itemId": "oro", "count": 8 }, "reward": { "coins": 25 } }""", "goal.itemId", ContentErrorCodes.UnknownReference)]
    [InlineData("""{ "id": "probe", "kind": "deliver", "band": "notice", "stars": 1, "goal": { "count": 8 }, "reward": { "coins": 25 } }""", "goal.itemId", ContentErrorCodes.MissingField)]
    [InlineData("""{ "id": "probe", "kind": "deliver", "band": "notice", "stars": 1, "goal": { "itemId": "iron_ore", "count": 8 }, "floors": [1, 4], "reward": { "coins": 25 } }""", "floors", ContentErrorCodes.InvalidValue)]
    [InlineData("""{ "id": "probe", "kind": "reach_floor", "band": "notice", "stars": 1, "goal": { "floor": 11 }, "reward": { "coins": 25 } }""", "goal.floor", ContentErrorCodes.OutOfRange)]
    [InlineData("""{ "id": "probe", "kind": "reach_floor", "band": "notice", "stars": 1, "goal": { "floor": 0 }, "reward": { "coins": 25 } }""", "goal.floor", ContentErrorCodes.OutOfRange)]
    [InlineData("""{ "id": "probe", "kind": "reach_floor", "band": "notice", "stars": 1, "goal": { "floor": 3, "count": 2 }, "reward": { "coins": 25 } }""", "goal.count", ContentErrorCodes.InvalidValue)]
    [InlineData("""{ "id": "probe", "kind": "defeat_boss", "band": "contract", "stars": 4, "goal": { "speciesId": "goblin" }, "reward": { "coins": 250 } }""", "goal.speciesId", ContentErrorCodes.InvalidValue)]
    [InlineData("""{ "id": "probe", "kind": "defeat_boss", "band": "contract", "stars": 4, "goal": { "speciesId": "goblin_king", "floor": 10 }, "reward": { "coins": 250 } }""", "goal.floor", ContentErrorCodes.InvalidValue)]
    [InlineData("""{ "id": "probe", "kind": "reach_floor", "band": "notice", "stars": 5, "goal": { "floor": 3 }, "reward": { "coins": 25 } }""", "stars", ContentErrorCodes.OutOfRange)]
    [InlineData("""{ "id": "probe", "kind": "reach_floor", "band": "notice", "stars": 0, "goal": { "floor": 3 }, "reward": { "coins": 25 } }""", "stars", ContentErrorCodes.OutOfRange)]
    [InlineData("""{ "id": "probe", "kind": "reach_floor", "band": "notice", "stars": 1, "goal": { "floor": 3 }, "reward": { "coins": 0 } }""", "reward.coins", ContentErrorCodes.OutOfRange)]
    [InlineData("""{ "id": "probe", "kind": "reach_floor", "band": "notice", "stars": 1, "goal": { "floor": 3 }, "reward": { "coins": 25, "classPoints": -1 } }""", "reward.classPoints", ContentErrorCodes.OutOfRange)]
    [InlineData("""{ "id": "probe", "kind": "reach_floor", "band": "notice", "stars": 1, "goal": { "floor": 3 }, "reward": { "coins": 25, "items": [ { "itemId": "healing_potion", "count": 0 } ] } }""", "reward.items[0].count", ContentErrorCodes.OutOfRange)]
    [InlineData("""{ "id": "probe", "kind": "reach_floor", "band": "notice", "stars": 1, "goal": { "floor": 3 }, "reward": { "coins": 25, "items": [ { "itemId": "oro", "count": 1 } ] } }""", "reward.items[0].itemId", ContentErrorCodes.UnknownReference)]
    public void AWrongQuest_IsAnErrorOfItsField(string quest, string field, string code)
    {
        var error = Assert.Single(LoadQuests(quest));

        Assert.Equal(("probe", field, code), (error.EntryId, error.Field, error.Code));
    }

    [Theory]
    [InlineData("""{ "id": "probe", "kind": "explore", "band": "notice", "stars": 1, "goal": { "floor": 3 }, "reward": { "coins": 25 } }""")]
    [InlineData("""{ "id": "probe", "kind": "reach_floor", "band": "daily", "stars": 1, "goal": { "floor": 3 }, "reward": { "coins": 25 } }""")]
    [InlineData("""{ "id": "probe", "kind": "reach_floor", "band": "notice", "stars": 1, "goal": { "floor": 3 } }""")]
    [InlineData("""{ "id": "probe", "kind": "reach_floor", "band": "notice", "stars": 1, "goal": { "floor": 3, "minutes": 5 }, "reward": { "coins": 25 } }""")]
    public void AKindABandOrAFieldThatTheSchemaHasNot_IsAnError(string quest)
    {
        Assert.Contains(LoadQuests(quest), error => error.EntryId == "probe");
    }

    /// <summary>Gli errori di <c>quest.json</c> con i dati veri e gli annunci <paramref name="entries"/> al posto dei loro.</summary>
    private static List<ContentError> LoadQuests(string entries)
    {
        using var data = new TestDataDirectory();
        foreach (var file in Directory.GetFiles(RepositoryPaths.GameData, "*.json"))
        {
            data.Write(Path.GetFileName(file), File.ReadAllText(file));
        }

        data.Write(Quests, $$"""{ "entries": [ {{entries}} ] }""");
        return ContentLoader.Load(data.Source).Errors.OfType<ContentError>().Where(error => error.File == Quests).ToList();
    }
}
