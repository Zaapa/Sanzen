namespace Sanzen.Relay;

/// <summary>
/// Una partita fissa letta all'avvio (<see cref="RelayConfig.LoadFixedMatches"/>): numero, segreto, chiave del server, legami. Non è
/// un <c>record</c>, così nessun <c>ToString</c> scrive il segreto in un log.
/// </summary>
public sealed class FixedMatch(uint number, ulong secret, byte[] serverKey, int maxLinks)
{
    public uint Number { get; } = number;

    public ulong Secret { get; } = secret;

    public byte[] ServerKey { get; } = serverKey;

    public int MaxLinks { get; } = maxLinks;
}
