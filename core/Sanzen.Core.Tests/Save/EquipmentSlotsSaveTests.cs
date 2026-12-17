using System.Text.Json.Nodes;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Save;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Save;

/// <summary>
/// SNZ-209 nel salvataggio (ARCHITETTURA §8.2, §11.5): la versione 13 porta gli otto posti dell'equipaggiamento. La migrazione dalla 12
/// tiene indossate l'arma e l'armatura di prima, l'armatura nel busto; un pezzo che si trova in un posto che non è il suo (l'elmo che prima
/// era «l'armatura», o un oggetto a cui i dati hanno cambiato posto) va nel suo, o nella griglia se il suo è occupato: non costa la partita
/// e niente si perde. Il rapporto di un client che indossa un pezzo fuori posto invece non si tiene: decide l'ospite.
/// </summary>
public sealed class EquipmentSlotsSaveTests
{
    private static readonly Guid HelmetInstance = Guid.Parse("e5f6a7b8-c9d0-4123-8ef0-123456789012");
    private static readonly Guid BootsInstance = Guid.Parse("f6a7b8c9-d0e1-4234-9f01-234567890123");

    private static string SamplesDirectory => Path.Combine(RepositoryPaths.Root, "core", "Sanzen.Core.Tests", "Save", "Campioni");

    [Theory]
    [InlineData("campaign.v11.json")]
    [InlineData("campaign.v12.json")]
    public void TheSamplesBeforeTheSlots_KeepTheirWeaponAndTheirArmorOnTheChest(string sample)
    {
        var text = File.ReadAllText(Path.Combine(SamplesDirectory, sample));

        var read = CampaignCodec.Read(text, SaveTestContent.Load());

        Assert.True(read.IsSuccess, string.Join("; ", read.Errors));
        var equipment = Assert.Single(read.Value.Characters).Equipment;
        Assert.Equal("iron_sword", equipment.Weapon?.ItemId.Value);
        Assert.Equal("leather_armor", equipment.Chest?.ItemId.Value);
        Assert.Equal([EquipmentSlot.Chest, EquipmentSlot.Weapon], equipment.Worn.Select(worn => worn.Slot));
        Assert.Equal(CampaignSchema.CurrentVersion, read.Value.SchemaVersion);
    }

    [Fact]
    public void AHelmetThatWasTheArmorOfVersion11_GoesOnTheHead()
    {
        var root = JsonNode.Parse(File.ReadAllText(Path.Combine(SamplesDirectory, "campaign.v11.json")))!;
        root["characters"]![0]!["equipment"]!["armor"]!["itemId"] = "iron_helmet";

        var read = CampaignCodec.Read(root.ToJsonString(), SaveTestContent.Load());

        Assert.True(read.IsSuccess, string.Join("; ", read.Errors));
        var equipment = read.Value.Characters[0].Equipment;
        Assert.Equal("iron_helmet", equipment.Head?.ItemId.Value);
        Assert.Null(equipment.Chest);
        Assert.Equal("iron_sword", equipment.Weapon?.ItemId.Value);
    }

    [Fact]
    public void EverySlotIsSavedAndLoadedBack()
    {
        var campaign = NewCampaign();
        var worn = new CampaignEquipment(
            Head: new ItemStack(HelmetInstance, new ItemId("iron_helmet"), 1),
            Feet: new ItemStack(BootsInstance, new ItemId("iron_boots"), 1),
            Weapon: new ItemStack(SampleCampaigns.SwordInstance, new ItemId("iron_sword"), 1));
        var character = campaign.Characters[0] with { Inventory = [], Equipment = worn };

        var text = CampaignCodec.Write(campaign with { Characters = [character] });
        var read = CampaignCodec.Read(text, SaveTestContent.Load());

        Assert.True(read.IsSuccess, string.Join("; ", read.Errors));
        Assert.Equal(worn, read.Value.Characters[0].Equipment);
        Assert.Contains("\"offhand\": null", text, StringComparison.Ordinal);
        Assert.DoesNotContain("\"armor\"", text, StringComparison.Ordinal);
    }

    [Fact]
    public void APieceInTheSlotOfAnother_WhoseOwnSlotIsTaken_GoesIntoTheGrid()
    {
        var campaign = NewCampaign();
        var character = campaign.Characters[0] with
        {
            Inventory = [],
            Equipment = new CampaignEquipment(
                Head: new ItemStack(HelmetInstance, new ItemId("iron_helmet"), 1),
                Chest: new ItemStack(BootsInstance, new ItemId("iron_helmet"), 1)),
        };

        var read = CampaignCodec.Read(CampaignCodec.Write(campaign with { Characters = [character] }), SaveTestContent.Load());

        Assert.True(read.IsSuccess, string.Join("; ", read.Errors));
        var loaded = read.Value.Characters[0];
        Assert.Equal(HelmetInstance, loaded.Equipment.Head?.ItemInstanceId);
        Assert.Null(loaded.Equipment.Chest);
        Assert.Equal(BootsInstance, Assert.Single(loaded.Inventory).Item.ItemInstanceId);
    }

    [Fact]
    public void AnItemThatIsNotWornInAnySlot_IsUnreadable()
    {
        var campaign = NewCampaign();
        var character = campaign.Characters[0] with
        {
            Equipment = new CampaignEquipment(Neck: new ItemStack(HelmetInstance, new ItemId("healing_herb"), 1)),
        };

        var read = CampaignCodec.Read(CampaignCodec.Write(campaign with { Characters = [character] }), SaveTestContent.Load());

        Assert.Equal(SaveErrorCodes.SaveUnreadable, Assert.Single(read.Errors).Code);
        Assert.Contains("equipment.neck", read.Errors[0].Detail, StringComparison.Ordinal);
    }

    [Fact]
    public void AReportWithAPieceOutOfItsSlot_IsRefused_AndTheHostKeepsWhatItHad()
    {
        var campaign = NewCampaign();
        var own = campaign.Characters[0];
        var reported = own with
        {
            Inventory = [],
            Equipment = new CampaignEquipment(Chest: new ItemStack(HelmetInstance, new ItemId("iron_helmet"), 1)),
        };

        var result = MemberCharacters.Report(campaign, SaveTestContent.Load(), SampleCampaigns.MemberId, reported);

        Assert.Equal(SaveErrorCodes.EquipmentRefused, Assert.Single(result.Errors).Code);
        Assert.Contains("equipment.chest", result.Errors[0].Detail, StringComparison.Ordinal);
    }

    [Fact]
    public void AReportWithEveryPieceInItsSlot_IsKept()
    {
        var campaign = NewCampaign();
        var own = campaign.Characters[0];
        var worn = new CampaignEquipment(Head: new ItemStack(HelmetInstance, new ItemId("iron_helmet"), 1), Weapon: own.Inventory[0].Item);
        var reported = own with { Inventory = [], Equipment = worn };

        var result = MemberCharacters.Report(campaign, SaveTestContent.Load(), SampleCampaigns.MemberId, reported);

        Assert.True(result.IsSuccess, string.Join("; ", result.Errors));
        Assert.Equal(worn, MemberCharacters.Of(result.Value, SampleCampaigns.MemberId)!.Equipment);
    }

    private static Campaign NewCampaign() => SampleCampaigns.WithCharacter(new Campaign(
        CampaignSchema.CurrentVersion,
        Guid.Parse("11111111-2222-4333-8444-555555555555"),
        "Valle",
        1,
        SampleCampaigns.Morning,
        "0.1.0",
        CampaignTime.Start,
        [],
        []));
}
