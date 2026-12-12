using System.Net;
using System.Net.Sockets;
using System.Text.RegularExpressions;
using Sanzen.Core.Common;

namespace Sanzen.Core.Net.Protocol;

/// <summary>
/// Dove si collega «Unisciti» (ARCHITETTURA §6.2, D-44): il testo che la persona scrive o incolla è un
/// codice d'invito (<c>SNZ-…</c>, formato 1 o 2) o l'indirizzo dell'ospite scritto a mano, <c>ip:porta</c>
/// o solo <c>ip</c> (allora vale la porta di default). Dalla 1.3 è una lista ordinata di
/// <see cref="JoinDestination"/>, ognuna diretta o via relay; l'ordine del formato 2 dipende dagli
/// indirizzi di chi entra (<see cref="InviteCode.Destinations"/>). Un indirizzo scritto a mano è una sola
/// destinazione diretta.
/// </summary>
/// <param name="Destinations">Le destinazioni da provare, nell'ordine.</param>
/// <param name="FromInvite">Se il testo era un codice d'invito.</param>
public sealed partial record JoinTarget(IReadOnlyList<JoinDestination> Destinations, bool FromInvite)
{
    public const string EmptyCode = "join.address_empty";
    public const string InvalidInviteCode = "join.invite_invalid";
    public const string InvalidAddressCode = "join.address_invalid";

    /// <summary>Gli indirizzi delle destinazioni, nell'ordine (dell'ospite o del relay).</summary>
    public IReadOnlyList<IPEndPoint> Candidates => [.. Destinations.Select(destination => destination.Endpoint)];

    /// <summary>Il testo, per chi non ha indirizzi di rete locale da confrontare (il formato 2 va subito al relay).</summary>
    public static Result<JoinTarget> Parse(string? text) => Parse(text, []);

    /// <summary>Il testo, con gli indirizzi di questo PC (<paramref name="localAddresses"/>) per l'ordine del formato 2.</summary>
    public static Result<JoinTarget> Parse(string? text, IEnumerable<IPAddress> localAddresses)
    {
        ArgumentNullException.ThrowIfNull(localAddresses);
        var trimmed = (text ?? string.Empty).Trim();
        if (trimmed.Length == 0)
        {
            return Fail(EmptyCode, "nessun codice o indirizzo");
        }

        if (InviteCode.LooksLikeInvite(trimmed))
        {
            // Il dettaglio dell'errore non ripete il testo: un codice di formato 2 porta il segreto di partita.
            return InviteCode.TryDecode(trimmed, out var code)
                ? Result<JoinTarget>.Success(new JoinTarget(code!.Destinations(localAddresses), true))
                : Fail(InvalidInviteCode, $"codice d'invito di {trimmed.Length} caratteri non valido");
        }

        return TryParseAddress(trimmed, out var endpoint)
            ? Result<JoinTarget>.Success(new JoinTarget([JoinDestination.Direct(endpoint!)], false))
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
