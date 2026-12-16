using Sanzen.Core.Save;

namespace Sanzen.Core.Tests.Save;

/// <summary>SNZ-195: il nome proposto nel passo del salvataggio di «Nuova partita».</summary>
public sealed class ProposedNameTests
{
    [Fact]
    public void WithoutCampaignsTheFirstNumberIsProposed()
    {
        Assert.Equal("Partita 1", NewGame.ProposedName("Partita {n}", []));
    }

    [Fact]
    public void TheFirstFreeNumberIsProposed()
    {
        Assert.Equal("Partita 3", NewGame.ProposedName("Partita {n}", ["Partita 1", "Valle", "Partita 2"]));
        Assert.Equal("Partita 1", NewGame.ProposedName("Partita {n}", ["Partita 2", null]));
    }

    [Fact]
    public void ATakenNameIsComparedAsItIsSaved_TrimmedAndIgnoringCase()
    {
        Assert.Equal("Game 2", NewGame.ProposedName("Game {n}", ["  game 1 ​"]));
    }

    [Fact]
    public void ATemplateWithoutTheNumberIsProposedAsItIs()
    {
        Assert.Equal("Nuova partita", NewGame.ProposedName("Nuova partita", ["Nuova partita"]));
    }

    [Fact]
    public void TheProposedNameIsAValidCampaignName()
    {
        Assert.True(CampaignStore.IsValidName(NewGame.ProposedName("Partita {n}", ["Partita 1"])));
    }
}
