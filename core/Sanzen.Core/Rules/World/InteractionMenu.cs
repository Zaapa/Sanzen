using System.Numerics;

namespace Sanzen.Core.Rules.World;

/// <summary>
/// L'elenco delle interazioni a portata (SNZ-217, ARCHITETTURA §7.3): le righe vanno dalla più vicina al centro dello schermo, con la
/// stessa regola di <see cref="InteractionChoice"/>, e la scelta di partenza è la prima. La rotellina, o la croce, sposta la scelta
/// (<see cref="Scroll"/>), che gira dalla fine al principio e resta sulla stessa cosa finché è a portata, anche se la camera gira; quando
/// esce di portata, o resta una cosa sola, la scelta torna a seguire il centro dello schermo. Se ne vedono al più
/// <see cref="VisibleRows"/> righe, da <see cref="Top"/>, e la scelta è sempre fra loro. L'invito lo chiede a ogni fotogramma: dopo il
/// primo non alloca.
/// </summary>
/// <typeparam name="T">Ciò che le righe nominano: la stessa cosa è lo stesso riferimento da un fotogramma all'altro.</typeparam>
public sealed class InteractionMenu<T>
    where T : class
{
    private readonly List<int> _order = [];
    private readonly List<T> _items = [];
    private readonly List<float> _cosines = [];
    private readonly List<float> _distances = [];

    // La cosa scelta con la rotellina, finché è a portata; null se la scelta segue il centro dello schermo.
    private T? _picked;
    private int _selected;

    /// <param name="visibleRows">Quante righe si vedono al più: almeno una.</param>
    public InteractionMenu(int visibleRows)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(visibleRows, 1);
        VisibleRows = visibleRows;
    }

    /// <summary>Quante righe si vedono al più.</summary>
    public int VisibleRows { get; }

    /// <summary>Quante interazioni sono a portata, cioè le righe.</summary>
    public int Count => _order.Count;

    /// <summary>La riga scelta, o <c>null</c> senza righe.</summary>
    public int? Selected => Count == 0 ? null : _selected;

    /// <summary>L'indice, nei posti dell'ultimo <see cref="Update"/>, della riga scelta; o <c>null</c>.</summary>
    public int? SelectedIndex => Count == 0 ? null : _order[_selected];

    /// <summary>Ciò che la riga scelta nomina, o <c>null</c>.</summary>
    public T? SelectedItem => Count == 0 ? null : _items[_selected];

    /// <summary>La prima riga che si vede.</summary>
    public int Top { get; private set; }

    /// <summary>Quante righe si vedono, da <see cref="Top"/>.</summary>
    public int Shown => Math.Min(Count - Top, VisibleRows);

    /// <summary>L'indice, nei posti dell'ultimo <see cref="Update"/>, della riga <paramref name="row"/>.</summary>
    public int IndexAt(int row) => _order[row];

    /// <summary>Ciò che nomina la riga <paramref name="row"/>.</summary>
    public T ItemAt(int row) => _items[row];

    /// <summary>
    /// Rifà le righe da dove sono adesso il personaggio e la camera: <paramref name="spots"/>, <paramref name="reaches"/> e
    /// <paramref name="items"/> sono i posti, ognuno con la sua portata e ciò che nomina, nello stesso ordine.
    /// </summary>
    /// <param name="body">Il centro del corpo del personaggio.</param>
    /// <param name="eye">Dove sta la camera.</param>
    /// <param name="look">Dove guarda la camera: una direzione, non nulla.</param>
    public void Update(Vector3 body, Vector3 eye, Vector3 look, IReadOnlyList<Vector3> spots, IReadOnlyList<float> reaches, IReadOnlyList<T> items)
    {
        ArgumentNullException.ThrowIfNull(spots);
        ArgumentNullException.ThrowIfNull(reaches);
        ArgumentNullException.ThrowIfNull(items);
        if (reaches.Count != spots.Count || items.Count != spots.Count)
        {
            throw new ArgumentException("Una portata e una cosa per ogni posto.", nameof(spots));
        }

        var forward = InteractionChoice.Forward(look);
        _order.Clear();
        _items.Clear();
        _cosines.Clear();
        _distances.Clear();
        for (var index = 0; index < spots.Count; index++)
        {
            var (cosine, distance, inReach) = InteractionChoice.Measure(body, eye, forward, spots[index], reaches[index]);
            if (!inReach)
            {
                continue;
            }

            // Dopo quelle che valgono quanto lei: a pari angolo e distanza, la prima (come InteractionChoice.Pick).
            var row = _order.Count;
            while (row > 0 && (_cosines[row - 1] < cosine || (_cosines[row - 1] == cosine && _distances[row - 1] > distance)))
            {
                row--;
            }

            _order.Insert(row, index);
            _items.Insert(row, items[index]);
            _cosines.Insert(row, cosine);
            _distances.Insert(row, distance);
        }

        _selected = 0;
        if (Count < 2)
        {
            _picked = null;
        }
        else if (_picked is not null)
        {
            var row = _items.IndexOf(_picked);
            if (row < 0)
            {
                _picked = null;
            }
            else
            {
                _selected = row;
            }
        }

        Follow();
    }

    /// <summary>Sposta la scelta di <paramref name="steps"/> righe, girando agli estremi; falso, e niente cambia, con meno di due righe.</summary>
    public bool Scroll(int steps)
    {
        if (Count < 2)
        {
            return false;
        }

        _selected = (((_selected + steps) % Count) + Count) % Count;
        _picked = _items[_selected];
        Follow();
        return true;
    }

    // Le righe che si vedono tengono dentro la scelta.
    private void Follow()
    {
        if (_selected < Top)
        {
            Top = _selected;
        }
        else if (_selected >= Top + VisibleRows)
        {
            Top = _selected - VisibleRows + 1;
        }

        Top = Math.Clamp(Top, 0, Math.Max(0, Count - VisibleRows));
    }
}
