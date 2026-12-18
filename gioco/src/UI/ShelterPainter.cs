using System.Collections.Generic;
using Godot;

namespace Sanzen.UI;

/// <summary>Un filo del balzo del protettore sullo schermo (SNZ-300): da chi protegge al compagno, e lo scudo sopra il compagno.</summary>
/// <param name="From">Il petto di chi protegge.</param>
/// <param name="To">Il petto del compagno protetto.</param>
/// <param name="Above">Sopra la testa del compagno, dove sta lo scudo.</param>
public readonly record struct ShelterThread(Vector2 From, Vector2 To, Vector2 Above);

/// <summary>
/// Disegna i segni di <see cref="ShelterMarks"/> coi colori e le misure del tema «Forgia», tipo «ShelterPainter» (SNZ-300, docs/ABILITA_CLASSE.md §2.5):
/// il filo di luce dorata fra chi protegge e il compagno protetto, uno scudo pieno sopra il compagno e, solo per il guerriero, lo scudo vuoto sopra il
/// compagno che il balzo sceglierebbe adesso. Niente testo.
/// </summary>
public partial class ShelterPainter : Control
{
    private static readonly StringName ThemeType = nameof(ShelterPainter);
    private static readonly StringName ThreadName = "thread";
    private static readonly StringName ShieldName = "shield";
    private static readonly StringName DarkName = "dark";
    private static readonly StringName PreviewName = "preview";
    private static readonly StringName MarkSizeName = "mark_size";
    private static readonly StringName LineWidthName = "line_width";

    // Lo scudo: cinque angoli, e il primo di nuovo per chiudere il bordo.
    private readonly Vector2[] _shield = new Vector2[5];
    private readonly Vector2[] _outline = new Vector2[6];

    /// <summary>I fili da disegnare.</summary>
    public IReadOnlyList<ShelterThread>? Threads { get; set; }

    /// <summary>Sopra il compagno che il balzo sceglierebbe adesso, sullo schermo; <c>null</c> se nessuno.</summary>
    public Vector2? Preview { get; set; }

    /// <summary>L'altezza dello scudo, in pixel a 1080p.</summary>
    public int MarkSize => GetThemeConstant(MarkSizeName, ThemeType);

    /// <summary>Lo spessore del filo, in pixel a 1080p.</summary>
    public int LineWidth => GetThemeConstant(LineWidthName, ThemeType);

    public override void _Draw()
    {
        var width = Mathf.Max(2f, LineWidth);
        if (Threads is { } threads)
        {
            for (var index = 0; index < threads.Count; index++)
            {
                var thread = threads[index];
                DrawLine(thread.From, thread.To, GetThemeColor(DarkName, ThemeType), width + 2f, true);
                DrawLine(thread.From, thread.To, GetThemeColor(ThreadName, ThemeType), width, true);
                Shield(thread.Above, filled: true, width);
            }
        }

        if (Preview is { } preview)
        {
            Shield(preview, filled: false, width);
        }
    }

    // Uno scudo a punta in giù: pieno sul compagno protetto, vuoto su quello che si sceglierebbe.
    private void Shield(Vector2 at, bool filled, float width)
    {
        var (half, tall) = (MarkSize * 0.4f, MarkSize / 2f);
        (_shield[0], _shield[1], _shield[2], _shield[3], _shield[4]) =
            (at + new Vector2(-half, -tall), at + new Vector2(half, -tall), at + new Vector2(half, 0f), at + new Vector2(0f, tall), at + new Vector2(-half, 0f));
        for (var index = 0; index < _shield.Length; index++)
        {
            _outline[index] = _shield[index];
        }

        _outline[5] = _shield[0];
        DrawPolyline(_outline, GetThemeColor(DarkName, ThemeType), width + 3f, true);
        if (filled)
        {
            DrawColoredPolygon(_shield, GetThemeColor(ShieldName, ThemeType));
        }
        else
        {
            DrawPolyline(_outline, GetThemeColor(PreviewName, ThemeType), width, true);
        }
    }
}
