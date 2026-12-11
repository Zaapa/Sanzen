using Sanzen.Core.Common;
using Sanzen.Core.Save;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Save;

/// <summary>
/// T-007: le righe di «Continua» nel menu. Ogni partita col nome e il giorno raggiunto; un file che non
/// si legge è una riga a parte che dice quale file e perché, senza togliere le altre; senza partite la
/// voce è disattivata.
/// </summary>
public sealed class ContinueListTests
{
    private static readonly Guid FirstId = Guid.Parse("11111111-2222-4333-8444-555555555555");
    private static readonly Guid SecondId = Guid.Parse("99999999-8888-4777-8666-555555555555");

    [Fact]
    public void WithoutCampaigns_ContinueIsNotAvailable()
    {
        Assert.False(ContinueList.IsAvailable([]));
        Assert.Empty(ContinueList.From([]));
    }

    [Fact]
    public void AReadableCampaign_ShowsItsNameAndTheGameDayReached()
    {
        var campaign = Sample(FirstId, "La valle dei ciliegi", gameDay: 7);

        var entry = Assert.Single(ContinueList.From([new CampaignListEntry(FirstId.ToString("D"), campaign, null)]));

        Assert.True(entry.CanLoad);
        Assert.Equal(FirstId, entry.CampaignId);
        Assert.Equal("La valle dei ciliegi", entry.Name);
        Assert.Equal(7, entry.GameDay);
        Assert.Null(entry.ErrorTextKey);
        Assert.Equal(CampaignStore.PathOf(FirstId), entry.FilePath);
    }

    [Fact]
    public void AnUnreadableFile_IsARowThatNamesTheFileAndTheReason_AndCannotBeLoaded()
    {
        var entry = Assert.Single(ContinueList.From(
        [
            new CampaignListEntry("rotta", null, new Error(SaveErrorCodes.SaveNewerVersion, "campaigns/rotta/campaign.json: 9 > 1")),
        ]));

        Assert.False(entry.CanLoad);
        Assert.Null(entry.CampaignId);
        Assert.Null(entry.Name);
        Assert.Null(entry.GameDay);
        Assert.Equal("error.save_newer_version", entry.ErrorTextKey);
        Assert.Equal("campaigns/rotta/campaign.json", entry.FilePath);
    }

    [Fact]
    public void ABrokenFile_DoesNotHideTheOthers_AndKeepsTheStoreOrder()
    {
        var entries = ContinueList.From(
        [
            new CampaignListEntry(SecondId.ToString("D"), Sample(SecondId, "Seconda", gameDay: 2), null),
            new CampaignListEntry(FirstId.ToString("D"), Sample(FirstId, "Prima", gameDay: 12), null),
            new CampaignListEntry("rotta", null, new Error(SaveErrorCodes.SaveUnreadable, "JSON rotto")),
        ]);

        Assert.Equal(["Seconda", "Prima", null], entries.Select(entry => entry.Name));
        Assert.Equal([true, true, false], entries.Select(entry => entry.CanLoad));
    }

    [Fact]
    public void OnlyBrokenFiles_ContinueIsAvailable_SoThePersonSeesThem()
    {
        Assert.True(ContinueList.IsAvailable([new CampaignListEntry("rotta", null, new Error(SaveErrorCodes.SaveUnreadable, "x"))]));
    }

    [Fact]
    public void TheRowsOfARealStore_ComeFromCampaignStoreList()
    {
        using var saves = new TestSaveDirectory();
        var store = new CampaignStore(saves.Storage, SaveTestContent.Load());
        var created = store.Create(FirstId, "Valle", "0.1.0", SampleCampaigns.Morning).Value;
        store.Save(SampleCampaigns.WithCharacter(created, gameDay: 5), SampleCampaigns.Morning.AddHours(1));
        saves.Storage.WriteAllText($"{CampaignStore.CampaignsDirectory}/rotta/{CampaignStore.CampaignFile}", "{ non è json");

        var entries = ContinueList.From(store.List());

        Assert.True(ContinueList.IsAvailable(store.List()));
        Assert.Equal(2, entries.Count);
        Assert.Equal(("Valle", 5), (entries[0].Name, entries[0].GameDay));
        Assert.Equal("error.save_unreadable", entries[1].ErrorTextKey);
    }

    private static Campaign Sample(Guid id, string name, int gameDay) =>
        new(1, id, name, 1, SampleCampaigns.Morning, "0.1.0", new CampaignTime(gameDay, 0, (gameDay - 1) * 1440L), [], []);
}
