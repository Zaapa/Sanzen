using System.Collections.Generic;
using Godot;
using Sanzen.Core.Data.Definitions;

namespace Sanzen.UI;

/// <summary>
/// L'icona del tipo di incarico (SNZ-368), disegnata a inchiostro sulla carta: una spada per la caccia, un sacco per la raccolta, una scala che
/// scende per la profondità, una corona per il boss.
/// </summary>
public partial class QuestKindIcon : Control, IPaintedShapes
{
    /// <summary>Il lato dell'icona, a 1080p.</summary>
    public const float Side = 64f;

    private static readonly Color Ink = Color.FromHtml("#3b2a1c");
    private static readonly Color Accent = Color.FromHtml("#8a5a2b");

    private QuestKind _kind;

    public QuestKindIcon() => CustomMinimumSize = new Vector2(Side, Side);

    /// <summary>Il tipo di incarico.</summary>
    public QuestKind Kind
    {
        get => _kind;
        set
        {
            _kind = value;
            QueueRedraw();
        }
    }

    public IReadOnlyList<PaintedShape> Shapes()
    {
        var s = Side / 52f;
        Vector2 P(float x, float y) => new(x * s, y * s);
        PaintedShape Box(float x, float y, float w, float h, Color color) => new(ShapeKit.Rect(P(x, y), P(w, h)), color);
        return _kind switch
        {
            QuestKind.Hunt =>
            [
                new PaintedShape([P(26, 2), P(31, 9), P(31, 34), P(21, 34), P(21, 9)], Ink),
                Box(12, 34, 28, 5, Accent),
                Box(23, 39, 6, 9, Ink),
                new PaintedShape(ShapeKit.Circle(P(26, 49), 3.5f * s, 10), Accent),
            ],
            QuestKind.Deliver =>
            [
                new PaintedShape(ShapeKit.Circle(P(26, 33), 17 * s, 20), Accent),
                new PaintedShape([P(19, 16), P(33, 16), P(30, 6), P(22, 6)], Accent),
                Box(18, 14, 16, 4, Ink),
                new PaintedShape(ShapeKit.Circle(P(26, 34), 5 * s, 10), Ink),
            ],
            QuestKind.ReachFloor =>
            [
                Box(4, 12, 16, 8, Ink),
                Box(4, 20, 28, 8, Ink),
                Box(4, 28, 40, 8, Ink),
                Box(36, 6, 6, 14, Accent),
                new PaintedShape([P(32, 20), P(46, 20), P(39, 28)], Accent),
            ],
            _ =>
            [
                Box(8, 34, 36, 8, Ink),
                new PaintedShape([P(8, 34), P(8, 14), P(18, 34)], Ink),
                new PaintedShape([P(16, 34), P(26, 8), P(36, 34)], Ink),
                new PaintedShape([P(34, 34), P(44, 14), P(44, 34)], Ink),
                new PaintedShape(ShapeKit.Circle(P(26, 38), 3 * s, 8), Accent),
            ],
        };
    }

    public override void _Draw() => ShapeKit.Draw(this, Shapes());
}
