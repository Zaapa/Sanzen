using Sanzen.Core.Net.Protocol;

namespace Sanzen.Core.Tests.Net;

/// <summary>
/// T-010, ARCHITETTURA §6.3: chi riceve mostra gli stati sull'orologio di chi li manda, 100 ms indietro.
/// La distanza fra i due orologi si stima dal campione arrivato più in fretta.
/// </summary>
public sealed class PlaybackClockTests
{
    [Fact]
    public void WithoutStates_ThereIsNoTimeToShow()
    {
        Assert.Null(new PlaybackClock().RenderStamp(1000));
    }

    [Fact]
    public void TheTimeShown_IsTheSendersClock_MinusTheDelay()
    {
        var clock = new PlaybackClock();

        // L'ospite è a 5000 quando questo PC è a 1000; il campione arriva in 20 ms.
        clock.Observe(5000, 1020);

        Assert.Equal(5000 + 80 - NetTiming.InterpolationDelayMsec, clock.RenderStamp(1100));
    }

    [Fact]
    public void ALateState_DoesNotMoveTheClockBack()
    {
        var clock = new PlaybackClock();
        clock.Observe(5000, 1010);
        clock.Observe(5050, 1200);

        Assert.Equal(5000 + 190 - NetTiming.InterpolationDelayMsec, clock.RenderStamp(1200));
    }

    [Fact]
    public void AFasterState_BringsTheClockForward()
    {
        var clock = new PlaybackClock();
        clock.Observe(5000, 1100);
        clock.Observe(5100, 1110);

        Assert.Equal(5100 - NetTiming.InterpolationDelayMsec, clock.RenderStamp(1110));
    }

    [Fact]
    public void ASenderClockThatRunsSlower_IsFollowedWithinTwoWindows()
    {
        var clock = new PlaybackClock();
        clock.Observe(5000, 1000);

        // Dopo, l'orologio di chi manda risulta 30 ms più indietro (deriva fra due PC): la vecchia stima
        // non deve restare per sempre, o si mostrerebbe oltre l'ultimo stato ricevuto.
        for (var local = 1050L; local <= 1000 + (2 * PlaybackClock.WindowMsec) + 50; local += 50)
        {
            clock.Observe(4000 + local - 30, local);
        }

        var now = 1000 + (2 * PlaybackClock.WindowMsec) + 50;
        Assert.Equal(4000 + now - 30 - NetTiming.InterpolationDelayMsec, clock.RenderStamp(now));
    }
}
