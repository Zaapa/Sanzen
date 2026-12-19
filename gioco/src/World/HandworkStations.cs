using System;
using Godot;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Levels;

namespace Sanzen.World;

/// <summary>
/// Dove stanno le postazioni del lavoro a mano nel luogo (SNZ-276, SNZ-334): i pezzi d'arredo della Fucina (il mantice, l'incudine, la vasca,
/// la mola, il banco) vicini al marcatore della struttura, come li ha messi il piano del luogo (<see cref="LevelPlan.Pieces"/>). Chi lavora si
/// mette dal lato da cui il pezzo si lavora, che è un punto nella misura del pezzo (il suo davanti, girato col pezzo e con l'edificio), e guarda
/// un altro punto del pezzo. Quali pezzi fanno ogni postazione, e i due punti di ogni pezzo, li dice chi lo chiede (dalla scena del lavoro a
/// mano), non il codice.
/// </summary>
public static class HandworkStations
{
    /// <summary>
    /// Il marcatore della struttura <paramref name="structure"/> più vicino a <paramref name="near"/>, nel mondo, sul pavimento; <c>null</c> se il
    /// luogo non ce l'ha.
    /// </summary>
    public static Vector3? StructureAt(LevelPlace level, StructureId structure, Vector3 near)
    {
        ArgumentNullException.ThrowIfNull(level);
        Vector3? best = null;
        foreach (var marker in level.Plan.Markers)
        {
            if (marker.Kind != LevelMarkerKind.Structure || marker.Id != structure.Value)
            {
                continue;
            }

            var at = level.ToGlobal(new Vector3(marker.X + 0.5f, marker.Layer - 1f, marker.Z + 0.5f));
            if (best is not { } chosen || at.DistanceSquaredTo(near) < chosen.DistanceSquaredTo(near))
            {
                best = at;
            }
        }

        return best;
    }

    /// <summary>
    /// Il pezzo di una postazione: fra i nomi di <paramref name="pieces"/> (separati da virgole, in ordine di preferenza) il primo che ha una
    /// copia entro <paramref name="reach"/> metri da <paramref name="structure"/>, e di quel nome la copia più vicina; <c>null</c> se non ce n'è.
    /// </summary>
    public static PlacedPiece? Piece(LevelPlace level, Vector3 structure, string pieces, float reach)
    {
        ArgumentNullException.ThrowIfNull(level);
        ArgumentNullException.ThrowIfNull(pieces);
        foreach (var name in pieces.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            PlacedPiece? best = null;
            var bestDistance = reach * reach;
            foreach (var piece in level.Plan.Pieces)
            {
                if (piece.Piece.Id.Value != name)
                {
                    continue;
                }

                var distance = Flat(level.ToGlobal(new Vector3(piece.X, piece.Y, piece.Z)) - structure).LengthSquared();
                if (distance <= bestDistance)
                {
                    (best, bestDistance) = (piece, distance);
                }
            }

            if (best is not null)
            {
                return best;
            }
        }

        return null;
    }

    /// <summary>
    /// Il giro di un pezzo tondo (<c>frontless</c>): quello dell'edificio in cui sta, cioè il suo giro al quarto più vicino (SNZ-377: nel luogo
    /// del campo il giro di un pezzo comprende quello dell'edificio, e il pezzo tondo è girato per gioco di meno di 45°). Prima era il giro del
    /// luogo, e in un edificio girato di 90° chi lavora al calderone finiva di lato, dentro il pezzo accanto.
    /// </summary>
    public static Basis RoundBasis(PlacedPiece piece)
    {
        return new Basis(Vector3.Up, Mathf.DegToRad(90f * Mathf.Round(piece.Degrees / 90f))).Scaled(Vector3.One * piece.Scale);
    }

    /// <summary>
    /// Dove mettersi e dove guardare (lo yaw, come quello del corpo) per lavorare al pezzo <paramref name="piece"/>: in piedi sul pavimento del
    /// pezzo al punto <paramref name="stand"/> e rivolti al punto <paramref name="target"/>, tutti e due nella misura del pezzo (in metri, prima
    /// del suo giro), quindi dallo stesso lato del pezzo qualunque sia il giro suo e quello dell'edificio. Un pezzo tondo, che non ha un davanti
    /// (<paramref name="frontless"/>: il mortaio, il calderone, SNZ-284), è girato solo per gioco: i due punti girano con l'edificio, non con lui.
    /// </summary>
    public static (Vector3 At, float Yaw) Station(LevelPlace level, PlacedPiece piece, Vector3 stand, Vector3 target, bool frontless = false)
    {
        ArgumentNullException.ThrowIfNull(level);
        var own = LevelPlace.TransformOf(piece);
        var placed = level.GlobalTransform * (frontless ? new Transform3D(RoundBasis(piece), own.Origin) : own);
        var at = placed * new Vector3(stand.X, 0f, stand.Z);
        var facing = Flat(placed * target - at);
        if (facing.LengthSquared() < 0.0001f)
        {
            facing = Flat(placed.Basis * Vector3.Forward);
        }

        return (at, Mathf.Atan2(-facing.X, -facing.Z));
    }

    /// <summary>
    /// La strada a piedi da <paramref name="from"/> a <paramref name="to"/> (nel mondo) nel luogo <paramref name="level"/>, attorno a ciò che
    /// ferma (<see cref="WalkPath"/>, SNZ-334): i punti in cui gira, coi due estremi. Con le celle di lato 0 (o meno), la retta.
    /// </summary>
    public static Vector3[] Path(LevelPlace level, Vector3 from, Vector3 to, WalkPathSize size)
    {
        ArgumentNullException.ThrowIfNull(level);
        if (size.Cell <= 0f)
        {
            return [from, to];
        }

        var (start, end) = (level.ToLocal(from), level.ToLocal(to));
        var points = WalkPath.Find(level.Plan.Boxes, start.Y, new System.Numerics.Vector2(start.X, start.Z), new System.Numerics.Vector2(end.X, end.Z), size);
        var path = new Vector3[points.Count];
        for (var index = 0; index < points.Count; index++)
        {
            path[index] = level.ToGlobal(new Vector3(points[index].X, index == points.Count - 1 ? end.Y : start.Y, points[index].Y));
        }

        (path[0], path[^1]) = (from, to);
        return path;
    }

    private static Vector3 Flat(Vector3 way) => new(way.X, 0f, way.Z);
}
