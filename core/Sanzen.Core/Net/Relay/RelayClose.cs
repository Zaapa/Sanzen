namespace Sanzen.Core.Net.Relay;

/// <summary>
/// <c>CLOSE</c>, dal canale di controllo dell'ospite: la partita finisce subito («ospite uscito»).
/// Forma (64 byte): [intestazione 4][partita 4][gettone 8][zeri].
/// </summary>
public sealed record RelayClose(uint MatchId, ulong HostToken)
{
    public byte[] Encode() => RelayHostRequest.Encode(RelayMessageKind.Close, MatchId, HostToken);

    public static bool TryDecode(ReadOnlySpan<byte> data, out RelayClose? request)
    {
        request = RelayHostRequest.TryDecode(data, RelayMessageKind.Close, out var match, out var token)
            ? new RelayClose(match, token)
            : null;
        return request is not null;
    }
}
