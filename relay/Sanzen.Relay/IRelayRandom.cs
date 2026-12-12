namespace Sanzen.Relay;

/// <summary>Il caso per numeri, segreti e gettoni di partita (quello crittografico, o uno fisso nelle prove).</summary>
public interface IRelayRandom
{
    void Fill(Span<byte> target);
}
