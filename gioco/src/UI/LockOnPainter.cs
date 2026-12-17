using Godot;

namespace Sanzen.UI;

/// <summary>
/// Il segno sul nemico agganciato (SNZ-267, <see cref="Gameplay.LockOnKeeper"/>), coi colori e le misure del tema «Forgia», tipo «LockOnPainter»: un
/// rombo piccolo e vuoto, color brace sul suo bordo scuro, al petto del nemico. Discreto: non copre il nemico e non ha testo.
/// </summary>
public partial class LockOnPainter : Control
{
    private static readonly StringName ThemeType = nameof(LockOnPainter);
    private static readonly StringName MarkName = "mark";
    private static readonly StringName DarkName = "dark";
    private static readonly StringName MarkSizeName = "mark_size";
    private static readonly StringName LineWidthName = "line_width";

    private readonly Vector2[] _corners = new Vector2[5];

    /// <summary>Vero se il segno si vede.</summary>
    public bool Shown { get; set; }

    /// <summary>Dove sta il segno sullo schermo.</summary>
    public Vector2 At { get; set; }

    /// <summary>La diagonale del rombo, in pixel a 1080p.</summary>
    public int MarkSize => GetThemeConstant(MarkSizeName, ThemeType);

    /// <summary>Lo spessore del tratto, in pixel a 1080p.</summary>
    public int LineWidth => GetThemeConstant(LineWidthName, ThemeType);

    public override void _Draw()
    {
        if (!Shown)
        {
            return;
        }

        var half = MarkSize / 2f;
        var width = Mathf.Max(2f, LineWidth);
        (_corners[0], _corners[1], _corners[2], _corners[3]) = (At + new Vector2(0f, -half), At + new Vector2(half, 0f), At + new Vector2(0f, half), At + new Vector2(-half, 0f));
        _corners[4] = _corners[0];
        DrawPolyline(_corners, GetThemeColor(DarkName, ThemeType), width + 3f, true);
        DrawPolyline(_corners, GetThemeColor(MarkName, ThemeType), width, true);
    }
}
