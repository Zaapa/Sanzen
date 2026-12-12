using System.Net;

namespace Sanzen.Relay.Tests.Support;

internal sealed record SentDatagram(int FromPort, IPEndPoint To, byte[] Data);
