using Sanzen.Core.Net.Protocol;

namespace Sanzen.Core.Tests.Net;

/// <summary>SNZ-400: il passaggio che un client chiede all'ospite viaggia come numero, e un numero che non è un passaggio non si legge.</summary>
public class PassageTests
{
    [Theory]
    [InlineData(1, Passage.Portal)]
    [InlineData(2, Passage.Descent)]
    [InlineData(3, Passage.Exit)]
    public void TheNumbers_AreStable(int value, Passage passage)
    {
        Assert.Equal(value, (int)passage);
        Assert.Equal(passage, Passages.Read(value));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    [InlineData(-1)]
    [InlineData(int.MaxValue)]
    public void AnotherNumber_IsNotAPassage(int value) => Assert.Null(Passages.Read(value));
}
