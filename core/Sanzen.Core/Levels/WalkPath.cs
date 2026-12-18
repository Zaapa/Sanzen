using System.Numerics;

namespace Sanzen.Core.Levels;

/// <summary>
/// La strada a piedi fra due punti di un luogo, attorno a ciò che ferma (SNZ-334: il lavoro a mano va da una postazione all'altra della Fucina
/// senza attraversare la forgia, l'incudine o un muro). Una griglia di celle quadrate sul pavimento, nei dintorni dei due punti: è chiusa la
/// cella il cui mezzo sta a meno del raggio del corpo da una scatola che ferma il cammino e che arriva fra il pavimento e la testa. Sulla
/// griglia si cerca la strada più corta (A*, otto vicini, senza tagliare gli spigoli), poi la si tende: da un punto si salta all'ultimo che si
/// vede senza toccare celle chiuse. Tutto dipende solo dalle scatole e dai due punti, a ogni pari in ordine fisso: ogni PC trova la stessa
/// strada. Se non c'è strada, la retta.
/// </summary>
public static class WalkPath
{
    private const float Diagonal = 1.41421356f;

    /// <summary>
    /// La strada da <paramref name="from"/> a <paramref name="to"/> (X e Z del luogo) sul pavimento a quota <paramref name="floor"/>, fra le scatole
    /// <paramref name="boxes"/>: i punti in cui gira, coi due estremi.
    /// </summary>
    public static IReadOnlyList<Vector2> Find(IReadOnlyList<LevelBox> boxes, float floor, Vector2 from, Vector2 to, WalkPathSize size)
    {
        ArgumentNullException.ThrowIfNull(boxes);
        var stopping = boxes.Where(box => box.Walk && box.Y1 > floor + 0.1f && box.Y0 < floor + size.Height).ToArray();
        var grid = new Grid(stopping, from, to, size);
        if (grid.IsClear(from, to))
        {
            return [from, to];
        }

        var start = grid.Nearest(grid.CellOf(from));
        var goal = grid.Nearest(grid.CellOf(to));
        if (start < 0 || goal < 0 || grid.Search(start, goal) is not { } cells)
        {
            return [from, to];
        }

        var points = new List<Vector2> { from };
        points.AddRange(cells.Select(grid.Middle));
        points.Add(to);
        return Tighten(grid, points);
    }

    // Da ogni punto si salta all'ultimo che si vede senza celle chiuse in mezzo; il primo e l'ultimo tratto (dal punto alla sua cella
    // libera) restano com'erano.
    private static List<Vector2> Tighten(Grid grid, List<Vector2> points)
    {
        var tight = new List<Vector2> { points[0] };
        var at = 0;
        while (at < points.Count - 1)
        {
            var next = at + 1;
            for (var far = points.Count - 1; far > at + 1; far--)
            {
                if (grid.IsClear(points[at], points[far]))
                {
                    next = far;
                    break;
                }
            }

            tight.Add(points[next]);
            at = next;
        }

        return tight;
    }

    private sealed class Grid
    {
        private readonly LevelBox[] _boxes;
        private readonly WalkPathSize _size;
        private readonly float _x0;
        private readonly float _z0;
        private readonly int _width;
        private readonly int _depth;
        private readonly bool[] _closed;

        public Grid(LevelBox[] boxes, Vector2 from, Vector2 to, WalkPathSize size)
        {
            (_boxes, _size) = (boxes, size);
            _x0 = MathF.Floor((MathF.Min(from.X, to.X) - size.Margin) / size.Cell) * size.Cell;
            _z0 = MathF.Floor((MathF.Min(from.Y, to.Y) - size.Margin) / size.Cell) * size.Cell;
            _width = (int)MathF.Ceiling((MathF.Max(from.X, to.X) + size.Margin - _x0) / size.Cell);
            _depth = (int)MathF.Ceiling((MathF.Max(from.Y, to.Y) + size.Margin - _z0) / size.Cell);
            _closed = new bool[_width * _depth];
            for (var cell = 0; cell < _closed.Length; cell++)
            {
                _closed[cell] = Stops(Middle(cell));
            }
        }

        public Vector2 Middle(int cell) => new(_x0 + ((cell % _width) + 0.5f) * _size.Cell, _z0 + ((cell / _width) + 0.5f) * _size.Cell);

        public int CellOf(Vector2 point) =>
            (Math.Clamp((int)MathF.Floor((point.Y - _z0) / _size.Cell), 0, _depth - 1) * _width) + Math.Clamp((int)MathF.Floor((point.X - _x0) / _size.Cell), 0, _width - 1);

        // La cella libera più vicina a quella data (lei stessa, se è libera), a cerchi sempre più larghi; -1 se non ce n'è.
        public int Nearest(int cell)
        {
            if (!_closed[cell])
            {
                return cell;
            }

            var (cx, cz) = (cell % _width, cell / _width);
            for (var ring = 1; ring < Math.Max(_width, _depth); ring++)
            {
                var (best, bestDistance) = (-1, int.MaxValue);
                for (var dz = -ring; dz <= ring; dz++)
                {
                    for (var dx = -ring; dx <= ring; dx++)
                    {
                        var (x, z) = (cx + dx, cz + dz);
                        if (Math.Max(Math.Abs(dx), Math.Abs(dz)) != ring || x < 0 || z < 0 || x >= _width || z >= _depth || _closed[(z * _width) + x])
                        {
                            continue;
                        }

                        var distance = (dx * dx) + (dz * dz);
                        if (distance < bestDistance)
                        {
                            (best, bestDistance) = ((z * _width) + x, distance);
                        }
                    }
                }

                if (best >= 0)
                {
                    return best;
                }
            }

            return -1;
        }

        // Il tratto non tocca celle chiuse: lo si guarda ogni mezza cella, estremi esclusi (stanno nelle celle da cui si parte e a cui si arriva).
        public bool IsClear(Vector2 from, Vector2 to)
        {
            var steps = Math.Max(1, (int)MathF.Ceiling(Vector2.Distance(from, to) / (_size.Cell / 2f)));
            for (var step = 1; step < steps; step++)
            {
                if (Stops(Vector2.Lerp(from, to, step / (float)steps)))
                {
                    return false;
                }
            }

            return true;
        }

        public List<int>? Search(int start, int goal)
        {
            var cost = new float[_closed.Length];
            Array.Fill(cost, float.MaxValue);
            var came = new int[_closed.Length];
            var done = new bool[_closed.Length];
            var open = new PriorityQueue<int, (float F, float H, int Cell)>();
            cost[start] = 0f;
            open.Enqueue(start, (Guess(start, goal), Guess(start, goal), start));
            while (open.TryDequeue(out var cell, out _))
            {
                if (done[cell])
                {
                    continue;
                }

                if (cell == goal)
                {
                    var path = new List<int>();
                    for (var at = goal; at != start; at = came[at])
                    {
                        path.Add(at);
                    }

                    path.Add(start);
                    path.Reverse();
                    return path;
                }

                done[cell] = true;
                var (x, z) = (cell % _width, cell / _width);
                for (var dz = -1; dz <= 1; dz++)
                {
                    for (var dx = -1; dx <= 1; dx++)
                    {
                        var (nx, nz) = (x + dx, z + dz);
                        if ((dx == 0 && dz == 0) || nx < 0 || nz < 0 || nx >= _width || nz >= _depth)
                        {
                            continue;
                        }

                        var next = (nz * _width) + nx;
                        // In diagonale solo se le due celle accanto sono libere: niente spigoli tagliati.
                        if (_closed[next] || done[next] || (dx != 0 && dz != 0 && (_closed[(z * _width) + nx] || _closed[(nz * _width) + x])))
                        {
                            continue;
                        }

                        var step = cost[cell] + (dx != 0 && dz != 0 ? Diagonal : 1f);
                        if (step < cost[next])
                        {
                            (cost[next], came[next]) = (step, cell);
                            var guess = Guess(next, goal);
                            open.Enqueue(next, (step + guess, guess, next));
                        }
                    }
                }
            }

            return null;
        }

        private float Guess(int cell, int goal)
        {
            var (dx, dz) = (Math.Abs((cell % _width) - (goal % _width)), Math.Abs((cell / _width) - (goal / _width)));
            return Math.Max(dx, dz) + ((Diagonal - 1f) * Math.Min(dx, dz));
        }

        private bool Stops(Vector2 point)
        {
            foreach (var box in _boxes)
            {
                var (x, z) = (Math.Clamp(point.X, box.X0, box.X1), Math.Clamp(point.Y, box.Z0, box.Z1));
                if (((point.X - x) * (point.X - x)) + ((point.Y - z) * (point.Y - z)) < _size.Radius * _size.Radius)
                {
                    return true;
                }
            }

            return false;
        }
    }
}

/// <summary>Le misure della strada: il lato di una cella, il raggio e l'altezza del corpo, e quanto attorno ai due punti si cerca (metri).</summary>
public readonly record struct WalkPathSize(float Cell, float Radius, float Height, float Margin);
