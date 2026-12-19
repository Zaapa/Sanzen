using System;
using System.Collections.Generic;
using Godot;

namespace Sanzen.UI;

/// <summary>Un poligono convesso pieno, in coordinate del controllo che lo disegna (SNZ-368).</summary>
public readonly record struct PaintedShape(Vector2[] Points, Color Color);

/// <summary>
/// Un controllo disegnato con poligoni convessi pieni (SNZ-368: la carta della bacheca, i sigilli, le icone e i timbri degli incarichi): le
/// stesse forme le disegna <c>_Draw</c> e le ridipinge la prova delle catture senza finestra.
/// </summary>
public interface IPaintedShapes
{
    /// <summary>Le forme, nell'ordine in cui si dipingono.</summary>
    IReadOnlyList<PaintedShape> Shapes();
}

/// <summary>Le forme semplici, convesse, con cui si disegnano carte, sigilli, icone e timbri (SNZ-368).</summary>
public static class ShapeKit
{
    /// <summary>Un cerchio di <paramref name="sides"/> lati.</summary>
    public static Vector2[] Circle(Vector2 center, float radius, int sides = 20)
    {
        var points = new Vector2[sides];
        for (var i = 0; i < sides; i++)
        {
            var angle = i * Mathf.Tau / sides;
            points[i] = center + (new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius);
        }

        return points;
    }

    /// <summary>Un rettangolo da <paramref name="from"/> lungo <paramref name="size"/>.</summary>
    public static Vector2[] Rect(Vector2 from, Vector2 size) => [from, from + new Vector2(size.X, 0), from + size, from + new Vector2(0, size.Y)];

    /// <summary>Un rettangolo di centro <paramref name="center"/>, girato di <paramref name="degrees"/> gradi.</summary>
    public static Vector2[] Turned(Vector2 center, Vector2 size, float degrees)
    {
        var half = size / 2f;
        var angle = Mathf.DegToRad(degrees);
        Vector2[] corners = [new(-half.X, -half.Y), new(half.X, -half.Y), new(half.X, half.Y), new(-half.X, half.Y)];
        for (var i = 0; i < corners.Length; i++)
        {
            corners[i] = center + corners[i].Rotated(angle);
        }

        return corners;
    }

    /// <summary>I quattro lati di un quadrilatero come bande spesse <paramref name="width"/>, verso l'interno.</summary>
    public static IEnumerable<Vector2[]> Border(Vector2[] quad, float width)
    {
        ArgumentNullException.ThrowIfNull(quad);
        var center = (quad[0] + quad[1] + quad[2] + quad[3]) / 4f;
        for (var i = 0; i < 4; i++)
        {
            var a = quad[i];
            var b = quad[(i + 1) % 4];
            yield return [a, b, b + ((center - b).Normalized() * width), a + ((center - a).Normalized() * width)];
        }
    }

    /// <summary>Disegna le forme su <paramref name="canvas"/>.</summary>
    public static void Draw(CanvasItem canvas, IReadOnlyList<PaintedShape> shapes)
    {
        ArgumentNullException.ThrowIfNull(canvas);
        ArgumentNullException.ThrowIfNull(shapes);
        foreach (var shape in shapes)
        {
            canvas.DrawColoredPolygon(shape.Points, shape.Color);
        }
    }
}
