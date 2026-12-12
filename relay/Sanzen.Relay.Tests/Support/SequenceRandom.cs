namespace Sanzen.Relay.Tests.Support;

/// <summary>Un caso ripetibile (non crittografico): ogni byte il seguente di una sequenza con seme.</summary>
internal sealed class SequenceRandom(int seed = 67) : IRelayRandom
{
    private readonly Random _random = new(seed);

    public void Fill(Span<byte> target) => _random.NextBytes(target);
}
