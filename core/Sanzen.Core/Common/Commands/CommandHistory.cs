namespace Sanzen.Core.Common.Commands;

/// <summary>I comandi scritti prima (SNZ-213), che la freccia su richiama dal più recente e la freccia giù riporta avanti.</summary>
public sealed class CommandHistory
{
    /// <summary>Quanti comandi si ricordano.</summary>
    public const int Capacity = 50;

    private readonly List<string> _lines = [];

    // Il comando richiamato; _lines.Count se nessuno, e allora si mostra la riga che si stava scrivendo.
    private int _at;
    private string _draft = string.Empty;

    /// <summary>I comandi ricordati, dal più vecchio.</summary>
    public IReadOnlyList<string> Lines => _lines;

    /// <summary>Un comando eseguito: si ricorda, se non è vuoto né uguale all'ultimo, e il richiamo ricomincia dal fondo.</summary>
    public void Add(string line)
    {
        ArgumentNullException.ThrowIfNull(line);
        var trimmed = line.Trim();
        if (trimmed.Length > 0 && (_lines.Count == 0 || _lines[^1] != trimmed))
        {
            _lines.Add(trimmed);
            if (_lines.Count > Capacity)
            {
                _lines.RemoveAt(0);
            }
        }

        (_at, _draft) = (_lines.Count, string.Empty);
    }

    /// <summary>Freccia su: il comando prima di quello richiamato; <paramref name="draft"/> è la riga che si stava scrivendo.</summary>
    public string Previous(string draft)
    {
        ArgumentNullException.ThrowIfNull(draft);
        if (_at >= _lines.Count)
        {
            (_at, _draft) = (_lines.Count, draft);
        }

        if (_at == 0)
        {
            return _lines.Count == 0 ? draft : _lines[0];
        }

        return _lines[--_at];
    }

    /// <summary>Freccia giù: il comando dopo quello richiamato, e in fondo la riga che si stava scrivendo.</summary>
    public string Next()
    {
        if (_at < _lines.Count)
        {
            _at++;
        }

        return _at < _lines.Count ? _lines[_at] : _draft;
    }
}
