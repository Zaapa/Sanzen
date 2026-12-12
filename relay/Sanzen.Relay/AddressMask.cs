using System.Net;
using System.Net.Sockets;

namespace Sanzen.Relay;

/// <summary>
/// Come un indirizzo compare nel log (RELAY.md §5.3): mai intero, al più il prefisso /24
/// (<c>203.0.113.x</c>).
/// </summary>
public static class AddressMask
{
    public static string Prefix24(IPAddress address)
    {
        if (address.IsIPv4MappedToIPv6)
        {
            address = address.MapToIPv4();
        }

        if (address.AddressFamily != AddressFamily.InterNetwork)
        {
            return "(indirizzo non IPv4)";
        }

        var b = address.GetAddressBytes();
        return $"{b[0]}.{b[1]}.{b[2]}.x";
    }

    /// <summary>L'indirizzo d'ascolto, per la riga d'avvio.</summary>
    public static string Listen(IPAddress address) =>
        address.Equals(IPAddress.Any) ? "tutte le interfacce"
        : IPAddress.IsLoopback(address) ? "loopback"
        : Prefix24(address);
}
