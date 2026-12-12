namespace Sanzen.Core.Net.Relay;

/// <summary>
/// <c>POLL</c>, dal canale di controllo dell'ospite: quali client aspettano il <c>BIND</c>. Tiene viva la
/// partita anche quando nessuno è ancora entrato. Forma (64 byte): [intestazione 4][partita 4][gettone 8][zeri].
/// </summary>
public sealed record RelayPoll(uint MatchId, ulong HostToken)
{
    public byte[] Encode() => RelayHostRequest.Encode(RelayMessageKind.Poll, MatchId, HostToken);

    public static bool TryDecode(ReadOnlySpan<byte> data, out RelayPoll? request)
    {
        request = RelayHostRequest.TryDecode(data, RelayMessageKind.Poll, out var match, out var token)
            ? new RelayPoll(match, token)
            : null;
        return request is not null;
    }
}
