using System;
using System.Collections.Generic;
using Godot;
using Sanzen.Core.Rules.Dungeon;

namespace Sanzen.UI;

/// <summary>I colori e le misure del disegno della mappa del dungeon (SNZ-243): stanno in <c>dungeon_map.tscn</c>, sul nodo che la mostra.</summary>
/// <param name="Width">La larghezza del disegno, in pixel: sta sulla faccia della pergamena, larga una volta e mezza quanto è alta.</param>
/// <param name="Height">L'altezza, in pixel.</param>
/// <param name="Margin">Il bordo libero, in pixel, fra il disegno e l'orlo.</param>
/// <param name="MostCell">Il lato più grande di una cella, in pixel: all'inizio, con poco di scritto, la mappa non si ingrandisce oltre.</param>
/// <param name="Line">Lo spessore dei muri e dell'orlo, in pixel.</param>
/// <param name="Arrow">Il lato delle frecce dei giocatori, in pixel.</param>
public sealed record MapLook(
    int Width, int Height, int Margin, int MostCell, int Line, int Arrow,
    Color Parchment, Color Edge, Color Ink, Color Room, Color Corridor, Color Secret, Color Entrance, Color Descent, Color Self, Color Companion);

/// <summary>Un giocatore sulla mappa: dove sta, in metri dall'angolo del piano, dove guarda (l'imbardata di Godot) e se è questo PC.</summary>
public readonly record struct MapPlayer(float X, float Z, float Yaw, bool IsSelf);

/// <summary>
/// Il disegno della mappa del piano sulla pergamena (SNZ-243): ciò che dice <see cref="ChartView"/>, cioè solo le zone scritte, a inchiostro su
/// carta, col nord in alto (il nord dei <c>.livello</c>, z che cresce verso il basso). Le stanze, i corridoi e la zona segreta trovata hanno ognuno
/// il suo colore; i muri sono a inchiostro; l'ingresso è un cerchio, la discesa un quadrato a gradini; i giocatori sono frecce che dicono dove
/// guardano, quella di questo PC di un altro colore. Il disegno sta tutto nella pergamena: con poco di scritto le celle sono grandi al più
/// <see cref="MapLook.MostCell"/>, e più la mappa cresce più si rimpiccioliscono.
/// </summary>
public static class MapPicture
{
    /// <summary>Un foglio vuoto della misura di <paramref name="look"/>, da passare a <see cref="Paint"/>: si crea una volta e si ridisegna.</summary>
    public static Image Sheet(MapLook look)
    {
        ArgumentNullException.ThrowIfNull(look);
        return Image.CreateEmpty(look.Width, look.Height, false, Image.Format.Rgba8);
    }

    /// <summary>Ridisegna la pergamena su <paramref name="image"/> (<see cref="Sheet"/>), da capo, senza crearne un'altra.</summary>
    public static void Paint(Image image, ChartView view, IReadOnlyList<MapPlayer> players, MapLook look)
    {
        ArgumentNullException.ThrowIfNull(image);
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(players);
        ArgumentNullException.ThrowIfNull(look);
        image.Fill(look.Parchment);
        Frame(image, look);
        if (view.IsEmpty)
        {
            return;
        }

        var (minX, minZ, maxX, maxZ) = view.Bounds;
        var (roomX, roomZ) = (look.Width - (2 * look.Margin), look.Height - (2 * look.Margin));
        var cell = Math.Min(look.MostCell, Math.Min(roomX / (float)(maxX - minX + 1), roomZ / (float)(maxZ - minZ + 1)));
        var origin = new Vector2(
            look.Margin + ((roomX - ((maxX - minX + 1) * cell)) / 2f) - (minX * cell),
            look.Margin + ((roomZ - ((maxZ - minZ + 1) * cell)) / 2f) - (minZ * cell));
        Vector2 At(float x, float z) => origin + new Vector2(x * cell, z * cell);

        foreach (var (x, z, kind) in view.Cells)
        {
            Rect(image, At(x, z), At(x + 1, z + 1), kind switch { ChartAreaKind.Secret => look.Secret, ChartAreaKind.Corridor => look.Corridor, _ => look.Room });
        }

        var line = Math.Max(1f, Math.Min(look.Line, cell / 2f));
        foreach (var (x, z, side) in view.Walls)
        {
            var (from, to) = side switch
            {
                RoomSide.North => (At(x, z), At(x + 1, z) + new Vector2(0f, line)),
                RoomSide.South => (At(x, z + 1) - new Vector2(0f, line), At(x + 1, z + 1)),
                RoomSide.West => (At(x, z), At(x, z + 1) + new Vector2(line, 0f)),
                _ => (At(x + 1, z) - new Vector2(line, 0f), At(x + 1, z + 1)),
            };
            Rect(image, from, to, look.Ink);
        }

        var mark = Math.Max(look.Arrow * 0.8f, cell * 2f);
        foreach (var one in view.Marks)
        {
            var center = At(one.X + 0.5f, one.Z + 0.5f);
            if (one.Kind == ChartMarkKind.Entrance)
            {
                Disc(image, center, mark / 2f, look.Ink);
                Disc(image, center, (mark / 2f) - line, look.Entrance);
            }
            else
            {
                // La discesa: tre gradini che si stringono.
                for (var step = 0; step < 3; step++)
                {
                    var half = (mark / 2f) * (1f - (step / 3f));
                    Rect(image, center - new Vector2(half, half), center + new Vector2(half, half), step % 2 == 0 ? look.Ink : look.Descent);
                }
            }
        }

        foreach (var player in players)
        {
            Arrow(image, At(player.X, player.Z), player.Yaw, look.Arrow, player.IsSelf ? look.Self : look.Companion, look.Ink);
        }
    }

    // L'orlo della pergamena: una cornice d'inchiostro leggero.
    private static void Frame(Image image, MapLook look)
    {
        var (width, height) = (look.Width, look.Height);
        var edge = look.Line * 2;
        Rect(image, new Vector2(0, 0), new Vector2(width, edge), look.Edge);
        Rect(image, new Vector2(0, height - edge), new Vector2(width, height), look.Edge);
        Rect(image, new Vector2(0, 0), new Vector2(edge, height), look.Edge);
        Rect(image, new Vector2(width - edge, 0), new Vector2(width, height), look.Edge);
    }

    private static void Rect(Image image, Vector2 from, Vector2 to, Color color)
    {
        var x0 = Math.Clamp((int)MathF.Floor(Math.Min(from.X, to.X)), 0, image.GetWidth());
        var y0 = Math.Clamp((int)MathF.Floor(Math.Min(from.Y, to.Y)), 0, image.GetHeight());
        var x1 = Math.Clamp((int)MathF.Ceiling(Math.Max(from.X, to.X)), 0, image.GetWidth());
        var y1 = Math.Clamp((int)MathF.Ceiling(Math.Max(from.Y, to.Y)), 0, image.GetHeight());
        if (x1 > x0 && y1 > y0)
        {
            image.FillRect(new Rect2I(x0, y0, x1 - x0, y1 - y0), color);
        }
    }

    private static void Disc(Image image, Vector2 center, float radius, Color color)
    {
        for (var y = (int)(center.Y - radius); y <= (int)(center.Y + radius); y++)
        {
            for (var x = (int)(center.X - radius); x <= (int)(center.X + radius); x++)
            {
                if (x >= 0 && y >= 0 && x < image.GetWidth() && y < image.GetHeight() && new Vector2(x + 0.5f, y + 0.5f).DistanceTo(center) <= radius)
                {
                    image.SetPixel(x, y, color);
                }
            }
        }
    }

    // Una freccia che guarda dove guarda il giocatore: nel mondo avanti è -z girato dell'imbardata, sulla carta z va in basso.
    private static void Arrow(Image image, Vector2 at, float yaw, float size, Color fill, Color ink)
    {
        var ahead = new Vector2(-MathF.Sin(yaw), -MathF.Cos(yaw));
        var side = new Vector2(-ahead.Y, ahead.X);
        Vector2[] outer = [at + (ahead * size * 0.6f), at - (ahead * size * 0.45f) + (side * size * 0.45f), at - (ahead * size * 0.45f) - (side * size * 0.45f)];
        Triangle(image, outer, ink);
        var inner = new Vector2[3];
        var middle = (outer[0] + outer[1] + outer[2]) / 3f;
        for (var corner = 0; corner < 3; corner++)
        {
            inner[corner] = middle + ((outer[corner] - middle) * 0.6f);
        }

        Triangle(image, inner, fill);
    }

    private static void Triangle(Image image, Vector2[] corners, Color color)
    {
        var (a, b, c) = (corners[0], corners[1], corners[2]);
        var (x0, x1) = ((int)MathF.Floor(MathF.Min(a.X, MathF.Min(b.X, c.X))), (int)MathF.Ceiling(MathF.Max(a.X, MathF.Max(b.X, c.X))));
        var (y0, y1) = ((int)MathF.Floor(MathF.Min(a.Y, MathF.Min(b.Y, c.Y))), (int)MathF.Ceiling(MathF.Max(a.Y, MathF.Max(b.Y, c.Y))));
        for (var y = Math.Max(0, y0); y <= Math.Min(image.GetHeight() - 1, y1); y++)
        {
            for (var x = Math.Max(0, x0); x <= Math.Min(image.GetWidth() - 1, x1); x++)
            {
                var p = new Vector2(x + 0.5f, y + 0.5f);
                var (d1, d2, d3) = (Cross(p, a, b), Cross(p, b, c), Cross(p, c, a));
                if (!((d1 < 0 || d2 < 0 || d3 < 0) && (d1 > 0 || d2 > 0 || d3 > 0)))
                {
                    image.SetPixel(x, y, color);
                }
            }
        }
    }

    private static float Cross(Vector2 p, Vector2 a, Vector2 b) => ((p.X - b.X) * (a.Y - b.Y)) - ((a.X - b.X) * (p.Y - b.Y));
}
