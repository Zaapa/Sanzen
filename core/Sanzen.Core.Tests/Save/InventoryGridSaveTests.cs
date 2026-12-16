using System.Text.Json.Nodes;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Save;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Save;

/// <summary>
/// SNZ-198: dalla versione 8 l'inventario salvato è una griglia, con ogni pila al suo posto. Un salvataggio della versione 7 si legge
/// mettendo le pile di prima, nel loro ordine, nel primo posto libero dove entrano; quelle che non entrano aspettano a terra al campo
/// base, e nessuna si perde. Nei contenuti di prova la griglia è 4 × 3, la spada 1×2, l'armatura 2×2 e l'erba 1×1.
/// </summary>
public sealed class InventoryGridSaveTests
{
    private static string SamplesDirectory => Path.Combine(RepositoryPaths.Root, "core", "Sanzen.Core.Tests", "Save", "Campioni");

    [Fact]
    public void TheVersion7Sample_PutsItsPilesInTheGrid_InTheirOrder()
    {
        var read = CampaignCodec.Read(File.ReadAllText(Path.Combine(SamplesDirectory, "campaign.v7.json")), SaveTestContent.Load());

        Assert.True(read.IsSuccess, string.Join("; ", read.Errors));
        Assert.Equal(
            [(0, 0, "iron_sword", 1), (1, 0, "healing_herb", 7)],
            read.Value.Characters[0].Inventory.Select(placed => (placed.X ?? -1, placed.Y ?? -1, placed.Item.ItemId.Value, placed.Item.Quantity)));
        Assert.Empty(read.Value.BaseCampGround!);
    }

    [Fact]
    public void AVersion7InventoryThatDoesNotFit_LeavesTheRestOnTheGroundAtTheBaseCamp_AndLosesNothing()
    {
        var root = JsonNode.Parse(File.ReadAllText(Path.Combine(SamplesDirectory, "campaign.v7.json")))!.AsObject();
        root["characters"]![0]!["inventory"] = new JsonArray(Stack(1, "leather_armor"), Stack(2, "iron_sword"), null, Stack(3, "healing_herb"), Stack(4, "leather_armor"), Stack(5, "leather_armor"));

        var read = CampaignCodec.Read(root.ToJsonString(), SaveTestContent.Load());

        Assert.True(read.IsSuccess, string.Join("; ", read.Errors));
        Assert.Equal(
            [(0, 0, 1), (2, 0, 2), (3, 0, 3)],
            read.Value.Characters[0].Inventory.Select(placed => (placed.X ?? -1, placed.Y ?? -1, Number(placed.Item))));
        Assert.Equal([4, 5], read.Value.BaseCampGround!.Select(Number));

        // Riscritta e riletta, la partita è la stessa: le pile a terra restano lì finché qualcuno non le fa nascere.
        var again = CampaignCodec.Read(CampaignCodec.Write(read.Value), SaveTestContent.Load());
        Assert.Equal(CampaignSchema.CurrentVersion, again.Value.SchemaVersion);
        Assert.Equal(read.Value.Characters[0].Inventory, again.Value.Characters[0].Inventory);
        Assert.Equal(read.Value.BaseCampGround, again.Value.BaseCampGround);
    }

    [Fact]
    public void APileWithoutARightPlace_GoesToTheFirstFreePlace()
    {
        var campaign = SampleCampaigns.WithCharacter(Empty);
        var sword = new ItemStack(Guid.NewGuid(), new ItemId("iron_sword"), 1);
        var armor = new ItemStack(Guid.NewGuid(), new ItemId("leather_armor"), 1);
        var herb = new ItemStack(Guid.NewGuid(), new ItemId("healing_herb"), 2);
        var odd = campaign.Characters[0] with
        {
            Inventory = [new PlacedStack(1, 1, armor), new PlacedStack(2, 1, sword), new PlacedStack(3, 2, herb), new PlacedStack(9, 0, herb with { ItemInstanceId = Guid.NewGuid() })],
        };

        var read = CampaignCodec.Read(CampaignCodec.Write(campaign with { Characters = [odd] }), SaveTestContent.Load());

        Assert.True(read.IsSuccess, string.Join("; ", read.Errors));
        Assert.Equal(
            [(1, 1, "leather_armor"), (3, 2, "healing_herb"), (0, 0, "iron_sword"), (1, 0, "healing_herb")],
            read.Value.Characters[0].Inventory.Select(placed => (placed.X ?? -1, placed.Y ?? -1, placed.Item.ItemId.Value)));
    }

    [Fact]
    public void AnUnknownObjectOnTheGroundAtTheBaseCamp_IsUnreadable()
    {
        var campaign = SampleCampaigns.WithCharacter(Empty) with
        {
            BaseCampGround = [new ItemStack(Guid.NewGuid(), new ItemId("spada_che_non_esiste"), 1)],
        };

        var read = CampaignCodec.Read(CampaignCodec.Write(campaign), SaveTestContent.Load());

        Assert.False(read.IsSuccess);
        Assert.Equal(SaveErrorCodes.SaveUnreadable, read.Errors[0].Code);
    }

    private static Campaign Empty => new(CampaignSchema.CurrentVersion, Guid.Parse("19819819-2222-4333-8444-555555555555"), "Prova SNZ-198", 1,
        SampleCampaigns.Morning, "0.1.0", CampaignTime.Start, [], []);

    private static JsonObject Stack(int number, string itemId) => new()
    {
        ["itemInstanceId"] = Guid.Parse($"00000000-0000-0000-0000-{number:D12}").ToString(),
        ["itemId"] = itemId,
        ["quantity"] = 1,
    };

    private static int Number(ItemStack stack) => int.Parse(stack.ItemInstanceId.ToString()[^12..], System.Globalization.CultureInfo.InvariantCulture);
}
