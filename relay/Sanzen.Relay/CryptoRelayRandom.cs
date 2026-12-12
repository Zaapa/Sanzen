using System.Security.Cryptography;

namespace Sanzen.Relay;

/// <summary>Il caso crittografico del sistema: numeri, segreti e gettoni non si indovinano.</summary>
public sealed class CryptoRelayRandom : IRelayRandom
{
    public void Fill(Span<byte> target) => RandomNumberGenerator.Fill(target);
}
