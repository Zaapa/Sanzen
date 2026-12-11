using System.Net;
using System.Net.Sockets;

namespace Sanzen.Core.Net.Protocol;

/// <summary>
/// Gli indirizzi di questo PC che servono a chi ospita (ARCHITETTURA §6.2, D-44): quello di rete locale
/// che va nel codice d'invito e quelli da dire agli amici, compreso l'indirizzo della rete privata
/// virtuale di ripiego (Tailscale e ZeroTier danno indirizzi privati o del blocco 100.64.0.0/10).
/// Solo IPv4, senza loopback né indirizzi automatici 169.254.x.x.
/// </summary>
public static class HostAddresses
{
    /// <summary>Gli indirizzi da dire agli amici: prima quelli di rete locale, poi quelli della rete privata virtuale, poi gli altri.</summary>
    public static IReadOnlyList<IPAddress> Shareable(IEnumerable<IPAddress> addresses)
    {
        ArgumentNullException.ThrowIfNull(addresses);
        return
        [
            .. addresses
                .Where(address => address.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(address)
                    && !IsLinkLocal(address) && !address.Equals(IPAddress.Any))
                .Distinct()
                .OrderBy(Rank)
                .ThenBy(address => address.ToString(), StringComparer.Ordinal),
        ];
    }

    /// <summary>
    /// L'indirizzo di rete locale del codice d'invito: il primo di <see cref="Shareable"/>, o il loopback
    /// se il PC non ne ha (allora si gioca solo su questo PC).
    /// </summary>
    public static IPAddress InviteAddress(IEnumerable<IPAddress> addresses) =>
        Shareable(addresses).FirstOrDefault() ?? IPAddress.Loopback;

    private static int Rank(IPAddress address)
    {
        var b = address.GetAddressBytes();
        if (b[0] == 192 && b[1] == 168)
        {
            return 0;
        }

        if (b[0] == 10 || (b[0] == 172 && b[1] is >= 16 and <= 31))
        {
            return 1;
        }

        return b[0] == 100 && b[1] is >= 64 and <= 127 ? 2 : 3;
    }

    private static bool IsLinkLocal(IPAddress address)
    {
        var b = address.GetAddressBytes();
        return b[0] == 169 && b[1] == 254;
    }
}
