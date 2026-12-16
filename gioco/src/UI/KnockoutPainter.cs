using System;
using System.Collections.Generic;
using Godot;
using Sanzen.Core.Rules.Combat;

namespace Sanzen.UI;

/// <summary>
/// Disegna gli anelli del KO (SNZ-210) di <see cref="KnockoutRings"/> coi colori e le misure del tema «Forgia», tipo «KnockoutPainter»: un disco
/// scuro, la pista, l'arco pieno (rosso mentre si aspetta, brace mentre si rianima) e l'icona al centro, chiara: una croce o un cuore.
/// </summary>
public partial class KnockoutPainter : Control
{
    // Dove sta l'anello di chi è a terra: al centro dello schermo in orizzontale, e a questa parte dell'altezza (la riga sotto ha la stessa àncora).
    private const float OwnAtY = 0.72f;
    private const float OtherShare = 0.62f;
    private const int Segments = 64;
    private const int HeartPoints = 28;

    private static readonly StringName ThemeType = nameof(KnockoutPainter);
    private static readonly StringName LightName = "light";
    private static readonly StringName DarkName = "dark";
    private static readonly StringName DangerName = "danger";
    private static readonly StringName RescueName = "rescue";
    private static readonly StringName TrackName = "track";
    private static readonly StringName RingSizeName = "ring_size";
    private static readonly StringName RingWidthName = "ring_width";

    private readonly Vector2[] _heart = new Vector2[HeartPoints];

    /// <summary>L'anello di chi è a terra su questo PC.</summary>
    public KnockoutGauge? Own { get; set; }

    /// <summary>Gli anelli sopra i compagni a terra.</summary>
    public IReadOnlyList<RingMark>? Others { get; set; }

    /// <summary>Il diametro dell'anello nell'HUD, in pixel a 1080p.</summary>
    public int RingSize => GetThemeConstant(RingSizeName, ThemeType);

    /// <summary>Lo spessore dell'anello, in pixel a 1080p.</summary>
    public int RingWidth => GetThemeConstant(RingWidthName, ThemeType);

    public override void _Draw()
    {
        if (Others is { } others)
        {
            for (var index = 0; index < others.Count; index++)
            {
                Paint(others[index].At, RingSize * OtherShare, others[index].Gauge);
            }
        }

        if (Own is { } own)
        {
            Paint(new Vector2(GetViewportRect().Size.X / 2f, GetViewportRect().Size.Y * OwnAtY), RingSize, own);
        }
    }

    private void Paint(Vector2 center, float size, KnockoutGauge gauge)
    {
        var radius = size / 2f;
        var width = Math.Max(2f, RingWidth * size / RingSize);
        var ring = radius - (width / 2f);
        var light = GetThemeColor(LightName, ThemeType);
        DrawCircle(center, radius, GetThemeColor(DarkName, ThemeType));
        DrawArc(center, ring, 0f, Mathf.Tau, Segments, GetThemeColor(TrackName, ThemeType), width, true);
        if (gauge.Fill > 0)
        {
            var color = GetThemeColor(gauge.Icon == KnockoutIcon.Heart ? RescueName : DangerName, ThemeType);
            DrawArc(center, ring, -Mathf.Pi / 2f, (-Mathf.Pi / 2f) + (Mathf.Tau * (float)gauge.Fill), Segments, color, width, true);
        }

        var inner = ring - (width / 2f);
        if (gauge.Icon == KnockoutIcon.Heart)
        {
            PaintHeart(center, inner * 0.62f, light);
        }
        else
        {
            var arm = inner * 0.62f;
            var thick = inner * 0.3f;
            DrawRect(new Rect2(center.X - (arm / 2f), center.Y - (thick / 2f), arm, thick), light);
            DrawRect(new Rect2(center.X - (thick / 2f), center.Y - (arm / 2f), thick, arm), light);
        }
    }

    // Il cuore: la curva classica, grande quanto <paramref name="half"/> da una parte all'altra.
    private void PaintHeart(Vector2 center, float half, Color color)
    {
        for (var index = 0; index < HeartPoints; index++)
        {
            var t = Mathf.Tau * index / HeartPoints;
            var x = 16f * MathF.Pow(MathF.Sin(t), 3f);
            var y = (13f * MathF.Cos(t)) - (5f * MathF.Cos(2f * t)) - (2f * MathF.Cos(3f * t)) - MathF.Cos(4f * t);
            _heart[index] = center + new Vector2(x / 16f * half, (-y / 16f * half) + (half * 0.08f));
        }

        DrawColoredPolygon(_heart, color);
    }
}
