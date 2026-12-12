namespace Sanzen.Relay.Tests.Support;

/// <summary>L'orologio finto: l'ora del muro e quello monotono vanno avanti solo con <see cref="Advance"/>.</summary>
internal sealed class FakeTime : TimeProvider
{
    private DateTimeOffset _now = new(2026, 12, 12, 20, 0, 0, TimeSpan.Zero);

    public override DateTimeOffset GetUtcNow() => _now;

    public override long GetTimestamp() => _now.UtcTicks;

    public override long TimestampFrequency => TimeSpan.TicksPerSecond;

    public void Advance(TimeSpan by) => _now += by;
}
