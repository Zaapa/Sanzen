using System;
using Godot;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Levels;

namespace Sanzen.World;

/// <summary>
/// Dove stanno le postazioni del lavoro a mano nel luogo (SNZ-276): i pezzi d'arredo della Fucina (il mantice, l'incudine, la vasca, la mola, il
/// banco) più vicini al marcatore della struttura, come li ha messi il piano del luogo (<see cref="LevelPlan.Pieces"/>). Chi lavora si mette
/// davanti al pezzo, a una distanza data, dalla parte della struttura, e lo guarda. Quali pezzi fanno ogni postazione lo dice chi lo chiede
/// (dalla scena del lavoro a mano), non il codice.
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
    /// Dove mettersi e dove guardare (lo yaw, come quello del corpo) per lavorare al pezzo più vicino a <paramref name="structure"/> fra quelli
    /// nominati in <paramref name="pieces"/> (separati da virgole), a <paramref name="distance"/> metri dal pezzo e dalla parte di
    /// <paramref name="structure"/>; <c>null</c> se il luogo non ne ha nessuno entro <paramref name="reach"/> metri dalla struttura.
    /// </summary>
    public static (Vector3 At, float Yaw)? Station(LevelPlace level, Vector3 structure, string pieces, float distance, float reach)
    {
        ArgumentNullException.ThrowIfNull(level);
        ArgumentNullException.ThrowIfNull(pieces);
        var names = pieces.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        Vector3? best = null;
        foreach (var piece in level.Plan.Pieces)
        {
            if (Array.IndexOf(names, piece.Piece.Id.Value) < 0)
            {
                continue;
            }

            var at = level.ToGlobal(new Vector3(piece.X, piece.Y, piece.Z));
            if (Flat(at - structure).LengthSquared() <= reach * reach
                && (best is not { } chosen || Flat(at - structure).LengthSquared() < Flat(chosen - structure).LengthSquared()))
            {
                best = at;
            }
        }

        if (best is not { } found)
        {
            return null;
        }

        var away = Flat(structure - found);
        away = away.LengthSquared() > 0.0001f ? away.Normalized() : Vector3.Back;
        var stand = new Vector3(found.X, structure.Y, found.Z) + (away * distance);
        var facing = found - stand;
        return (stand, Mathf.Atan2(-facing.X, -facing.Z));
    }

    private static Vector3 Flat(Vector3 way) => new(way.X, 0f, way.Z);
}
