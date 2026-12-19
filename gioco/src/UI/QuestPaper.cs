using System.Collections.Generic;
using Godot;

namespace Sanzen.UI;

/// <summary>
/// Un foglio di pergamena appeso alla bacheca (SNZ-368), disegnato: l'ombra, la carta un po' storta (<see cref="Tilt"/>) col bordo più scuro, la
/// puntina rossa in alto e, se ha il focus, il bordo del suo stile <c>focus</c> (la bacheca gli dà quello dei tasti del tema, color brace). Il testo sta nei figli, dritto.
/// </summary>
public partial class QuestPaper : Control, IPaintedShapes
{
    /// <summary>Il colore dell'inchiostro sulla carta, per i testi.</summary>
    public static readonly Color InkColor = Color.FromHtml("#3b2a1c");

    private static readonly Color Shadow = new(0f, 0f, 0f, 0.38f);
    private static readonly Color Edge = Color.FromHtml("#c9ad78");
    private static readonly Color Paper = Color.FromHtml("#eedfb8");
    private static readonly Color Pin = Color.FromHtml("#b8342a");
    private static readonly Color PinShine = Color.FromHtml("#e9897b");

    private float _tilt;
    private bool _lifted;

    /// <summary>Di quanti gradi il foglio è storto.</summary>
    public float Tilt
    {
        get => _tilt;
        set
        {
            _tilt = value;
            QueueRedraw();
        }
    }

    /// <summary>Se il foglio è sollevato (sotto il puntatore o col focus): l'ombra si allunga.</summary>
    public bool Lifted
    {
        get => _lifted;
        set
        {
            _lifted = value;
            QueueRedraw();
        }
    }

    /// <summary>Se ha la puntina in alto.</summary>
    public bool Pinned { get; set; } = true;

    public IReadOnlyList<PaintedShape> Shapes()
    {
        var center = Size / 2f;
        var shapes = new List<PaintedShape>(12)
        {
            new(ShapeKit.Turned(center + (_lifted ? new Vector2(10f, 16f) : new Vector2(5f, 7f)), Size, _tilt), Shadow),
            new(ShapeKit.Turned(center, Size, _tilt), Edge),
            new(ShapeKit.Turned(center, Size - new Vector2(10f, 10f), _tilt), Paper),
        };
        if (HasFocus() && GetThemeStylebox("focus") is StyleBoxFlat focus)
        {
            foreach (var band in ShapeKit.Border(ShapeKit.Turned(center, Size + new Vector2(8f, 8f), _tilt), 4f))
            {
                shapes.Add(new PaintedShape(band, focus.BorderColor));
            }
        }

        if (Pinned)
        {
            var pin = center + new Vector2(0f, (-Size.Y / 2f) + 16f).Rotated(Mathf.DegToRad(_tilt));
            shapes.Add(new PaintedShape(ShapeKit.Circle(pin + new Vector2(2f, 3f), 9f, 14), Shadow));
            shapes.Add(new PaintedShape(ShapeKit.Circle(pin, 9f, 14), Pin));
            shapes.Add(new PaintedShape(ShapeKit.Circle(pin + new Vector2(-3f, -3f), 3f, 8), PinShine));
        }

        return shapes;
    }

    public override void _Draw() => ShapeKit.Draw(this, Shapes());

    /// <summary>Un testo scritto a inchiostro sulla carta, senza l'ombra dei testi del tema.</summary>
    public static Label InkLabel(string name, string variation, bool wrap = true)
    {
        var label = new Label
        {
            Name = name,
            AutoTranslateMode = AutoTranslateModeEnum.Disabled,
            ThemeTypeVariation = variation,
            MouseFilter = MouseFilterEnum.Ignore,
            AutowrapMode = wrap ? TextServer.AutowrapMode.WordSmart : TextServer.AutowrapMode.Off,
        };
        label.AddThemeColorOverride("font_color", InkColor);
        label.AddThemeColorOverride("font_shadow_color", Colors.Transparent);
        label.AddThemeColorOverride("font_outline_color", Colors.Transparent);
        return label;
    }
}
