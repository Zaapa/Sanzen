using System.Net;
using System.Net.Sockets;
using System.Text.RegularExpressions;
using Sanzen.Core.Common;

namespace Sanzen.Core.Net.Protocol;

/// <summary>
/// Dove si collega «Unisciti» (ARCHITETTURA §6.2, D-44): il testo che la persona scrive o incolla è un
/// codice d'invito (<c>SNZ-…</c>) o l'indirizzo dell'ospite scritto a mano, <c>ip:porta</c> o solo
/// <c>ip</c> (allora vale la porta di default), il caso della rete privata virtuale di ripiego.
/// </summary>
/// <param name="Candidates">Gli indirizzi da provare, nell'ordine.</param>
/// <param name="FromInvite">Se il testo era un codice d'invito.</param>
public sealed partial record JoinTarget(IReadOnlyList<IPEndPoint> Candidates, bool FromInvite)
{
    public const string EmptyCode = "join.address_empty";
    public const string InvalidInviteCode = "join.invite_invalid";
    public const string InvalidAddressCode = "join.address_invalid";

    public static Result<JoinTarget> Parse(string? text)
    {
        var trimmed = (text ?? string.Empty).Trim();
        if (trimmed.Length == 0)
        {
            return Fail(EmptyCode, "nessun codice o indirizzo");
        }

        if (InviteCode.LooksLikeInvite(trimmed))
        {
            return InviteCode.TryDecode(trimmed, out var code)
                ? Result<JoinTarget>.Success(new JoinTarget(code!.Candidates(), true))
                : Fail(InvalidInviteCode, trimmed);
        }

        return TryParseAddress(trimmed, out var endpoint)
            ? Result<JoinTarget>.Success(new JoinTarget([endpoint!], false))
            : Fail(InvalidAddressCode, trimmed);
    }

    private static bool TryParseAddress(string text, out IPEndPoint? endpoint)
    {
        endpoint = null;
        string host;
        var port = NetProtocol.DefaultPort;
        var ipv4 = IPv4WithPort().Match(text);
        var ipv6 = IPv6WithPort().Match(text);
        if (ipv4.Success)
        {
            host = ipv4.Groups["host"].Value;
            if (ipv4.Groups["port"].Success && !TryParsePort(ipv4.Groups["port"].Value, out port))
            {
                return false;
            }
        }
        else if (ipv6.Success)
        {
            host = ipv6.Groups["host"].Value;
            if (!TryParsePort(ipv6.Groups["port"].Value, out port))
            {
                return false;
            }
        }
        else if (text.Count(c => c == ':') >= 2)
        {
            host = text;
        }
        else
        {
            return false;
        }

        if (!IPAddress.TryParse(host, out var address) || address.Equals(IPAddress.Any) || address.Equals(IPAddress.IPv6Any)
            || address.Equals(IPAddress.Broadcast) || IsMulticast(address))
        {
            return false;
        }

        endpoint = new IPEndPoint(address, port);
        return true;
    }

    private static bool TryParsePort(string text, out int port) =>
        int.TryParse(text, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out port)
        && port is > 0 and <= 65535;

    private static bool IsMulticast(IPAddress address) => address.AddressFamily == AddressFamily.InterNetwork
        ? address.GetAddressBytes()[0] is >= 224 and <= 239
        : address.IsIPv6Multicast;

    private static Result<JoinTarget> Fail(string code, string detail) => Result<JoinTarget>.Failure([new Error(code, detail)]);

    [GeneratedRegex(@"^(?<host>\d{1,3}(\.\d{1,3}){3})(:(?<port>\d{1,5}))?$")]
    private static partial Regex IPv4WithPort();

    [GeneratedRegex(@"^\[(?<host>[0-9A-Fa-f:.]+)\]:(?<port>\d{1,5})$")]
    private static partial Regex IPv6WithPort();
}
