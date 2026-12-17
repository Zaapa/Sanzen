using Sanzen.Core.Data.Ids;
using Sanzen.Core.Save;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Save;

/// <summary>
/// T-015 nel salvataggio (ARCHITETTURA §8.2, §11.5): inventario ed equipaggiamento del personaggio si
/// salvano e si ricaricano; la versione 3 dello schema porta l'equipaggiamento, e i campioni delle
/// versioni 1 e 2 si caricano ancora, senza niente indossato. Una pila con quantità ≤ 0 non è un salvataggio valido.
/// </summary>
public sealed class EquipmentSaveTests
{
    private static readonly Guid ArmorInstance = Guid.Parse("c3d4e5f6-a7b8-4901-8cde-f01234567890");

    private static string SamplesDirectory => Path.Combine(RepositoryPaths.Root, "core", "Sanzen.Core.Tests", "Save", "Campioni");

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

    [Fact]
    public void TheVersion1SampleLoadsWithNothingWornAndItsInventory()
    {
        var text = File.ReadAllText(Path.Combine(SamplesDirectory, "campaign.v1.json"));

        var read = CampaignCodec.Read(text, SaveTestContent.Load());

        Assert.True(read.IsSuccess, string.Join("; ", read.Errors));
        var character = Assert.Single(read.Value.Characters);
        Assert.Equal(CampaignEquipment.Empty, character.Equipment);
        Assert.Equal(
            [new PlacedStack(0, 0, new ItemStack(SampleCampaigns.SwordInstance, new ItemId("iron_sword"), 1)), new PlacedStack(1, 0, new ItemStack(SampleCampaigns.HerbInstance, new ItemId("healing_herb"), 7))],
            character.Inventory);
    }

    [Fact]
    public void TheVersion2SampleLoadsWithNothingWornAndItsLevel()
    {
        var text = File.ReadAllText(Path.Combine(SamplesDirectory, "campaign.v2.json"));

        var read = CampaignCodec.Read(text, SaveTestContent.Load());

        Assert.True(read.IsSuccess, string.Join("; ", read.Errors));
        var character = Assert.Single(read.Value.Characters);
        Assert.Equal((CampaignEquipment.Empty, 3, 260), (character.Equipment, character.Level, character.Experience));
        Assert.Equal(2, character.Inventory.Count);
    }

    [Fact]
    public void InventoryAndEquipmentAreSavedAndLoadedBack()
    {
        var campaign = NewCampaign();
        var worn = new CampaignEquipment(
            Weapon: new ItemStack(SampleCampaigns.SwordInstance, new ItemId("iron_sword"), 1),
            Chest: new ItemStack(ArmorInstance, new ItemId("leather_armor"), 1));
        var character = campaign.Characters[0] with
        {
            Inventory = [new PlacedStack(1, 0, new ItemStack(SampleCampaigns.HerbInstance, new ItemId("healing_herb"), 7))],
            Equipment = worn,
        };

        var text = CampaignCodec.Write(campaign with { Characters = [character] });
        var read = CampaignCodec.Read(text, SaveTestContent.Load());

        Assert.True(read.IsSuccess, string.Join("; ", read.Errors));
        Assert.Equal(worn, read.Value.Characters[0].Equipment);
        Assert.Equal(character.Inventory, read.Value.Characters[0].Inventory);
        Assert.Contains("\"equipment\"", text, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public void AQuantityNotAboveZeroInTheInventoryIsUnreadable(int quantity)
    {
        var text = File.ReadAllText(Path.Combine(SamplesDirectory, "campaign.v1.json"))
            .Replace("\"quantity\": 7", $"\"quantity\": {quantity}", StringComparison.Ordinal);

        var read = CampaignCodec.Read(text, SaveTestContent.Load());

        Assert.False(read.IsSuccess);
        var error = Assert.Single(read.Errors);
        Assert.Equal(SaveErrorCodes.SaveUnreadable, error.Code);
        Assert.Contains("characters[0].inventory[1].item.quantity", error.Detail, StringComparison.Ordinal);
    }

    [Fact]
    public void AQuantityNotAboveZeroOrAnUnknownItemInTheEquipmentIsUnreadable()
    {
        var campaign = NewCampaign();
        var character = campaign.Characters[0] with
        {
            Equipment = new CampaignEquipment(
                Weapon: new ItemStack(SampleCampaigns.SwordInstance, new ItemId("moon_blade"), 1),
                Chest: new ItemStack(ArmorInstance, new ItemId("leather_armor"), 0)),
        };

        var read = CampaignCodec.Read(CampaignCodec.Write(campaign with { Characters = [character] }), SaveTestContent.Load());

        Assert.Equal(2, read.Errors.Count);
        Assert.All(read.Errors, error => Assert.Equal(SaveErrorCodes.SaveUnreadable, error.Code));
        Assert.Contains(read.Errors, error => error.Detail.Contains("characters[0].equipment.weapon.itemId", StringComparison.Ordinal)
            && error.Detail.Contains("moon_blade", StringComparison.Ordinal));
        Assert.Contains(read.Errors, error => error.Detail.Contains("characters[0].equipment.chest.quantity", StringComparison.Ordinal));
    }

    // Nota della review (n. 1): ciò che si legge nell'equipaggiamento è un oggetto solo, che si indossa; nell'inventario un oggetto che non
    // si impila sta uno per posto. Un pezzo nel posto di un altro, dalla SNZ-209, si rimette a posto (EquipmentSlotsSaveTests).
    public static TheoryData<string, string, int, string, string> WrongWornItems() => new()
    {
        { "weapon", "iron_sword", 3, "characters[0].equipment.weapon.quantity", "3" },
        { "weapon", "healing_herb", 1, "characters[0].equipment.weapon.itemId", "healing_herb" },
        { "chest", "healing_herb", 1, "characters[0].equipment.chest.itemId", "healing_herb" },
    };

    [Theory]
    [MemberData(nameof(WrongWornItems))]
    public void AWornItemThatIsNotOneOfTheKindOfItsSlotIsUnreadable(string slot, string itemId, int quantity, string field, string named)
    {
        var campaign = NewCampaign();
        var stack = new ItemStack(ArmorInstance, new ItemId(itemId), quantity);
        var equipment = slot == "weapon" ? new CampaignEquipment(Weapon: stack) : new CampaignEquipment(Chest: stack);
        var character = campaign.Characters[0] with { Equipment = equipment };

        var read = CampaignCodec.Read(CampaignCodec.Write(campaign with { Characters = [character] }), SaveTestContent.Load());

        var error = Assert.Single(read.Errors);
        Assert.Equal(SaveErrorCodes.SaveUnreadable, error.Code);
        Assert.Contains(field, error.Detail, StringComparison.Ordinal);
        Assert.Contains(named, error.Detail, StringComparison.Ordinal);
    }

    [Fact]
    public void AnInventoryPileOfAnItemThatDoesNotStackHoldsOneItem()
    {
        var text = File.ReadAllText(Path.Combine(SamplesDirectory, "campaign.v1.json"))
            .Replace("\"itemId\": \"iron_sword\",\n          \"quantity\": 1", "\"itemId\": \"iron_sword\",\n          \"quantity\": 2", StringComparison.Ordinal);
        Assert.Contains("\"quantity\": 2", text, StringComparison.Ordinal);

        var read = CampaignCodec.Read(text, SaveTestContent.Load());

        var error = Assert.Single(read.Errors);
        Assert.Contains("characters[0].inventory[0].item.quantity", error.Detail, StringComparison.Ordinal);
    }
}
