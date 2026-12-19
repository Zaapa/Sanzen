using System;
using System.Collections.Generic;
using Godot;

namespace Sanzen.UI;

/// <summary>La difficoltà di un incarico come sigilli di ceralacca (SNZ-368), uno per stella, disegnati: rossi, con l'impronta più scura.</summary>
public partial class QuestSeals : Control, IPaintedShapes
{
    /// <summary>Il diametro di un sigillo, a 1080p.</summary>
    public const float Side = 34f;

    private const float Gap = 6f;
    private static readonly Color Wax = Color.FromHtml("#a8281e");
    private static readonly Color Print = Color.FromHtml("#7c1a13");
    private static readonly Color Shine = Color.FromHtml("#d0503d");

    private int _count;

    /// <summary>Quanti sigilli.</summary>
    public int Count
    {
        get => _count;
        set
        {
            _count = Math.Max(0, value);
            CustomMinimumSize = new Vector2(Math.Max(0f, (_count * (Side + Gap)) - Gap), Side);
            QueueRedraw();
        }
    }

    public IReadOnlyList<PaintedShape> Shapes()
    {
        var shapes = new List<PaintedShape>(_count * 4);
        for (var index = 0; index < _count; index++)
        {
            var center = new Vector2((index * (Side + Gap)) + (Side / 2f), Size.Y / 2f);
            // Il bordo della ceralacca un po' irregolare: due cerchi sfalsati.
            shapes.Add(new PaintedShape(ShapeKit.Circle(center + new Vector2(1.5f, 1f), Side / 2f, 9), Wax));
            shapes.Add(new PaintedShape(ShapeKit.Circle(center, Side / 2f, 11), Wax));
            shapes.Add(new PaintedShape(ShapeKit.Circle(center, Side * 0.3f, 16), Print));
            shapes.Add(new PaintedShape(ShapeKit.Circle(center + new Vector2(-Side * 0.22f, -Side * 0.22f), Side * 0.08f, 8), Shine));
        }

        return shapes;
    }

    public override void _Draw() => ShapeKit.Draw(this, Shapes());
}
