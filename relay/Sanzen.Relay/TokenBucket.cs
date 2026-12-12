namespace Sanzen.Relay;

/// <summary>
/// Un secchio di gettoni sull'orologio monotono di <see cref="TimeProvider"/>: si riempie di
/// <c>ratePerSecond</c> al secondo fino a <c>capacity</c>; una richiesta passa se ne trova abbastanza.
/// </summary>
internal sealed class TokenBucket(double ratePerSecond, double capacity, long nowTimestamp, long timestampFrequency)
{
    private readonly double _capacity = capacity;
    private double _tokens = capacity;
    private long _last = nowTimestamp;

    public bool TryTake(double amount, long now)
    {
        Refill(now);
        if (_tokens < amount)
        {
            return false;
        }

        _tokens -= amount;
        return true;
    }

    /// <summary>Se il secchio è pieno (nessun uso recente): l'indirizzo si può dimenticare.</summary>
    public bool IsFull(long now)
    {
        Refill(now);
        return _tokens >= _capacity;
    }

    private void Refill(long now)
    {
        if (now <= _last)
        {
            return;
        }

        _tokens = Math.Min(_capacity, _tokens + ((now - _last) * ratePerSecond / timestampFrequency));
        _last = now;
    }
}
