namespace Sanzen.Relay.Tests.Support;

/// <summary>Il log finto: tiene le righe (e le si può copiare anche da più thread).</summary>
internal sealed class ListLog : IRelayLog
{
    private readonly Lock _lock = new();
    private readonly List<string> _lines = [];

    public IReadOnlyList<string> Lines
    {
        get
        {
            lock (_lock)
            {
                return [.. _lines];
            }
        }
    }

    public void Write(string line)
    {
        lock (_lock)
        {
            _lines.Add(line);
        }
    }
}
