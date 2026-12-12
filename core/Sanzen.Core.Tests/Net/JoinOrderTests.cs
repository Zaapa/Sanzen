using System.Net;
using Sanzen.Core.Net.Protocol;

namespace Sanzen.Core.Tests.Net;

/// <summary>
/// R-3 (ARCHITETTURA §6.2): l'ordine dei tentativi di «Unisciti». Formato 2: chi ha un indirizzo nella
/// stessa /24 dell'ospite prova prima il diretto col tempo breve, poi il relay; gli altri vanno subito al
/// relay. Formato 1: pubblico, poi locale, come prima. Un indirizzo scritto a mano: una sola destinazione.
/// </summary>
public sealed class JoinOrderTests
{
    private static readonly RelayTicket Ticket = new(77, 0xA5A5A5A5A5A5A5A5);
    private static readonly IPEndPoint Relay = new(IPAddress.Parse("203.0.113.9"), 27450);

    private static string Format2(string hostLocal = "192.168.1.20", int port = 27450) =>
        new InviteCode(null, IPAddress.Parse(hostLocal), port, new RelayInvite(Relay, Ticket)).Encode();

    private static IPAddress[] Addresses(params string[] addresses) => [.. addresses.Select(IPAddress.Parse)];

    [Fact]
    public void Format2_InTheSameSubnet_TriesDirectQuicklyThenTheRelay()
    {
        var target = JoinTarget.Parse(Format2(), Addresses("10.0.0.3", "192.168.1.77"));

        Assert.True(target.IsSuccess);
        Assert.True(target.Value.FromInvite);
        Assert.Equal(
            [new JoinDestination(new IPEndPoint(IPAddress.Parse("192.168.1.20"), 27450), null, true), new JoinDestination(Relay, Ticket, false)],
            target.Value.Destinations);
    }

    [Theory]
    [InlineData("192.168.2.20")]
    [InlineData("10.0.0.3")]
    [InlineData("fe80::1")]
    public void Format2_FromAnotherNetwork_GoesStraightToTheRelay(string mine)
    {
        var target = JoinTarget.Parse(Format2(), Addresses(mine));

        var only = Assert.Single(target.Value.Destinations);
        Assert.True(only.ViaRelay);
        Assert.Equal((Relay, Ticket, false), (only.Endpoint, only.Ticket, only.Quick));
    }

    [Fact]
    public void Format2_WithoutLocalAddresses_GoesStraightToTheRelay()
    {
        Assert.True(Assert.Single(JoinTarget.Parse(Format2()).Value.Destinations).ViaRelay);
    }

    [Fact]
    public void Format1_KeepsTheOrderOfBefore_PublicThenLocal_AllDirect()
    {
        var text = new InviteCode(IPAddress.Parse("198.51.100.4"), IPAddress.Parse("192.168.1.20"), 27450).Encode();

        var target = JoinTarget.Parse(text, Addresses("192.168.1.77"));

        Assert.Equal(
            [JoinDestination.Direct(new IPEndPoint(IPAddress.Parse("198.51.100.4"), 27450)), JoinDestination.Direct(new IPEndPoint(IPAddress.Parse("192.168.1.20"), 27450))],
            target.Value.Destinations);
    }

    [Fact]
    public void AnAddressWrittenByHand_IsOneDirectDestination_WhateverTheLocalAddresses()
    {
        var target = JoinTarget.Parse("192.168.1.20:27460", Addresses("192.168.1.77"));

        Assert.Equal(JoinDestination.Direct(new IPEndPoint(IPAddress.Parse("192.168.1.20"), 27460)), Assert.Single(target.Value.Destinations));
        Assert.False(target.Value.FromInvite);
    }

    [Fact]
    public void AnInvalidCode_DoesNotRepeatTheTextInTheError()
    {
        var damaged = Format2()[..^2];

        var target = JoinTarget.Parse(damaged);

        var error = Assert.Single(target.Errors);
        Assert.Equal(JoinTarget.InvalidInviteCode, error.Code);
        Assert.DoesNotContain(damaged[4..], error.Detail, StringComparison.Ordinal);
    }

    [Fact]
    public void TheTextOfADestination_DoesNotCarryTheSecret()
    {
        var destination = new JoinDestination(Relay, Ticket, false);

        Assert.DoesNotContain(Ticket.MatchSecret.ToString(System.Globalization.CultureInfo.InvariantCulture), destination.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain("A5A5", destination.ToString(), StringComparison.OrdinalIgnoreCase);
    }
}
