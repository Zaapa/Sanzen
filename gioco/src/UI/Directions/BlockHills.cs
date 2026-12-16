using System.Collections.Generic;
using Godot;

namespace Sanzen.UI.Directions;

/// <summary>
/// Le colline a blocchi dietro al menu della direzione «Blocco» (SNZ-194): colonne larghe uguali lungo il fondo, alte
/// <see cref="Heights"/> blocchi, di terra con l'erba in cima. Solo disegno; i rettangoli li dice <see cref="Blocks"/>.
/// </summary>
public partial class BlockHills : Control
{
    [Export]
    public int[] Heights { get; set; } = [];

    /// <summary>Il lato di un blocco, in pixel.</summary>
    [Export]
    public float Block { get; set; }

    [Export]
    public float Grass { get; set; }

    [Export]
    public Color[] Dirt { get; set; } = [];

    [Export]
    public Color[] Turf { get; set; } = [];

    [Export]
    public Color Edge { get; set; }

    [Export]
    public Color Seam { get; set; }

    public override void _Ready() => Resized += QueueRedraw;

    /// <summary>I rettangoli da disegnare, dal fondo verso la cima, nelle coordinate del nodo.</summary>
    public List<(Rect2 Rect, Color Color)> Blocks()
    {
        var blocks = new List<(Rect2, Color)>();
        if (Heights.Length == 0 || Dirt.Length == 0 || Turf.Length == 0)
        {
            return blocks;
        }

        var width = Size.X / Heights.Length;
        for (var i = 0; i < Heights.Length; i++)
        {
            var top = Size.Y - (Heights[i] * Block);
            var x = Mathf.Floor(i * width);
            var column = new Rect2(x, top, Mathf.Floor((i + 1) * width) - x, Size.Y - top);
            blocks.Add((column, Dirt[i % Dirt.Length]));
            blocks.Add((new Rect2(column.Position, new Vector2(column.Size.X, Grass)), Turf[i % Turf.Length]));
            blocks.Add((new Rect2(column.Position, new Vector2(column.Size.X, Grass / 3f)), Edge));
            blocks.Add((new Rect2(column.Position, new Vector2(Grass / 4f, column.Size.Y)), Seam));
        }

        return blocks;
    }

    public override void _Draw()
    {
        foreach (var (rect, color) in Blocks())
        {
            DrawRect(rect, color);
        }
    }
}
