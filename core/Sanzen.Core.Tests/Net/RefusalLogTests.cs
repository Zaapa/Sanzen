using Sanzen.Core.Net.Protocol;

namespace Sanzen.Core.Tests.Net;

/// <summary>SNZ-92: una raffica di richieste rifiutate scrive al più una riga al secondo per client, col conteggio.</summary>
public sealed class RefusalLogTests
{
    [Fact]
    public void ABurst_IsOneLineASecondForEachClient_AndNoneIsLost()
    {
        var log = new RefusalLog();
        var lines = 0;
        for (var now = 0; now < 5000; now++)
        {
            lines += log.Add(1, "no", now) is null ? 0 : 1;
            lines += log.Due(now).Count;
        }

        Assert.InRange(lines, 5, 6);
        Assert.Equal("altro", log.Add(2, "altro", 4999));
    }

    [Fact]
    public void TheSilentOnes_AreCountedInTheNextLine_OrWhenTheSecondIsOver()
    {
        var log = new RefusalLog();
        Assert.Equal("uno", log.Add(1, "uno", 0));
        Assert.Null(log.Add(1, "due", 10));
        Assert.Equal("tre (e altri 1 rifiuti)", log.Add(1, "tre", 1000));
        Assert.Null(log.Add(1, "quattro", 1500));
        Assert.Empty(log.Due(1999));
        Assert.Equal("quattro (altri 1 rifiuti in 1000 ms)", Assert.Single(log.Due(2000)));
        Assert.Empty(log.Due(3000));
    }
}
