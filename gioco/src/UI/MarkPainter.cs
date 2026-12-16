using System.Collections.Generic;
using Godot;
using Sanzen.Core.Rules.Characters;

namespace Sanzen.UI;

/// <summary>
/// Disegna i segni decisi da <see cref="OffscreenMarks"/> (SNZ-94), col carattere dell'interfaccia e i colori del tema del gioco
/// (SNZ-75). Ogni segno ha la sua forma e un bordo scuro, così si legge su qualunque sfondo e senza il colore.
/// </summary>
public partial class MarkPainter : Control
{
    private const int ArcPoints = 24;

    // Mezzo arco di un colpo, in radianti: stretto da davanti e di lato, largo (e doppio) alle spalle.
    private const float ArcHalf = 0.35f;
    private const float BehindArcHalf = 0.75f;
    private const float ArcEdge = 0.03f;

    private readonly Vector2[] _triangle = new Vector2[3];

    /// <summary>I segni da disegnare.</summary>
    public List<ShownMark>? Marks { get; set; }

    // Colori e misure dei segni vengono dal tema del gioco, tipo «MarkPainter» (SNZ-75). I nomi una volta sola: si leggono
    // a ogni fotogramma, e una stringa diventerebbe ogni volta un StringName nuovo.
    private static readonly StringName ThemeType = nameof(MarkPainter);
    private static readonly StringName LightName = "light";
    private static readonly StringName DarkName = "dark";
    private static readonly StringName DangerName = "danger";
    private static readonly StringName WarningName = "warning";
    private static readonly StringName FontSizeName = "font_size";
    private static readonly StringName OutlineSizeName = "outline_size";

    public Color Light => GetThemeColor(LightName, ThemeType);

    public Color Dark => GetThemeColor(DarkName, ThemeType);

    public Color Danger => GetThemeColor(DangerName, ThemeType);

    public Color Warning => GetThemeColor(WarningName, ThemeType);

    /// <summary>La misura dei nomi, in pixel a 1080p.</summary>
    public int FontSize => GetThemeConstant(FontSizeName, ThemeType);

    public int OutlineSize => GetThemeConstant(OutlineSizeName, ThemeType);

    /// <summary>La barra della vita, col suo bordo e lo spazio dal nome.</summary>
    [Export]
    public Vector2 BarSize { get; set; }

    /// <summary>Il lato del quadrato in cui sta il cerchio con la punta di un compagno fuori schermo.</summary>
    [Export]
    public float PointerSize { get; set; }

    [Export]
    public Vector2 ThreatSize { get; set; }

    /// <summary>Lo spessore di un arco, in pixel.</summary>
    [Export]
    public float ArcWidth { get; set; }

    /// <summary>Quanto è grande un testo, col suo bordo.</summary>
    public Vector2 Measure(string text) =>
        GetThemeDefaultFont().GetStringSize(text, HorizontalAlignment.Left, -1, FontSize) + new Vector2(2 * OutlineSize, 0f);

    /// <summary>Il raggio esterno degli archi, perché stiano tutti fuori dal cerchio libero del mirino.</summary>
    public float OuterRadius(float clearRadius) => clearRadius + (4f * ArcWidth);

    public override void _Draw()
    {
        if (Marks is null)
        {
            return;
        }

        foreach (var mark in Marks)
        {
            switch (mark.Kind)
            {
                case MarkKind.Blow:
                    DrawBlow(mark);
                    break;
                case MarkKind.Threat:
                    DrawThreat(mark.Box);
                    break;
                case MarkKind.CompanionAway:
                    DrawPointer(mark);
                    break;
                default:
                    DrawCompanion(mark);
                    break;
            }
        }
    }

    private void DrawBlow(in ShownMark mark)
    {
        var outer = (mark.Box.Width / 2f) - (ArcWidth / 2f);
        var inner = outer - (2f * ArcWidth);
        if (ScreenView.IsBehind(mark.Bearing))
        {
            DrawOutlinedArc(mark, inner, BehindArcHalf);
            DrawOutlinedArc(mark, outer, BehindArcHalf);
        }
        else
        {
            DrawOutlinedArc(mark, inner, ArcHalf);
        }
    }

    private void DrawOutlinedArc(in ShownMark mark, float radius, float half)
    {
        // Per il motore l'angolo 0 è a destra e cresce in senso orario; qui 0 è in alto, davanti.
        var (center, angle) = (ToGodot(mark.Box.Center), mark.Bearing - (Mathf.Pi / 2f));
        DrawArc(center, radius, angle - half - ArcEdge, angle + half + ArcEdge, ArcPoints, Dark with { A = mark.Strength }, ArcWidth, true);
        DrawArc(center, radius, angle - half, angle + half, ArcPoints, Danger with { A = mark.Strength }, ArcWidth * 0.6f, true);
    }

    private void DrawThreat(ScreenBox box)
    {
        var (center, half) = (ToGodot(box.Center), new Vector2(box.Width, box.Height) / 2f);
        DrawTriangle(center + new Vector2(0f, -half.Y), center + half, center + new Vector2(-half.X, half.Y), Dark);
        DrawTriangle(center + new Vector2(0f, 6f - half.Y), center + half - new Vector2(5f, 3f), center + new Vector2(5f - half.X, half.Y - 3f), Warning);
        DrawRect(new Rect2(center + new Vector2(-2f, -half.Y * 0.3f), new Vector2(4f, half.Y * 0.65f)), Dark);
        DrawRect(new Rect2(center + new Vector2(-2f, half.Y * 0.5f), new Vector2(4f, 4f)), Dark);
    }

    private void DrawPointer(in ShownMark mark)
    {
        // Il cerchio sta in mezzo al suo quadrato e la punta gli gira attorno, sempre dentro lo spazio del segno.
        var center = new Vector2(mark.Box.Center.X, mark.Box.Top + (PointerSize / 2f));
        var (ahead, radius) = (ToGodot(mark.Direction), PointerSize * 0.26f);
        var aside = new Vector2(-ahead.Y, ahead.X) * radius;
        var tip = center + (ahead * (PointerSize / 2f));
        DrawTriangle(tip, center + (aside * 1.3f), center - (aside * 1.3f), Dark);
        DrawCircle(center, radius + 2f, Dark);
        DrawTriangle(tip - (ahead * 3f), center + aside, center - aside, Light);
        DrawCircle(center, radius, Light);
        DrawCircle(center, radius * 0.5f, Dark);
        DrawText(mark, mark.Box.Top + PointerSize);
    }

    private void DrawCompanion(in ShownMark mark)
    {
        DrawText(mark, mark.Box.Top);
        if (mark.Health < 0f)
        {
            return;
        }

        var bar = new Rect2(mark.Box.Center.X - (BarSize.X / 2f), mark.Box.Bottom - BarSize.Y + 2f, BarSize.X, BarSize.Y - 2f);
        DrawRect(bar, Dark);
        DrawRect(new Rect2(bar.Position + new Vector2(2f, 2f), new Vector2((bar.Size.X - 4f) * mark.Health, bar.Size.Y - 4f)), Danger);
    }

    private void DrawText(in ShownMark mark, float top)
    {
        var font = GetThemeDefaultFont();
        var at = new Vector2(mark.Box.Left, top + font.GetAscent(FontSize));
        DrawStringOutline(font, at, mark.Text, HorizontalAlignment.Center, mark.Box.Width, FontSize, OutlineSize, Dark);
        DrawString(font, at, mark.Text, HorizontalAlignment.Center, mark.Box.Width, FontSize, Light);
    }

    private void DrawTriangle(Vector2 first, Vector2 second, Vector2 third, Color color)
    {
        (_triangle[0], _triangle[1], _triangle[2]) = (first, second, third);
        DrawColoredPolygon(_triangle, color);
    }

    private static Vector2 ToGodot(System.Numerics.Vector2 vector) => new(vector.X, vector.Y);
}
