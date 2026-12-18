using System;
using Godot;

namespace Sanzen.UI;

/// <summary>
/// Le stelle della difficoltà di un annuncio della bacheca (SNZ-368), disegnate e non scritte: i caratteri del tema «Forgia» non hanno la stella.
/// Stelle piene color brace, una accanto all'altra, alte quanto il controllo; <see cref="Points"/> dà la forma, così la dipinge anche la prova
/// delle catture senza finestra.
/// </summary>
public partial class QuestStars : Control
{
    /// <summary>Il lato di una stella a 1080p, in pixel.</summary>
    public const float Side = 26f;

    private const float Gap = 6f;
    private const int Tips = 5;

    // La brace del tema, come il focus (prova/genera_tema_forgia.py).
    private static readonly Color Ember = Color.FromHtml("#f0a35a");

    private int _count;

    /// <summary>Il colore delle stelle.</summary>
    public static Color Tint => Ember;

    /// <summary>Quante stelle.</summary>
    public int Count
    {
        get => _count;
        set
        {
            _count = Math.Max(0, value);
            CustomMinimumSize = new Vector2((_count * (Side + Gap)) - (_count > 0 ? Gap : 0f), Side);
            QueueRedraw();
        }
    }

    /// <summary>I punti della stella numero <paramref name="index"/>, nelle coordinate del controllo: le punte e le gole alternate, dalla punta in alto.</summary>
    public Vector2[] Points(int index)
    {
        var center = new Vector2((index * (Side + Gap)) + (Side / 2f), Size.Y / 2f);
        var outer = Side / 2f;
        var inner = outer * 0.45f;
        var points = new Vector2[Tips * 2];
        for (var i = 0; i < points.Length; i++)
        {
            var angle = (-Mathf.Pi / 2f) + (i * Mathf.Pi / Tips);
            var radius = i % 2 == 0 ? outer : inner;
            points[i] = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
        }

        return points;
    }

    public override void _Draw()
    {
        for (var index = 0; index < _count; index++)
        {
            DrawColoredPolygon(Points(index), Ember);
        }
    }
}
