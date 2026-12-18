using System.Text.Json.Nodes;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Save;
using Sanzen.Core.Save.Migrations;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Save;

/// <summary>
/// Il grado degli oggetti nel salvataggio (SNZ-272, versione 16): ogni pila lo scrive e lo rilegge, dovunque stia; le pile di una partita della
/// versione 15 diventano tutte Comuni; un grado che non c'è non si legge.
/// </summary>
public class GradeSaveTests
{
    private static string SamplesDirectory => Path.Combine(RepositoryPaths.Root, "core", "Sanzen.Core.Tests", "Save", "Campioni");

    private static string SampleText(int version) => File.ReadAllText(Path.Combine(SamplesDirectory, $"campaign.v{version}.json"));

    private static Campaign Read(string text)
    {
        var read = CampaignCodec.Read(text, SaveTestContent.Load());
        Assert.True(read.IsSuccess, string.Join("; ", read.Errors));
        return read.Value;
    }

    // Ogni pila della partita: inventari, equipaggiamenti, corpi, terra del campo base, depositi delle strutture e dei lotti, casse.
    private static IEnumerable<ItemStack> EveryStack(Campaign campaign) =>
        campaign.Characters.SelectMany(character => character.Inventory.Select(placed => placed.Item).Concat(character.Equipment.Worn.Select(worn => worn.Stack)))
            .Concat((campaign.Corpses ?? []).SelectMany(corpse => corpse.Items))
            .Concat(campaign.BaseCampGround ?? [])
            .Concat((campaign.StructureStores ?? []).SelectMany(store => store.Items.Select(placed => placed.Item)))
            .Concat((campaign.BaseCamp?.Plots ?? []).SelectMany(plot => plot.Store ?? []).Select(placed => placed.Item))
            .Concat((campaign.Chests ?? []).SelectMany(chest => chest.Items.Select(placed => placed.Item)));

    [Fact]
    public void EveryPileOfAVersion15Save_BecomesCommon()
    {
        var campaign = Read(SampleText(15));

        var stacks = EveryStack(campaign).ToList();

        Assert.Equal(CampaignSchema.CurrentVersion, campaign.SchemaVersion);
        Assert.Equal(9, stacks.Count);
        Assert.All(stacks, stack => Assert.Equal(ItemGrade.Common, stack.Grade));
    }

    [Fact]
    public void TheMigration_GivesEveryPileItsGrade_AndTouchesNothingElse()
    {
        var root = JsonNode.Parse(SampleText(15))!.AsObject();

        new CampaignV15ToV16().Apply(root);

        var text = root.ToJsonString();
        Assert.Equal(9, text.Split("\"grade\":\"common\"").Length - 1);
        Assert.Equal(9, text.Split("\"itemInstanceId\"").Length - 1);
        Assert.Equal("common", root["characters"]![0]!["equipment"]!["head"]!["grade"]!.GetValue<string>());
        Assert.Null(root["characters"]![0]!["grade"]);
    }

    [Fact]
    public void TheGradesOfAVersion16Save_AreRead()
    {
        var character = Assert.Single(Read(SampleText(16)).Characters);

        Assert.Equal([ItemGrade.Fine, ItemGrade.Common], character.Inventory.Select(placed => placed.Item.Grade));
        Assert.Equal(ItemGrade.Masterwork, character.Equipment.Head!.Grade);
        Assert.Equal(ItemGrade.Good, character.Equipment.Chest!.Grade);
    }

    [Fact]
    public void TheGrade_IsWrittenAndReadBack_WhereverThePileIs()
    {
        var sample = Read(SampleText(16));
        var fine = new ItemStack(Guid.NewGuid(), new ItemId("iron_sword"), 1, ItemGrade.Fine);
        var good = new ItemStack(Guid.NewGuid(), new ItemId("healing_herb"), 2, ItemGrade.Good);
        var campaign = sample with
        {
            BaseCampGround = [fine],
            Chests = [new CampaignChest("campo_base/Breakable/19/1/72", new GatheringId("test_crate"), null, [new PlacedStack(0, 0, good)])],
        };

        var text = CampaignCodec.Write(campaign);
        var read = Read(text);

        Assert.Contains("\"grade\": \"fine\"", text, StringComparison.Ordinal);
        Assert.Equal(fine, Assert.Single(read.BaseCampGround!));
        Assert.Equal(good, Assert.Single(Assert.Single(read.Chests!).Items).Item);
        Assert.Equal(ItemGrade.Masterwork, Assert.Single(read.Characters).Equipment.Head!.Grade);
    }

    [Theory]
    [InlineData("\"grade\": \"legendary\"")]
    [InlineData("\"grade\": 3")]
    [InlineData("\"grade\": null")]
    public void AnUnknownGrade_IsUnreadable(string wrong)
    {
        var text = SampleText(16).Replace("\"grade\": \"masterwork\"", wrong, StringComparison.Ordinal);

        Assert.False(CampaignCodec.Read(text, SaveTestContent.Load()).IsSuccess);
    }
}
