using System.Net;
using Sanzen.Core.Net.Protocol;

namespace Sanzen.Core.Tests.Net;

/// <summary>
/// T-009: gli indirizzi di chi ospita. Nel codice d'invito va quello di rete locale; agli amici si
/// mostrano anche quelli della rete privata virtuale di ripiego (D-44), mai loopback o 169.254.x.x.
/// </summary>
public sealed class HostAddressesTests
{
    [Fact]
    public void HomeNetworkFirst_ThenTheVirtualNetwork_WithoutLoopbackLinkLocalOrIPv6()
    {
        var addresses = new[] { "127.0.0.1", "100.101.102.103", "169.254.10.1", "::1", "fe80::1", "192.168.1.20", "10.0.0.4", "192.168.1.20" }
            .Select(IPAddress.Parse);

        var shareable = HostAddresses.Shareable(addresses);

        Assert.Equal(["192.168.1.20", "10.0.0.4", "100.101.102.103"], shareable.Select(address => address.ToString()));
        Assert.Equal(IPAddress.Parse("192.168.1.20"), HostAddresses.InviteAddress(addresses));
    }

    [Fact]
    public void WithoutANetwork_TheInviteUsesLoopback()
    {
        Assert.Equal(IPAddress.Loopback, HostAddresses.InviteAddress([IPAddress.Loopback, IPAddress.IPv6Loopback]));
        Assert.Empty(HostAddresses.Shareable([]));
    }
}
