using Sanzen.Core.Save;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Save;

/// <summary>T-008: nuova partita, salvataggio e ricaricamento, file danneggiati, scrittura atomica.</summary>
public sealed class CampaignStoreTests
{
    private static readonly Guid FirstId = Guid.Parse("11111111-2222-4333-8444-555555555555");
    private static readonly Guid SecondId = Guid.Parse("99999999-8888-4777-8666-555555555555");

    [Fact]
    public void ANewCampaignWithANameAppearsInTheList()
    {
        using var saves = new TestSaveDirectory();
        var store = new CampaignStore(saves.Storage, SaveTestContent.Load());

        var created = store.Create(FirstId, "  La valle dei ciliegi ", "0.1.0", SampleCampaigns.Morning);

        Assert.True(created.IsSuccess);
        var entry = Assert.Single(store.List());
        Assert.True(entry.IsReadable);
        Assert.Equal("La valle dei ciliegi", entry.Campaign!.Name);
        Assert.Equal(FirstId, entry.Campaign.CampaignId);
        Assert.Equal(1, entry.Campaign.Time.GameDay);
        Assert.True(saves.Storage.FileExists(CampaignStore.PathOf(FirstId)));
    }

    [Fact]
    public void ACampaignNeedsAName()
    {
        using var saves = new TestSaveDirectory();
        var store = new CampaignStore(saves.Storage, SaveTestContent.Load());

        var created = store.Create(FirstId, "   ", "0.1.0", SampleCampaigns.Morning);

        Assert.False(created.IsSuccess);
        Assert.Equal(SaveErrorCodes.CampaignNameEmpty, created.Errors[0].Code);
        Assert.Empty(store.List());
    }

    [Fact]
    public void SavingAndReloadingKeepsPositionsInventoriesAndGameDay()
    {
        using var saves = new TestSaveDirectory();
        var content = SaveTestContent.Load();
        var created = new CampaignStore(saves.Storage, content).Create(FirstId, "Valle", "0.1.0", SampleCampaigns.Morning).Value;
        var played = SampleCampaigns.WithCharacter(created, gameDay: 4);
        var saved = new CampaignStore(saves.Storage, content).Save(played, SampleCampaigns.Morning.AddHours(2)).Value;

        // Un archivio nuovo sulla stessa cartella: il gioco chiuso e riaperto.
        var reloaded = new CampaignStore(saves.Storage, SaveTestContent.Load()).Load(FirstId);

        Assert.True(reloaded.IsSuccess, string.Join("; ", reloaded.Errors));
        var campaign = reloaded.Value;
        Assert.Equal(4, campaign.Time.GameDay);
        Assert.Equal(played.Time, campaign.Time);
        var character = Assert.Single(campaign.Characters);
        Assert.Equal(new CharacterLocation("base_camp", 12.25f, 0.5f, -3.75f), character.Location);
        Assert.Equal(played.Characters[0].Inventory, character.Inventory);
        Assert.Equal(saved.Revision, campaign.Revision);
        Assert.Equal(SampleCampaigns.Morning.AddHours(2), campaign.SavedAt);
        Assert.Equal(CampaignCodec.Write(saved), CampaignCodec.Write(campaign));
    }

    [Fact]
    public void EverySaveRaisesTheRevision()
    {
        using var saves = new TestSaveDirectory();
        var store = new CampaignStore(saves.Storage, SaveTestContent.Load());
        var created = store.Create(FirstId, "Valle", "0.1.0", SampleCampaigns.Morning).Value;

        var again = store.Save(created, SampleCampaigns.Morning.AddMinutes(5)).Value;

        Assert.Equal(created.Revision + 1, again.Revision);
        Assert.Equal(again.Revision, store.Load(FirstId).Value.Revision);
    }

    [Fact]
    public void ADamagedSaveIsUnreadableAndTheOthersStillLoad()
    {
        using var saves = new TestSaveDirectory();
        var store = new CampaignStore(saves.Storage, SaveTestContent.Load());
        store.Create(FirstId, "Buona", "0.1.0", SampleCampaigns.Morning);
        saves.Write(CampaignStore.PathOf(SecondId), "{ \"schemaVersion\": 1, \"campaignId\": ");

        var entries = store.List();

        Assert.Equal(2, entries.Count);
        var damaged = Assert.Single(entries, entry => !entry.IsReadable);
        Assert.Equal(SecondId.ToString(), damaged.DirectoryName);
        Assert.Equal(SaveErrorCodes.SaveUnreadable, damaged.Error!.Code);
        Assert.Contains(CampaignStore.PathOf(SecondId), damaged.Error.Detail, StringComparison.Ordinal);
        Assert.Equal(SaveErrorCodes.SaveUnreadable, store.Load(SecondId).Errors[0].Code);
        Assert.True(store.Load(FirstId).IsSuccess);
    }

    [Theory]
    [InlineData("")]
    [InlineData("[1, 2, 3]")]
    [InlineData("{ \"campaignId\": \"11111111-2222-4333-8444-555555555555\" }")]
    [InlineData("{ \"schemaVersion\": \"1\" }")]
    [InlineData("{ \"schemaVersion\": 0 }")]
    [InlineData("{ \"schemaVersion\": 1, \"name\": \"senza il resto\" }")]
    public void AnyDamageGivesUnreadable(string text)
    {
        using var saves = new TestSaveDirectory();
        var store = new CampaignStore(saves.Storage, SaveTestContent.Load());
        saves.Write(CampaignStore.PathOf(SecondId), text);

        var loaded = store.Load(SecondId);

        Assert.False(loaded.IsSuccess);
        Assert.Equal(SaveErrorCodes.SaveUnreadable, loaded.Errors[0].Code);
    }

    [Theory]
    [InlineData("characters", "characters[0]")]
    [InlineData("members", "members[0]")]
    public void ANullCharacterOrMemberIsUnreadableAndTheOthersStillLoad(string list, string field)
    {
        using var saves = new TestSaveDirectory();
        var store = new CampaignStore(saves.Storage, SaveTestContent.Load());
        var created = store.Create(FirstId, "Buona", "0.1.0", SampleCampaigns.Morning).Value;
        store.Save(SampleCampaigns.WithCharacter(created), SampleCampaigns.Morning);
        var root = System.Text.Json.Nodes.JsonNode.Parse(saves.Read(CampaignStore.PathOf(FirstId)))!.AsObject();
        root["campaignId"] = SecondId.ToString();
        root[list]!.AsArray().Insert(0, null);
        saves.Write(CampaignStore.PathOf(SecondId), root.ToJsonString());

        var loaded = store.Load(SecondId);
        var entries = store.List();

        Assert.Equal(SaveErrorCodes.SaveUnreadable, Assert.Single(loaded.Errors).Code);
        Assert.Contains(field, loaded.Errors[0].Detail, StringComparison.Ordinal);
        Assert.Equal(2, entries.Count);
        Assert.Equal(SaveErrorCodes.SaveUnreadable, Assert.Single(entries, entry => !entry.IsReadable).Error!.Code);
        Assert.True(store.Load(FirstId).IsSuccess);
    }

    [Fact]
    public void ASaveFromANewerGameIsRefusedAndTheOthersStillLoad()
    {
        using var saves = new TestSaveDirectory();
        var store = new CampaignStore(saves.Storage, SaveTestContent.Load());
        store.Create(FirstId, "Buona", "0.1.0", SampleCampaigns.Morning);
        var future = saves.Read(CampaignStore.PathOf(FirstId))
            .Replace($"\"schemaVersion\": {CampaignSchema.CurrentVersion}", $"\"schemaVersion\": {CampaignSchema.CurrentVersion + 1}", StringComparison.Ordinal)
            .Replace(FirstId.ToString(), SecondId.ToString(), StringComparison.Ordinal);
        saves.Write(CampaignStore.PathOf(SecondId), future);

        var entries = store.List();

        var newer = Assert.Single(entries, entry => !entry.IsReadable);
        Assert.Equal(SaveErrorCodes.SaveNewerVersion, newer.Error!.Code);
        Assert.Equal(SaveErrorCodes.SaveNewerVersion, store.Load(SecondId).Errors[0].Code);
        Assert.True(store.Load(FirstId).IsSuccess);
    }

    [Fact]
    public void ASaveInTheWrongFolderIsUnreadable()
    {
        using var saves = new TestSaveDirectory();
        var store = new CampaignStore(saves.Storage, SaveTestContent.Load());
        store.Create(FirstId, "Buona", "0.1.0", SampleCampaigns.Morning);
        saves.Write(CampaignStore.PathOf(SecondId), saves.Read(CampaignStore.PathOf(FirstId)));

        Assert.Equal(SaveErrorCodes.SaveUnreadable, store.Load(SecondId).Errors[0].Code);
    }

    [Theory]
    [InlineData(CrashingStorage.CrashPoint.DuringWrite)]
    [InlineData(CrashingStorage.CrashPoint.BeforeReplace)]
    public void ACrashWhileSavingLeavesThePreviousSaveIntact(CrashingStorage.CrashPoint crashAt)
    {
        using var saves = new TestSaveDirectory();
        var content = SaveTestContent.Load();
        var created = new CampaignStore(saves.Storage, content).Create(FirstId, "Valle", "0.1.0", SampleCampaigns.Morning).Value;
        var previous = saves.Read(CampaignStore.PathOf(FirstId));

        var crashing = new CampaignStore(new CrashingStorage(saves.Storage, crashAt), content);
        var failed = crashing.Save(SampleCampaigns.WithCharacter(created, gameDay: 9), SampleCampaigns.Morning.AddHours(1));

        Assert.False(failed.IsSuccess);
        Assert.Equal(SaveErrorCodes.SaveWriteFailed, failed.Errors[0].Code);
        Assert.Equal(previous, saves.Read(CampaignStore.PathOf(FirstId)));
        var store = new CampaignStore(saves.Storage, content);
        Assert.Equal(1, store.Load(FirstId).Value.Time.GameDay);
        Assert.True(Assert.Single(store.List()).IsReadable);

        // Il salvataggio seguente riesce, sopra il temporaneo lasciato a metà.
        var next = store.Save(SampleCampaigns.WithCharacter(created, gameDay: 9), SampleCampaigns.Morning.AddHours(2));
        Assert.True(next.IsSuccess);
        Assert.Equal(9, store.Load(FirstId).Value.Time.GameDay);
    }

    [Fact]
    public void ASuccessfulSaveLeavesNoTemporaryFile()
    {
        using var saves = new TestSaveDirectory();
        var store = new CampaignStore(saves.Storage, SaveTestContent.Load());
        store.Create(FirstId, "Valle", "0.1.0", SampleCampaigns.Morning);

        var folder = Path.GetDirectoryName(saves.FullPath(CampaignStore.PathOf(FirstId)))!;
        Assert.Equal([CampaignStore.CampaignFile], Directory.GetFiles(folder).Select(Path.GetFileName));
    }
}
