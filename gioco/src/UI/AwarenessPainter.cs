using System;
using System.Collections.Generic;
using Godot;
using Sanzen.Core.Rules.Ai;

namespace Sanzen.UI;

/// <summary>
/// Disegna le icone di <see cref="AwarenessMarks"/> coi colori e le misure del tema «Forgia», tipo «AwarenessPainter» (SNZ-222): un disco scuro
/// che si legge anche al buio dei dungeon, la pista e l'arco che si riempie, e il segno al centro, chiaro. Sta per notarci: il punto di domanda,
/// l'arco color brace che cresce; ci ha scoperti: il punto esclamativo e l'arco rosso, pieno; cerca: il punto di domanda e l'arco cenere che cala.
/// </summary>
public partial class AwarenessPainter : Control
{
    private const int Segments = 48;

    private static readonly StringName ThemeType = nameof(AwarenessPainter);
    private static readonly StringName LightName = "light";
    private static readonly StringName DarkName = "dark";
    private static readonly StringName TrackName = "track";
    private static readonly StringName NoticeName = "notice";
    private static readonly StringName AlarmName = "alarm";
    private static readonly StringName SearchName = "search";
    private static readonly StringName MarkSizeName = "mark_size";
    private static readonly StringName RingWidthName = "ring_width";

    /// <summary>Le icone da disegnare.</summary>
    public IReadOnlyList<AwarenessMark>? Marks { get; set; }

    /// <summary>Il diametro dell'icona, in pixel a 1080p.</summary>
    public int MarkSize => GetThemeConstant(MarkSizeName, ThemeType);

    /// <summary>Lo spessore dell'arco, in pixel a 1080p.</summary>
    public int RingWidth => GetThemeConstant(RingWidthName, ThemeType);

    /// <summary>Il colore dell'arco di un segno.</summary>
    public Color ColorOf(AwarenessSign sign) => GetThemeColor(sign switch
    {
        AwarenessSign.Alarmed => AlarmName,
        AwarenessSign.Searching => SearchName,
        _ => NoticeName,
    }, ThemeType);

    public override void _Draw()
    {
        if (Marks is not { } marks)
        {
            return;
        }

        for (var index = 0; index < marks.Count; index++)
        {
            Paint(marks[index].At, marks[index].Awareness);
        }
    }

    private void Paint(Vector2 center, Awareness awareness)
    {
        var radius = MarkSize / 2f;
        var width = Math.Max(2f, RingWidth);
        var ring = radius - (width / 2f);
        var light = GetThemeColor(LightName, ThemeType);
        DrawCircle(center, radius, GetThemeColor(DarkName, ThemeType));
        DrawArc(center, ring, 0f, Mathf.Tau, Segments, GetThemeColor(TrackName, ThemeType), width, true);
        if (awareness.Fill > 0)
        {
            DrawArc(center, ring, -Mathf.Pi / 2f, (-Mathf.Pi / 2f) + (Mathf.Tau * (float)Math.Clamp(awareness.Fill, 0, 1)), Segments, ColorOf(awareness.Sign), width, true);
        }

        var inner = ring - (width / 2f);
        var stroke = Math.Max(2f, inner * 0.26f);
        if (awareness.Sign == AwarenessSign.Alarmed)
        {
            // Il punto esclamativo: l'asta e il punto.
            DrawRect(new Rect2(center.X - (stroke / 2f), center.Y - (inner * 0.62f), stroke, inner * 0.78f), light);
            DrawCircle(center + new Vector2(0f, inner * 0.46f), stroke * 0.6f, light);
            return;
        }

        // Il punto di domanda: l'uncino, l'asta corta e il punto.
        var hook = inner * 0.3f;
        var top = center + new Vector2(0f, -inner * 0.28f);
        DrawArc(top, hook, Mathf.Pi, Mathf.Pi * 2.5f, Segments / 2, light, stroke, true);
        DrawRect(new Rect2(center.X - (stroke / 2f), top.Y + hook - (stroke / 2f), stroke, inner * 0.2f), light);
        DrawCircle(center + new Vector2(0f, inner * 0.46f), stroke * 0.6f, light);
    }
}
