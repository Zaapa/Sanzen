using Sanzen.Core.Common.Commands;

namespace Sanzen.Core.Tests.Common;

// SNZ-213: la freccia su richiama i comandi di prima, la freccia giù torna alla riga che si scriveva.
public sealed class CommandHistoryTests
{
    [Fact]
    public void Up_GoesBackFromTheLast_AndDown_ComesBackToTheDraft()
    {
        var history = new CommandHistory();
        history.Add("vai casa");
        history.Add("dai iron_sword");

        Assert.Equal("dai iron_sword", history.Previous("ora"));
        Assert.Equal("vai casa", history.Previous("dai iron_sword"));
        Assert.Equal("vai casa", history.Previous("vai casa"));
        Assert.Equal("dai iron_sword", history.Next());
        Assert.Equal("ora", history.Next());
        Assert.Equal("ora", history.Next());
    }

    [Fact]
    public void AnEmptyLine_AndTheSameLineTwice_AreRememberedOnce()
    {
        var history = new CommandHistory();
        history.Add("vai casa");
        history.Add("vai casa");
        history.Add("   ");

        Assert.Equal(["vai casa"], history.Lines);
    }

    [Fact]
    public void WithoutLines_UpKeepsTheDraft_AndOnlyTheLastOnesAreKept()
    {
        var history = new CommandHistory();
        Assert.Equal("ora 7:00", history.Previous("ora 7:00"));

        for (var index = 0; index < CommandHistory.Capacity + 5; index++)
        {
            history.Add($"giorno {index + 1}");
        }

        Assert.Equal(CommandHistory.Capacity, history.Lines.Count);
        Assert.Equal("giorno 6", history.Lines[0]);
    }
}
