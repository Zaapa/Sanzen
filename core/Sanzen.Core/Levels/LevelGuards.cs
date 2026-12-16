namespace Sanzen.Core.Levels;

/// <summary>
/// Dove saltando non si sale (SNZ-118, ARCHITETTURA §7.5): sopra ogni cosa che ferma chi cammina ed è più alta di
/// <see cref="LevelMeasures.Climb"/> c'è una scatola che non si vede, e ferma solo il personaggio. Se no da una cassa si arriverebbe su un
/// muro, e da lì sui tetti e fuori dal luogo. Anche sopra ciò che ferma solo chi cammina, a ogni altezza: le ringhiere, i parapetti e i bordi.
/// Restano libere le cose basse (casse, tavoli, letti), le scale e i soppalchi e i terrapieni a cui portano.
/// </summary>
public static class LevelGuards
{
    // Oltre la cosa più alta del luogo, di quanto salgono ancora: sopra non ci si arriva nemmeno saltando di lì.
    private const float Above = 4f;

    private const float Tolerance = 0.05f;

    // Sotto un soppalco ci si cammina: è più in alto di così dal pavimento.
    private const float Clearance = 2f;

    // Un passo oltre la cima di una scala.
    private const float Step = 0.25f;

    public static IReadOnlyList<LevelBox> Of(IReadOnlyList<LevelBox> boxes, IReadOnlyList<LevelRamp> ramps, LevelMeasures measures)
    {
        if (boxes.Count == 0)
        {
            return [];
        }

        var sky = boxes.Max(box => box.Y1) + Above;
        var near = new Neighbours(boxes);
        var decks = Decks(boxes, ramps, near);
        var guards = new List<LevelBox>();
        foreach (var box in boxes)
        {
            if (box.Walk && !decks.Contains(box) && (!box.Camera || box.Y1 - FloorUnder(box, near, decks) > measures.Climb))
            {
                guards.AddRange(Over(box, near, sky));
            }
        }

        return guards;
    }

    // I soppalchi: ciò che sta in alto e tocca la cima di una scala, e ciò che gli sta accanto, spesso uguale e alla stessa quota.
    private static HashSet<LevelBox> Decks(IReadOnlyList<LevelBox> boxes, IReadOnlyList<LevelRamp> ramps, Neighbours near)
    {
        var decks = new HashSet<LevelBox>();
        var waiting = new Queue<LevelBox>(boxes.Where(box => box.Walk && ramps.Any(ramp =>
            MathF.Abs(box.Y1 - ramp.Y1) < Tolerance && box.Y0 > ramp.Y0 + Clearance && Touch(box, ramp.X0, ramp.Z0, ramp.X1, ramp.Z1))));
        while (waiting.TryDequeue(out var deck))
        {
            if (!decks.Add(deck))
            {
                continue;
            }

            foreach (var other in near.Of(deck).Where(other => other.Walk && MathF.Abs(other.Y1 - deck.Y1) < Tolerance && MathF.Abs(other.Y0 - deck.Y0) < Tolerance && Touch(other, deck.X0, deck.Z0, deck.X1, deck.Z1)))
            {
                waiting.Enqueue(other);
            }
        }

        // I terrapieni (SNZ-143): il pieno su cui si arriva dalla cima di una scala, e ciò che gli sta accanto alla stessa quota. Sono
        // fatti di celle, quindi di scatole di basi diverse: conta solo la cima.
        var terraces = new Queue<LevelBox>(boxes.Where(box => box.Walk && box.Camera && !decks.Contains(box) && ramps.Any(ramp =>
            MathF.Abs(box.Y1 - ramp.Y1) < Tolerance && Beyond(ramp) is var (x, z) && x > box.X0 && x < box.X1 && z > box.Z0 && z < box.Z1)));
        while (terraces.TryDequeue(out var terrace))
        {
            if (!decks.Add(terrace))
            {
                continue;
            }

            foreach (var other in near.Of(terrace).Where(other => other.Walk && other.Camera && MathF.Abs(other.Y1 - terrace.Y1) < Tolerance && Touch(other, terrace.X0, terrace.Z0, terrace.X1, terrace.Z1)))
            {
                terraces.Enqueue(other);
            }
        }

        return decks;
    }

    // Dove si mette il piede uscendo in cima da una scala: un passo oltre il suo lato alto, nel mezzo.
    private static (float X, float Z) Beyond(LevelRamp ramp) => ramp.Up switch
    {
        LevelSide.North => ((ramp.X0 + ramp.X1) / 2f, ramp.Z0 - Step),
        LevelSide.South => ((ramp.X0 + ramp.X1) / 2f, ramp.Z1 + Step),
        LevelSide.West => (ramp.X0 - Step, (ramp.Z0 + ramp.Z1) / 2f),
        _ => (ramp.X1 + Step, (ramp.Z0 + ramp.Z1) / 2f),
    };

    private static bool Touch(LevelBox box, float x0, float z0, float x1, float z1) =>
        box.X0 < x1 + Tolerance && box.X1 > x0 - Tolerance && box.Z0 < z1 + Tolerance && box.Z1 > z0 - Tolerance;

    // Il pavimento da cui si guarda una cosa: il più alto sotto la sua base, anche un soppalco. Una cassa sull'altra si conta da terra.
    private static float FloorUnder(LevelBox box, Neighbours near, HashSet<LevelBox> decks)
    {
        var floor = 0f;
        foreach (var other in near.Of(box))
        {
            if ((!other.Walk || decks.Contains(other)) && other.Y1 <= box.Y0 + Tolerance && Overlap(box, other))
            {
                floor = MathF.Max(floor, other.Y1);
            }
        }

        return floor;
    }

    private static bool Overlap(LevelBox a, LevelBox b) => a.X0 < b.X1 && a.X1 > b.X0 && a.Z0 < b.Z1 && a.Z1 > b.Z0;

    // Fin dove sopra c'è altro: la pianta si taglia ai bordi di ciò che le sta sopra, e ogni parte sale fin lì.
    private static IEnumerable<LevelBox> Over(LevelBox box, Neighbours near, float sky)
    {
        var above = near.Of(box).Where(other => other.Y1 > box.Y1 + Tolerance && other != box && Overlap(box, other)).ToList();
        var xs = Cuts(box.X0, box.X1, above.SelectMany(other => new[] { other.X0, other.X1 }));
        var zs = Cuts(box.Z0, box.Z1, above.SelectMany(other => new[] { other.Z0, other.Z1 }));
        for (var z = 0; z + 1 < zs.Count; z++)
        {
            LevelBox? open = null;
            for (var x = 0; x + 1 < xs.Count; x++)
            {
                var (midX, midZ) = ((xs[x] + xs[x + 1]) / 2f, (zs[z] + zs[z + 1]) / 2f);
                var top = sky;
                foreach (var other in above)
                {
                    if (midX > other.X0 && midX < other.X1 && midZ > other.Z0 && midZ < other.Z1)
                    {
                        top = MathF.Min(top, MathF.Max(box.Y1, other.Y0));
                    }
                }

                var part = new LevelBox(xs[x], box.Y1, zs[z], xs[x + 1], top, zs[z + 1], true, false, false, true);
                if (open is { } last && MathF.Abs(last.Y1 - top) < Tolerance)
                {
                    open = last with { X1 = part.X1 };
                    continue;
                }

                if (open is { } done && done.Y1 > done.Y0 + Tolerance)
                {
                    yield return done;
                }

                open = part;
            }

            if (open is { } end && end.Y1 > end.Y0 + Tolerance)
            {
                yield return end;
            }
        }
    }

    private static List<float> Cuts(float from, float to, IEnumerable<float> at) =>
        [from, .. at.Where(cut => cut > from + Tolerance && cut < to - Tolerance).Distinct().Order(), to];

    /// <summary>Le scatole che stanno nelle stesse celle, in pianta: in un luogo grande sono migliaia.</summary>
    private sealed class Neighbours
    {
        private const float Side = 8f;

        private readonly Dictionary<(int X, int Z), List<LevelBox>> _cells = [];

        public Neighbours(IEnumerable<LevelBox> boxes)
        {
            foreach (var box in boxes)
            {
                foreach (var cell in Cells(box))
                {
                    if (!_cells.TryGetValue(cell, out var here))
                    {
                        _cells.Add(cell, here = []);
                    }

                    here.Add(box);
                }
            }
        }

        public IEnumerable<LevelBox> Of(LevelBox box) => Cells(box).SelectMany(cell => _cells[cell]).Distinct();

        private static IEnumerable<(int X, int Z)> Cells(LevelBox box)
        {
            for (var x = (int)MathF.Floor((box.X0 - Tolerance) / Side); x <= (int)MathF.Floor((box.X1 + Tolerance) / Side); x++)
            {
                for (var z = (int)MathF.Floor((box.Z0 - Tolerance) / Side); z <= (int)MathF.Floor((box.Z1 + Tolerance) / Side); z++)
                {
                    yield return (x, z);
                }
            }
        }
    }
}
