namespace Sanzen.Core.Common;

/// <summary>
/// Una griglia di celle libere o occupate (SNZ-198): la forma dell'inventario a griglia, senza gli oggetti. Una cella è il suo indice in
/// ordine di lettura, riga per riga (<c>y × larghezza + x</c>), e un rettangolo si dice con la cella in alto a sinistra e la sua misura.
/// La usano le regole dell'inventario e la lettura del salvataggio, che rimette nella griglia le pile senza posto.
/// </summary>
public sealed class CellGrid
{
    private readonly bool[] _taken;

    /// <summary>Una griglia vuota di <paramref name="width"/> × <paramref name="height"/> celle, tutte e due maggiori di 0.</summary>
    public CellGrid(int width, int height)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(width, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(height, 1);
        Width = width;
        Height = height;
        _taken = new bool[width * height];
    }

    public int Width { get; }

    public int Height { get; }

    /// <summary>Quante celle ha la griglia.</summary>
    public int Count => _taken.Length;

    /// <summary>La cella della colonna <paramref name="x"/> e della riga <paramref name="y"/>.</summary>
    public int CellOf(int x, int y) => (y * Width) + x;

    /// <summary>La colonna e la riga della cella <paramref name="cell"/>.</summary>
    public (int X, int Y) PositionOf(int cell) => (cell % Width, cell / Width);

    /// <summary>Vero se il rettangolo che comincia in <paramref name="cell"/> sta tutto nella griglia, su celle libere.</summary>
    public bool IsFree(int cell, CellSize size)
    {
        if (cell < 0 || cell >= Count)
        {
            return false;
        }

        var (x, y) = PositionOf(cell);
        if (size.Width < 1 || size.Height < 1 || x + size.Width > Width || y + size.Height > Height)
        {
            return false;
        }

        foreach (var covered in Cells(cell, size))
        {
            if (_taken[covered])
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Occupa (o, con <paramref name="taken"/> falso, libera) il rettangolo che comincia in <paramref name="cell"/>, che deve stare nella griglia.</summary>
    public void Mark(int cell, CellSize size, bool taken = true)
    {
        foreach (var covered in Cells(cell, size))
        {
            _taken[covered] = taken;
        }
    }

    /// <summary>La prima cella, in ordine di lettura, da cui il rettangolo sta su celle libere; <c>null</c> se non entra da nessuna parte.</summary>
    public int? FirstFree(CellSize size)
    {
        for (var cell = 0; cell < Count; cell++)
        {
            if (IsFree(cell, size))
            {
                return cell;
            }
        }

        return null;
    }

    /// <summary>Le celle del rettangolo che comincia in <paramref name="cell"/>; un rettangolo che esce dalla griglia è un difetto.</summary>
    public IEnumerable<int> Cells(int cell, CellSize size)
    {
        var (x, y) = PositionOf(cell);
        if (cell < 0 || cell >= Count || size.Width < 1 || size.Height < 1 || x + size.Width > Width || y + size.Height > Height)
        {
            throw new ArgumentOutOfRangeException(nameof(cell), $"{size.Width}×{size.Height} dalla cella {cell} esce dalla griglia {Width}×{Height}");
        }

        for (var row = 0; row < size.Height; row++)
        {
            for (var column = 0; column < size.Width; column++)
            {
                yield return CellOf(x + column, y + row);
            }
        }
    }
}
