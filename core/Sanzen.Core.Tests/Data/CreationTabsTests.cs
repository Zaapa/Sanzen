using Sanzen.Core.Data.Registries;

namespace Sanzen.Core.Tests.Data;

/// <summary>SNZ-195: le schede della schermata del personaggio.</summary>
public sealed class CreationTabsTests
{
    [Fact]
    public void TheTabsAreLineageBodyHairAndClothes_InThisOrder()
    {
        Assert.Equal([CreationTab.Lineage, CreationTab.BodyAndFace, CreationTab.Hair, CreationTab.Clothes], CreationTabs.All);
        Assert.Empty(CreationTabs.SlotsOf(CreationTab.Lineage));
    }

    [Fact]
    public void EverySlotIsInExactlyOneTab()
    {
        var shown = CreationTabs.All.SelectMany(CreationTabs.SlotsOf).ToList();

        Assert.Equal(AppearanceSlots.All.Order(), shown.Order());
    }

    [Fact]
    public void AColourIsInTheTabOfWhatItColours()
    {
        Assert.Equal([AppearanceSlot.Skin, AppearanceSlot.Eyes, AppearanceSlot.EyesDye], CreationTabs.SlotsOf(CreationTab.BodyAndFace));
        Assert.Equal([AppearanceSlot.Hair, AppearanceSlot.Beard, AppearanceSlot.HairDye], CreationTabs.SlotsOf(CreationTab.Hair));
        Assert.Equal(
            [AppearanceSlot.Top, AppearanceSlot.TopDye, AppearanceSlot.Bottom, AppearanceSlot.BottomDye, AppearanceSlot.Shoes, AppearanceSlot.ShoesDye],
            CreationTabs.SlotsOf(CreationTab.Clothes));
    }

    [Theory]
    [InlineData(CreationTab.Lineage, 1, CreationTab.BodyAndFace)]
    [InlineData(CreationTab.Clothes, 1, CreationTab.Lineage)]
    [InlineData(CreationTab.Lineage, -1, CreationTab.Clothes)]
    [InlineData(CreationTab.Hair, -1, CreationTab.BodyAndFace)]
    public void TheNextTabAfterTheLastIsTheFirst(CreationTab from, int by, CreationTab expected)
    {
        Assert.Equal(expected, CreationTabs.Step(from, by));
    }
}
