using Sanzen.Core.Save;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Save;

// SNZ-23: il tempo nel salvataggio.
public sealed class CampaignTimeTests
{
    private static readonly Guid CampaignId = Guid.Parse("11111111-2222-4333-8444-555555555555");

    [Fact]
    public void ANewGame_StartsInTheMorningOfTheFirstDay()
    {
        using var saves = new TestSaveDirectory();

        var created = new CampaignStore(saves.Storage, SaveTestContent.Load()).Create(CampaignId, "Valle", "0.1.0", SampleCampaigns.Morning);

        Assert.Equal(new CampaignTime(1, 420, 420), created.Value.Time);
    }

    [Fact]
    public void ClosedOnDay3At14_ItOpensThere()
    {
        using var saves = new TestSaveDirectory();
        var store = new CampaignStore(saves.Storage, SaveTestContent.Load());
        var campaign = store.Create(CampaignId, "Valle", "0.1.0", SampleCampaigns.Morning).Value;

        store.Save(campaign with { Time = new CampaignTime(3, 840, 3720) }, SampleCampaigns.Morning);

        Assert.Equal(new CampaignTime(3, 840, 3720), store.Load(CampaignId).Value.Time);
    }

    // Prima di SNZ-23 il tempo non scorreva: ogni partita era al primo giorno, al minuto zero, cioè a mezzanotte e al buio.
    [Theory]
    [InlineData(1, 0, 0, 1, 420, 420)]
    [InlineData(2, 0, 1440, 2, 0, 1440)]
    [InlineData(1, 1, 1, 1, 1, 1)]
    public void AGameSavedBeforeTheTimeRan_OpensInTheMorning_AndTheOthersWhereTheyWere(int day, int minute, long total, int opensDay, int opensMinute, long opensTotal)
    {
        using var saves = new TestSaveDirectory();
        var store = new CampaignStore(saves.Storage, SaveTestContent.Load());
        var campaign = store.Create(CampaignId, "Valle", "0.1.0", SampleCampaigns.Morning).Value;

        store.Save(campaign with { Time = new CampaignTime(day, minute, total) }, SampleCampaigns.Morning);

        Assert.Equal(new CampaignTime(opensDay, opensMinute, opensTotal), store.Load(CampaignId).Value.Time);
    }

    [Theory]
    [InlineData(0, 0, 0, "time.gameDay")]
    [InlineData(1, -1, 0, "time.minuteOfDay")]
    [InlineData(1, 1440, 0, "time.minuteOfDay")]
    [InlineData(1, 0, -1, "time.totalGameMinutes")]
    public void ATimeThatDoesNotExist_IsUnreadableAndNamesTheField(int day, int minute, long total, string field)
    {
        using var saves = new TestSaveDirectory();
        var store = new CampaignStore(saves.Storage, SaveTestContent.Load());
        var campaign = store.Create(CampaignId, "Valle", "0.1.0", SampleCampaigns.Morning).Value;

        var read = CampaignCodec.Read(CampaignCodec.Write(campaign with { Time = new CampaignTime(day, minute, total) }), SaveTestContent.Load());

        var error = Assert.Single(read.Errors);
        Assert.Equal(SaveErrorCodes.SaveUnreadable, error.Code);
        Assert.Contains(field, error.Detail, StringComparison.Ordinal);
    }
}
