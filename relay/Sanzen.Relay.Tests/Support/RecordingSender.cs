using System.Net;

namespace Sanzen.Relay.Tests.Support;

/// <summary>Il mittente finto: ricorda ogni datagramma che il relay manda.</summary>
internal sealed class RecordingSender : IRelaySender
{
    public List<SentDatagram> Sent { get; } = [];

    public void Send(int localPort, IPEndPoint to, ReadOnlySpan<byte> data) => Sent.Add(new SentDatagram(localPort, to, data.ToArray()));
}
