using System.Globalization;

namespace Sanzen.Relay;

/// <summary>Il log su stdout (lo raccolgono Docker o journald, con la loro rotazione), con l'istante UTC.</summary>
public sealed class ConsoleRelayLog(TimeProvider time) : IRelayLog
{
    private readonly Lock _lock = new();

    public void Write(string line)
    {
        var stamp = time.GetUtcNow().ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
        lock (_lock)
        {
            Console.Out.WriteLine($"{stamp} sanzen-relay: {line}");
            Console.Out.Flush();
        }
    }
}
