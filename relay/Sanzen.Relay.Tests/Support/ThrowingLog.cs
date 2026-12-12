namespace Sanzen.Relay.Tests.Support;

/// <summary>Un log che lancia una volta sulla prima riga che comincia così: un difetto finto dentro il motore.</summary>
internal sealed class ThrowingLog(string throwOn) : IRelayLog
{
    private readonly ListLog _inner = new();
    private int _thrown;

    public IReadOnlyList<string> Lines => _inner.Lines;

    public void Write(string line)
    {
        if (line.StartsWith(throwOn, StringComparison.Ordinal) && Interlocked.Exchange(ref _thrown, 1) == 0)
        {
            throw new InvalidOperationException("difetto finto");
        }

        _inner.Write(line);
    }
}
