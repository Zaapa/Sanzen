using System.Net;

namespace Sanzen.Relay;

/// <summary>
/// I limiti per indirizzo IP di RELAY.md §5.1: richieste di controllo al secondo, e il blocco dopo troppe
/// credenziali sbagliate (segreto, chiave, gettone) in una finestra. Gli indirizzi ricordati sono al più
/// <see cref="MaxTracked"/>: oltre, finché il passo periodico non pota, un indirizzo nuovo è trattato come
/// oltre il limite (meglio un rifiuto
/// in più che la memoria del relay a disposizione di chi manda pacchetti con mittenti finti).
/// </summary>
internal sealed class AddressGuard(RelayLimits limits, TimeProvider time)
{
    public const int MaxTracked = 4096;

    private readonly Dictionary<IPAddress, Entry> _entries = [];

    public bool IsBlocked(IPAddress address, long now) =>
        _entries.TryGetValue(address, out var entry) && entry.BlockedUntil > now;

    /// <summary>Una richiesta di controllo: vero se sta nel limite al secondo.</summary>
    public bool TryRequest(IPAddress address, long now) =>
        Get(address, now) is { } entry && entry.Requests.TryTake(1, now);

    /// <summary>Una credenziale sbagliata: vero se con questa l'indirizzo è appena stato bloccato.</summary>
    public bool Fail(IPAddress address, long now)
    {
        if (Get(address, now) is not { } entry)
        {
            return false;
        }

        var window = limits.FailureWindowSeconds * time.TimestampFrequency;
        while (entry.Failures.Count > 0 && now - entry.Failures.Peek() >= window)
        {
            entry.Failures.Dequeue();
        }

        entry.Failures.Enqueue(now);
        if (entry.Failures.Count < limits.FailuresBeforeBlock || entry.BlockedUntil > now)
        {
            return false;
        }

        entry.Failures.Clear();
        entry.BlockedUntil = now + (limits.BlockMinutes * 60 * time.TimestampFrequency);
        return true;
    }

    /// <summary>Dimentica gli indirizzi senza blocco, senza errori recenti e senza richieste recenti.</summary>
    public void Prune(long now)
    {
        var window = limits.FailureWindowSeconds * time.TimestampFrequency;
        foreach (var (address, entry) in _entries.ToList())
        {
            var failing = entry.Failures.Count > 0 && now - entry.Failures.Last() < window;
            if (entry.BlockedUntil <= now && !failing && entry.Requests.IsFull(now))
            {
                _entries.Remove(address);
            }
        }
    }

    private Entry? Get(IPAddress address, long now)
    {
        if (_entries.TryGetValue(address, out var entry))
        {
            return entry;
        }

        if (_entries.Count >= MaxTracked)
        {
            // Nessuna potatura qui: scorrerebbe tutta la tabella a ogni mittente nuovo, sotto il lucchetto
            // dell'inoltro. Pota solo il passo periodico (Tick, ogni 250 ms).
            return null;
        }

        entry = new Entry(new TokenBucket(limits.RequestsPerSecond, limits.RequestsPerSecond, now, time.TimestampFrequency));
        _entries[address] = entry;
        return entry;
    }

    private sealed class Entry(TokenBucket requests)
    {
        public TokenBucket Requests { get; } = requests;

        public Queue<long> Failures { get; } = new();

        public long BlockedUntil { get; set; }
    }
}
