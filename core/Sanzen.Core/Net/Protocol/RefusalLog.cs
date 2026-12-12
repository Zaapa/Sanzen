namespace Sanzen.Core.Net.Protocol;

/// <summary>
/// Che cosa scrivere nel registro dell'ospite quando rifiuta le richieste di un client (SNZ-92): al più una riga ogni
/// <see cref="IntervalMsec"/> per client, e quelle taciute si contano nella riga dopo, così una raffica non lo riempie.
/// </summary>
public sealed class RefusalLog
{
    /// <summary>Ogni quanto, al più, si scrive una riga per client.</summary>
    public const long IntervalMsec = 1000;

    private readonly Dictionary<int, (long At, int Silent, string Last)> _peers = [];

    /// <summary>Un rifiuto: la riga da scrivere adesso, o <c>null</c> se per questo client ce n'è già stata una da poco.</summary>
    public string? Add(int peer, string message, long now)
    {
        if (_peers.TryGetValue(peer, out var known) && now - known.At < IntervalMsec)
        {
            _peers[peer] = (known.At, known.Silent + 1, message);
            return null;
        }

        _peers[peer] = (now, 0, message);
        return known.Silent > 0 ? $"{message} (e altri {known.Silent} rifiuti)" : message;
    }

    /// <summary>Le righe rimaste indietro: i rifiuti taciuti di chi non ne ha avuti altri dopo.</summary>
    public IReadOnlyList<string> Due(long now)
    {
        if (_peers.Count == 0)
        {
            return [];
        }

        var lines = new List<string>();
        foreach (var (peer, (at, silent, last)) in _peers.Where(known => now - known.Value.At >= IntervalMsec).ToList())
        {
            if (silent > 0)
            {
                _peers[peer] = (now, 0, last);
                lines.Add($"{last} (altri {silent} rifiuti in {now - at} ms)");
            }
            else
            {
                _peers.Remove(peer);
            }
        }

        return lines;
    }
}
