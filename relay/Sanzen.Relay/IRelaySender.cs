using System.Net;

namespace Sanzen.Relay;

/// <summary>Manda un datagramma dalla porta locale data del relay (il socket vero, o quello finto delle prove).</summary>
public interface IRelaySender
{
    void Send(int localPort, IPEndPoint to, ReadOnlySpan<byte> data);
}
