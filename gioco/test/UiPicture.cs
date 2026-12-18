using System;
using System.Collections.Generic;
using Godot;
using Sanzen.UI;

namespace Sanzen.Tests;

/// <summary>
/// Le catture dell'interfaccia (SNZ-194, SNZ-75) senza finestra: il motore headless non disegna, quindi qui si
/// ridipinge l'albero dei Control già impaginato dal motore, coi suoi temi: StyleBoxFlat (fondo, bordi, angoli,
/// inclinazione, ombra), testi coi glifi veri dei caratteri (dal TextServer, che lavora anche headless), ColorRect,
/// sfumature, barre, caselle, interruttori, tendine, cursori, schede, campi di testo e i segni dei compagni. Non c'è il mondo 3D, né gli shader, né i
/// movimenti: è una fotografia della disposizione e dei materiali, non del fotogramma.
/// </summary>
public sealed class UiPicture
{
    private const int GradientSteps = 256;

    private readonly int _width;
    private readonly int _height;
    private readonly float[] _pixels;
    private readonly TextServer _text = TextServerManager.GetPrimaryInterface();
    private readonly Dictionary<(Rid, Vector2I, long), (byte[] Data, int Width, bool Color)> _atlases = [];
    private readonly Dictionary<string, Image?> _images = [];
    private Rect2 _clip;

    public UiPicture(Vector2I size)
    {
        (_width, _height) = (size.X, size.Y);
        _clip = new Rect2(0f, 0f, _width, _height);
        _pixels = new float[_width * _height * 4];
    }

    /// <summary>Riempie tutto con una sfumatura dall'alto in basso: il posto del mondo, che qui non si disegna.</summary>
    public void Backdrop(Color top, Color bottom)
    {
        for (var y = 0; y < _height; y++)
        {
            var color = top.Lerp(bottom, y / (float)Math.Max(1, _height - 1));
            for (var x = 0; x < _width; x++)
            {
                Blend(x, y, color, 1f);
            }
        }
    }

    /// <summary>Riempie tutto con un'immagine, stirata alla misura: una vista del mondo disegnata altrove (SNZ-276, dagli occhi di SNZ-277).</summary>
    public void Backdrop(Image view)
    {
        ArgumentNullException.ThrowIfNull(view);
        var image = (Image)view.Duplicate();
        image.Convert(Image.Format.Rgba8);
        image.Resize(_width, _height, Image.Interpolation.Bilinear);
        for (var y = 0; y < _height; y++)
        {
            for (var x = 0; x < _width; x++)
            {
                Blend(x, y, image.GetPixel(x, y) with { A = 1f }, 1f);
            }
        }
    }

    /// <summary>Dipinge i Control visibili sotto <paramref name="root"/>, livello per livello come il motore.</summary>
    public void Paint(Node root)
    {
        var items = new List<(int Layer, int Order, Control Control, Rect2 Clip)>();
        var all = new Rect2(0f, 0f, _width, _height);
        Collect(root, 0, true, all, items);
        items.Sort((a, b) => a.Layer != b.Layer ? a.Layer.CompareTo(b.Layer) : a.Order.CompareTo(b.Order));
        foreach (var (_, _, control, clip) in items)
        {
            _clip = clip;
            PaintControl(control);
        }

        _clip = all;
    }

    public Image ToImage()
    {
        var bytes = new byte[_width * _height * 4];
        for (var i = 0; i < bytes.Length; i++)
        {
            bytes[i] = (byte)Math.Clamp((int)Math.Round(_pixels[i] * 255f), 0, 255);
        }

        return Image.CreateFromData(_width, _height, false, Image.Format.Rgba8, bytes);
    }

    private static void Collect(Node node, int layer, bool visible, Rect2 clip, List<(int, int, Control, Rect2)> items)
    {
        // Le finestre (la tendina di un OptionButton) sono un'altra vista: qui non si dipingono.
        if (node is Window)
        {
            return;
        }

        if (node is CanvasLayer canvasLayer)
        {
            // Un livello spostato (come «Caricamento…» quando non copre) qui non si vede.
            (layer, visible) = (canvasLayer.Layer, visible && canvasLayer.Visible && canvasLayer.Offset == Vector2.Zero);
        }

        if (node is CanvasItem item)
        {
            visible = visible && item.Visible;
        }

        if (!visible)
        {
            return;
        }

        if (node is Control control)
        {
            items.Add((layer, items.Count, control, clip));
            if (control.ClipContents)
            {
                // Come il motore: ciò che sta dentro (le righe di uno ScrollContainer) non esce dal suo rettangolo.
                clip = clip.Intersection(control.GetGlobalRect());
            }
        }

        // Anche i figli interni: le barre di scorrimento di uno ScrollContainer.
        for (var i = 0; i < node.GetChildCount(true); i++)
        {
            Collect(node.GetChild(i, true), layer, visible, clip, items);
        }
    }

    private static Color ModulateOf(CanvasItem item)
    {
        var color = item.SelfModulate;
        for (Node? node = item; node is CanvasItem canvasItem; node = node.GetParent())
        {
            color *= canvasItem.Modulate;
        }

        return color;
    }

    private void PaintControl(Control control)
    {
        var rect = control.GetGlobalRect();
        var tint = ModulateOf(control);
        switch (control)
        {
            case ColorRect colorRect:
                FillRect(rect, colorRect.Color * tint);
                break;
            case TextureRect { Texture: GradientTexture2D gradient }:
                PaintGradient(rect, gradient, tint);
                break;
            case TextureRect { Texture: { } texture }:
                PaintImage(texture, rect, tint);
                break;
            case SubViewportContainer:
                // Il 3D (l'avatar dell'inventario, SNZ-81) senza finestra non si disegna: qui resta il suo fondo.
                FillRect(rect, new Color(0.0627f, 0.0431f, 0.0353f) * tint);
                break;
            case PanelContainer or Panel:
                PaintStyleBox(control.GetThemeStylebox("panel"), rect, tint);
                break;
            case ProgressBar bar:
                PaintBar(bar, rect, tint);
                break;
            case HSlider slider:
                PaintSlider(slider, rect, tint);
                break;
            case ScrollBar scrollBar:
                PaintScrollBar(scrollBar, rect, tint);
                break;
            case TabContainer tabs:
                PaintTabs(tabs, rect, tint);
                break;
            case TabBar bar when bar.GetParent() is not TabContainer:
                PaintTabBar(bar, bar, rect, tint);
                break;
            case CheckBox or CheckButton:
                PaintCheck((Button)control, rect, tint);
                break;
            case OptionButton option:
                PaintButton(option, rect, tint);
                PaintArrow(option, rect, tint);
                break;
            case Button button:
                PaintButton(button, rect, tint);
                break;
            case Label label:
                PaintLabel(label, rect, tint);
                break;
            case LineEdit edit:
                PaintEdit(edit, rect, tint);
                break;
            case MarkPainter painter:
                PaintMarks(painter, rect.Position, tint);
                break;
            case StatusPainter painter:
                PaintStatuses(painter, rect.Position, tint);
                break;
            case QuestStars stars:
                PaintStars(stars, rect.Position, tint);
                break;
        }
    }

    // SNZ-368: le stelle della bacheca, un ventaglio di triangoli dal centro di ognuna.
    private void PaintStars(QuestStars stars, Vector2 origin, Color tint)
    {
        for (var index = 0; index < stars.Count; index++)
        {
            var points = stars.Points(index);
            var center = Vector2.Zero;
            foreach (var point in points)
            {
                center += point;
            }

            center = origin + (center / points.Length);
            for (var i = 0; i < points.Length; i++)
            {
                FillTriangle(center, origin + points[i], origin + points[(i + 1) % points.Length], QuestStars.Tint * tint);
            }
        }
    }

    private void PaintBar(ProgressBar bar, Rect2 rect, Color tint)
    {
        PaintStyleBox(bar.GetThemeStylebox("background"), rect, tint);
        var span = bar.MaxValue - bar.MinValue;
        var ratio = span > 0 ? (float)Math.Clamp((bar.Value - bar.MinValue) / span, 0, 1) : 0f;
        if (ratio <= 0f)
        {
            return;
        }

        var fill = bar.FillMode switch
        {
            (int)ProgressBar.FillModeEnum.EndToBegin => new Rect2(rect.End.X - (rect.Size.X * ratio), rect.Position.Y, rect.Size.X * ratio, rect.Size.Y),
            (int)ProgressBar.FillModeEnum.TopToBottom => new Rect2(rect.Position, new Vector2(rect.Size.X, rect.Size.Y * ratio)),
            (int)ProgressBar.FillModeEnum.BottomToTop => new Rect2(rect.Position.X, rect.End.Y - (rect.Size.Y * ratio), rect.Size.X, rect.Size.Y * ratio),
            _ => new Rect2(rect.Position, new Vector2(rect.Size.X * ratio, rect.Size.Y)),
        };
        PaintStyleBox(bar.GetThemeStylebox("fill"), fill, tint);
    }

    private void PaintButton(Button button, Rect2 rect, Color tint)
    {
        var style = button.GetThemeStylebox(button.Disabled ? "disabled" : button.ButtonPressed ? "pressed" : "normal");
        PaintStyleBox(style, rect, tint);
        var color = button.GetThemeColor(button.Disabled ? "font_disabled_color" : button.HasFocus() ? "font_focus_color" : button.ButtonPressed ? "font_pressed_color" : "font_color");
        var inner = new Rect2(
            rect.Position + new Vector2(style.GetMargin(Side.Left), style.GetMargin(Side.Top)),
            rect.Size - new Vector2(style.GetMargin(Side.Left) + style.GetMargin(Side.Right), style.GetMargin(Side.Top) + style.GetMargin(Side.Bottom)));
        if (button.Icon is { } icon && icon is not GradientTexture2D && icon.GetHeight() > 0)
        {
            // L'icona a sinistra (SNZ-81: l'equipaggiamento), alta quanto il tasto se si espande; il testo dopo.
            var height = button.ExpandIcon ? inner.Size.Y : Math.Min(inner.Size.Y, icon.GetHeight());
            var width = height * icon.GetWidth() / icon.GetHeight();
            PaintImage(icon, new Rect2(inner.Position.X, inner.Position.Y + ((inner.Size.Y - height) / 2f), width, height), tint);
            var gap = width + button.GetThemeConstant("h_separation");
            inner = new Rect2(inner.Position + new Vector2(gap, 0f), inner.Size - new Vector2(gap, 0f));
        }

        var text = button.Atr(button.Text);
        PaintText(text, button.GetThemeFont("font"), button.GetThemeFontSize("font_size"), inner, button.Alignment, VerticalAlignment.Center, button.AutowrapMode != TextServer.AutowrapMode.Off,
            color * tint, button.GetThemeConstant("outline_size"), button.GetThemeColor("font_outline_color") * tint, default, Vector2.Zero, 0, 0);
        if (button.HasFocus())
        {
            PaintStyleBox(button.GetThemeStylebox("focus"), rect, tint);
        }
    }

    // Casella e interruttore: l'icona del tema (una GradientTexture2D) e il testo accanto; l'interruttore ha l'icona a destra.
    private void PaintCheck(Button button, Rect2 rect, Color tint)
    {
        var style = button.GetThemeStylebox(button.Disabled ? "disabled" : button.ButtonPressed ? "pressed" : "normal");
        PaintStyleBox(style, rect, tint);
        var radio = button is CheckBox && button.ButtonGroup is not null;
        var name = (radio ? "radio_" : string.Empty) + (button.ButtonPressed ? "checked" : "unchecked") + (button.Disabled ? "_disabled" : string.Empty);
        var icon = button.GetThemeIcon(name);
        var size = icon?.GetSize() ?? Vector2.Zero;
        var left = rect.Position.X + style.GetMargin(Side.Left);
        var right = rect.End.X - style.GetMargin(Side.Right);
        var at = button is CheckButton ? new Vector2(right - size.X, rect.GetCenter().Y - (size.Y / 2f)) : new Vector2(left, rect.GetCenter().Y - (size.Y / 2f));
        if (icon is GradientTexture2D gradient)
        {
            PaintGradient(new Rect2(at, size), gradient, tint);
        }

        var gap = button.GetThemeConstant("h_separation");
        var inner = button is CheckButton
            ? new Rect2(left, rect.Position.Y, right - left - size.X - gap, rect.Size.Y)
            : new Rect2(left + size.X + gap, rect.Position.Y, right - left - size.X - gap, rect.Size.Y);
        var color = button.GetThemeColor(button.Disabled ? "font_disabled_color" : button.HasFocus() ? "font_focus_color" : button.ButtonPressed ? "font_pressed_color" : "font_color");
        PaintText(button.Atr(button.Text), button.GetThemeFont("font"), button.GetThemeFontSize("font_size"), inner, HorizontalAlignment.Left, VerticalAlignment.Center, false,
            color * tint, 0, default, default, Vector2.Zero, 0, 0);
        if (button.HasFocus())
        {
            PaintStyleBox(button.GetThemeStylebox("focus"), rect, tint);
        }
    }

    // La freccia della tendina: un triangolo del colore del testo, al margine destro.
    private void PaintArrow(OptionButton option, Rect2 rect, Color tint)
    {
        var center = new Vector2(rect.End.X - option.GetThemeConstant("arrow_margin") - 8f, rect.GetCenter().Y);
        var color = option.GetThemeColor(option.Disabled ? "font_disabled_color" : "font_color") * tint;
        FillTriangle(center + new Vector2(-8f, -4f), center + new Vector2(8f, -4f), center + new Vector2(0f, 6f), color);
    }

    private void PaintEdit(LineEdit edit, Rect2 rect, Color tint)
    {
        var style = edit.GetThemeStylebox(!edit.Editable ? "read_only" : "normal");
        PaintStyleBox(style, rect, tint);
        var inner = new Rect2(
            rect.Position + new Vector2(style.GetMargin(Side.Left), style.GetMargin(Side.Top)),
            rect.Size - new Vector2(style.GetMargin(Side.Left) + style.GetMargin(Side.Right), style.GetMargin(Side.Top) + style.GetMargin(Side.Bottom)));
        var empty = string.IsNullOrEmpty(edit.Text);
        var text = empty ? edit.Atr(edit.PlaceholderText) : edit.Secret ? new string('•', edit.Text.Length) : edit.Text;
        var color = edit.GetThemeColor(empty ? "font_placeholder_color" : !edit.Editable ? "font_uneditable_color" : "font_color");
        PaintText(text, edit.GetThemeFont("font"), edit.GetThemeFontSize("font_size"), inner, edit.Alignment, VerticalAlignment.Center, false,
            color * tint, 0, default, default, Vector2.Zero, 0, 0);
        if (edit.HasFocus())
        {
            PaintStyleBox(edit.GetThemeStylebox("focus"), rect, tint);
        }
    }

    private void PaintSlider(HSlider slider, Rect2 rect, Color tint)
    {
        var groove = slider.GetThemeStylebox("slider");
        var height = groove.GetMinimumSize().Y;
        var track = new Rect2(rect.Position.X, rect.GetCenter().Y - (height / 2f), rect.Size.X, height);
        PaintStyleBox(groove, track, tint);
        var span = slider.MaxValue - slider.MinValue;
        var ratio = span > 0 ? (float)Math.Clamp((slider.Value - slider.MinValue) / span, 0, 1) : 0f;
        var icon = slider.GetThemeIcon(slider.HasFocus() ? "grabber_highlight" : "grabber");
        var size = icon?.GetSize() ?? Vector2.Zero;
        var x = rect.Position.X + ((rect.Size.X - size.X) * ratio);
        PaintStyleBox(slider.GetThemeStylebox(slider.HasFocus() ? "grabber_area_highlight" : "grabber_area"), new Rect2(track.Position, new Vector2(x - rect.Position.X + (size.X / 2f), height)), tint);
        if (icon is GradientTexture2D gradient)
        {
            PaintGradient(new Rect2(new Vector2(x, rect.GetCenter().Y - (size.Y / 2f)), size), gradient, tint);
        }
    }

    private void PaintScrollBar(ScrollBar bar, Rect2 rect, Color tint)
    {
        if (bar.MaxValue - bar.MinValue <= bar.Page)
        {
            return;
        }

        PaintStyleBox(bar.GetThemeStylebox("scroll"), rect, tint);
        var span = (float)(bar.MaxValue - bar.MinValue);
        var (from, length) = ((float)((bar.Value - bar.MinValue) / span), (float)(bar.Page / span));
        var grabber = bar is VScrollBar
            ? new Rect2(rect.Position.X, rect.Position.Y + (rect.Size.Y * from), rect.Size.X, rect.Size.Y * length)
            : new Rect2(rect.Position.X + (rect.Size.X * from), rect.Position.Y, rect.Size.X * length, rect.Size.Y);
        PaintStyleBox(bar.GetThemeStylebox("grabber"), grabber, tint);
    }

    // Le schede: il pannello sotto e una linguetta per scheda, quella scelta accesa; le pagine le dipinge Paint, come figli.
    private void PaintTabs(TabContainer tabs, Rect2 rect, Color tint)
    {
        var bar = tabs.GetTabBar();
        var barRect = bar.GetGlobalRect();
        PaintStyleBox(tabs.GetThemeStylebox("panel"), new Rect2(rect.Position.X, barRect.End.Y, rect.Size.X, rect.End.Y - barRect.End.Y), tint);
        PaintTabBar(tabs, bar, barRect, tint);
    }

    // Le linguette di una barra di schede (SNZ-253: anche una TabBar da sola), con gli stili e i colori di chi le porta.
    private void PaintTabBar(Control owner, TabBar bar, Rect2 barRect, Color tint)
    {
        for (var i = 0; i < bar.TabCount; i++)
        {
            var tab = bar.GetTabRect(i);
            tab.Position += barRect.Position;
            var selected = i == bar.CurrentTab;
            var style = owner.GetThemeStylebox(bar.IsTabDisabled(i) ? "tab_disabled" : selected ? "tab_selected" : "tab_unselected");
            PaintStyleBox(style, tab, tint);
            var inner = new Rect2(tab.Position.X + style.GetMargin(Side.Left), tab.Position.Y, tab.Size.X - style.GetMargin(Side.Left) - style.GetMargin(Side.Right), tab.Size.Y);
            var color = owner.GetThemeColor(bar.IsTabDisabled(i) ? "font_disabled_color" : selected ? "font_selected_color" : "font_unselected_color");
            PaintText(owner.Atr(bar.GetTabTitle(i)), owner.GetThemeFont("font"), owner.GetThemeFontSize("font_size"), inner, HorizontalAlignment.Center, VerticalAlignment.Center, false,
                color * tint, 0, default, default, Vector2.Zero, 0, 0);
        }
    }

    private void PaintLabel(Label label, Rect2 rect, Color tint)
    {
        var style = label.GetThemeStylebox("normal");
        PaintStyleBox(style, rect, tint);
        var inner = new Rect2(
            rect.Position + new Vector2(style.GetMargin(Side.Left), style.GetMargin(Side.Top)),
            rect.Size - new Vector2(style.GetMargin(Side.Left) + style.GetMargin(Side.Right), style.GetMargin(Side.Top) + style.GetMargin(Side.Bottom)));
        var text = label.Atr(label.Text);
        if (label.Uppercase)
        {
            text = text.ToUpperInvariant();
        }

        var shadow = label.GetThemeColor("font_shadow_color");
        PaintText(text, label.GetThemeFont("font"), label.GetThemeFontSize("font_size"), inner, label.HorizontalAlignment, label.VerticalAlignment,
            label.AutowrapMode != TextServer.AutowrapMode.Off, label.GetThemeColor("font_color") * tint, label.GetThemeConstant("outline_size"),
            label.GetThemeColor("font_outline_color") * tint, shadow * tint,
            new Vector2(label.GetThemeConstant("shadow_offset_x"), label.GetThemeConstant("shadow_offset_y")), label.GetThemeConstant("shadow_outline_size"),
            label.GetThemeConstant("line_spacing"));
    }

    private void PaintMarks(MarkPainter painter, Vector2 origin, Color tint)
    {
        if (painter.Marks is null)
        {
            return;
        }

        var font = painter.GetThemeDefaultFont();
        foreach (var mark in painter.Marks)
        {
            var box = new Rect2(origin + new Vector2(mark.Box.Left, mark.Box.Top), new Vector2(mark.Box.Width, mark.Box.Height));
            var textTop = box.Position.Y;
            if (mark.Kind == MarkKind.CompanionAway)
            {
                var center = new Vector2(box.GetCenter().X, box.Position.Y + (painter.PointerSize / 2f));
                var radius = painter.PointerSize * 0.26f;
                FillCircle(center, radius + 2f, painter.Dark * tint);
                FillCircle(center, radius, painter.Light * tint);
                FillCircle(center, radius * 0.5f, painter.Dark * tint);
                var ahead = new Vector2(mark.Direction.X, mark.Direction.Y);
                var aside = new Vector2(-ahead.Y, ahead.X) * radius;
                FillTriangle(center + (ahead * (painter.PointerSize / 2f)), center + aside, center - aside, painter.Light * tint);
                textTop += painter.PointerSize;
            }

            var line = new Rect2(box.Position.X, textTop, box.Size.X, font.GetHeight(painter.FontSize));
            PaintText(mark.Text ?? string.Empty, font, painter.FontSize, line, HorizontalAlignment.Center, VerticalAlignment.Top, false, painter.Light * tint,
                painter.OutlineSize, painter.Dark * tint, default, Vector2.Zero, 0, 0);
            if (mark.Kind == MarkKind.CompanionInView && mark.Health >= 0f)
            {
                var bar = new Rect2(box.GetCenter().X - (painter.BarSize.X / 2f), box.End.Y - painter.BarSize.Y + 2f, painter.BarSize.X, painter.BarSize.Y - 2f);
                FillRect(bar, painter.Dark * tint);
                FillRect(new Rect2(bar.Position + new Vector2(2f, 2f), new Vector2((bar.Size.X - 4f) * mark.Health, bar.Size.Y - 4f)), painter.Danger * tint);
            }
        }
    }

    // Le icone degli stati (SNZ-302) come le disegna StatusPainter: il disco, la pista, l'arco che resta, l'icona (o il suo ripiego) e le cariche.
    private void PaintStatuses(StatusPainter painter, Vector2 origin, Color tint)
    {
        if (painter.Marks is null)
        {
            return;
        }

        Span<Vector2> shield = stackalloc Vector2[5];
        foreach (var mark in painter.Marks)
        {
            var center = origin + mark.At;
            var (radius, width, picture) = painter.Geometry(center);
            var color = painter.ColorOf(mark.Badge.Kind) * tint;
            FillCircle(center, radius, painter.Dark * tint);
            FillArc(center, radius - width, radius, 0f, Mathf.Tau, painter.Track * tint);
            FillArc(center, radius - width, radius, -Mathf.Pi / 2f, Mathf.Tau * (float)Math.Clamp(mark.Badge.Fill, 0, 1), color);
            if (mark.Badge.Kind == Sanzen.Core.Rules.Combat.StatusBadgeKind.Sheltered)
            {
                StatusPainter.Shield(center, picture.Size.Y, shield);
                FillTriangle(shield[0], shield[1], shield[2], color);
                FillTriangle(shield[0], shield[2], shield[4], color);
                FillTriangle(shield[4], shield[2], shield[3], color);
            }
            else if (HudIcons.Of(mark.Badge.Kind) is { } icon)
            {
                PaintImage(icon, picture, painter.TintOf(mark.Badge.Kind) * tint);
            }
            else
            {
                FillCircle(center, picture.Size.X * 0.32f, color);
            }

            for (var stack = 0; stack < mark.Badge.Stacks; stack++)
            {
                FillCircle(center + new Vector2((stack - ((mark.Badge.Stacks - 1) / 2f)) * width * 2f, radius + width), width * 0.7f, painter.Light * tint);
            }
        }
    }

    // ---- testo ----------------------------------------------------------------------------------------------------

    private void PaintText(string text, Font font, int size, Rect2 area, HorizontalAlignment align, VerticalAlignment valign, bool wrap, Color color,
        int outline, Color outlineColor, Color shadow, Vector2 shadowOffset, int shadowOutline, int lineSpacing)
    {
        if (string.IsNullOrEmpty(text))
        {
            return;
        }

        var paragraph = new TextParagraph();
        paragraph.AddString(text, font, size);
        if (wrap)
        {
            paragraph.Width = area.Size.X;
            paragraph.BreakFlags = TextServer.LineBreakFlag.Mandatory | TextServer.LineBreakFlag.WordBound | TextServer.LineBreakFlag.Adaptive;
        }

        var lines = paragraph.GetLineCount();
        var total = 0f;
        for (var i = 0; i < lines; i++)
        {
            total += paragraph.GetLineSize(i).Y + (i > 0 ? lineSpacing : 0);
        }

        var y = valign switch
        {
            VerticalAlignment.Center => area.Position.Y + ((area.Size.Y - total) / 2f),
            VerticalAlignment.Bottom => area.End.Y - total,
            _ => area.Position.Y,
        };
        for (var i = 0; i < lines; i++)
        {
            var line = paragraph.GetLineRid(i);
            var width = paragraph.GetLineWidth(i);
            var x = align switch
            {
                HorizontalAlignment.Center => area.Position.X + ((area.Size.X - width) / 2f),
                HorizontalAlignment.Right => area.End.X - width,
                _ => area.Position.X,
            };
            var baseline = new Vector2(Mathf.Round(x), Mathf.Round(y + paragraph.GetLineAscent(i)));
            if (shadow.A > 0f)
            {
                if (shadowOutline > 0)
                {
                    PaintShaped(line, baseline + shadowOffset, shadow, shadowOutline);
                }

                PaintShaped(line, baseline + shadowOffset, shadow, 0);
            }

            if (outline > 0 && outlineColor.A > 0f)
            {
                PaintShaped(line, baseline, outlineColor, outline);
            }

            PaintShaped(line, baseline, color, 0);
            y += paragraph.GetLineSize(i).Y + lineSpacing;
        }
    }

    private void PaintShaped(Rid line, Vector2 baseline, Color color, int outline)
    {
        var glyphs = _text.ShapedTextGetGlyphs(line);
        foreach (var glyph in glyphs)
        {
            var font = glyph["font_rid"].AsRid();
            if (font.IsValid)
            {
                _text.FontRenderGlyph(font, new Vector2I(glyph["font_size"].AsInt32(), outline), glyph["index"].AsInt64());
            }
        }

        _atlases.Clear();
        var x = 0f;
        foreach (var glyph in glyphs)
        {
            var font = glyph["font_rid"].AsRid();
            var advance = glyph["advance"].AsSingle();
            var repeat = Math.Max(1, glyph["repeat"].AsInt32());
            for (var r = 0; r < repeat; r++)
            {
                if (font.IsValid)
                {
                    PaintGlyph(font, new Vector2I(glyph["font_size"].AsInt32(), outline), glyph["index"].AsInt64(), baseline + new Vector2(x, 0f) + glyph["offset"].AsVector2(), color);
                }

                x += advance;
            }
        }
    }

    private void PaintGlyph(Rid font, Vector2I size, long index, Vector2 pen, Color color)
    {
        var page = _text.FontGetGlyphTextureIdx(font, size, index);
        if (page < 0)
        {
            return;
        }

        if (!_atlases.TryGetValue((font, size, page), out var atlas))
        {
            var image = _text.FontGetTextureImage(font, size, page);
            if (image is null || image.IsEmpty())
            {
                return;
            }

            if (image.GetFormat() != Image.Format.La8 && image.GetFormat() != Image.Format.Rgba8)
            {
                image.Convert(Image.Format.Rgba8);
            }

            atlas = (image.GetData(), image.GetWidth(), image.GetFormat() == Image.Format.Rgba8);
            _atlases[(font, size, page)] = atlas;
        }

        var uv = _text.FontGetGlyphUVRect(font, size, index);
        var offset = _text.FontGetGlyphOffset(font, size, index);
        var glyphSize = _text.FontGetGlyphSize(font, size, index);
        if (glyphSize.X <= 0 || glyphSize.Y <= 0)
        {
            return;
        }

        var origin = pen + offset;
        var (x0, y0) = ((int)Mathf.Round(origin.X), (int)Mathf.Round(origin.Y));
        var (w, h) = ((int)Mathf.Ceil(glyphSize.X), (int)Mathf.Ceil(glyphSize.Y));
        var stride = atlas.Color ? 4 : 2;
        for (var dy = 0; dy < h; dy++)
        {
            var sy = (int)(uv.Position.Y + ((dy + 0.5f) * uv.Size.Y / glyphSize.Y));
            for (var dx = 0; dx < w; dx++)
            {
                var sx = (int)(uv.Position.X + ((dx + 0.5f) * uv.Size.X / glyphSize.X));
                var at = ((sy * atlas.Width) + sx) * stride;
                if (at < 0 || at + stride > atlas.Data.Length)
                {
                    continue;
                }

                var coverage = atlas.Data[at + stride - 1] / 255f;
                if (coverage <= 0f)
                {
                    continue;
                }

                var ink = atlas.Color ? new Color(atlas.Data[at] / 255f, atlas.Data[at + 1] / 255f, atlas.Data[at + 2] / 255f) * color : color;
                Blend(x0 + dx, y0 + dy, ink, coverage);
            }
        }
    }

    // ---- forme ----------------------------------------------------------------------------------------------------

    // Un'immagine (le icone degli oggetti, SNZ-81) dentro il rettangolo, con le sue proporzioni e al centro, coi pixel netti. Il motore
    // headless non ha i pixel delle texture importate: si leggono dal PNG del progetto.
    private void PaintImage(Texture2D texture, Rect2 rect, Color tint)
    {
        if (ImageOf(texture) is not { } image || image.GetWidth() == 0 || image.GetHeight() == 0)
        {
            return;
        }

        var scale = Math.Min(rect.Size.X / image.GetWidth(), rect.Size.Y / image.GetHeight());
        var size = new Vector2(image.GetWidth(), image.GetHeight()) * scale;
        var box = new Rect2(rect.Position + ((rect.Size - size) / 2f), size);
        ForPixels(box, (x, y) =>
        {
            var u = Math.Clamp((int)((x + 0.5f - box.Position.X) / scale), 0, image.GetWidth() - 1);
            var v = Math.Clamp((int)((y + 0.5f - box.Position.Y) / scale), 0, image.GetHeight() - 1);
            var color = image.GetPixel(u, v) * tint;
            Blend(x, y, color with { A = 1f }, color.A);
        });
    }

    private Image? ImageOf(Texture2D texture)
    {
        var path = texture.ResourcePath;
        if (string.IsNullOrEmpty(path))
        {
            return null;
        }

        if (!_images.TryGetValue(path, out var image))
        {
            var bytes = Godot.FileAccess.GetFileAsBytes(path);
            image = new Image();
            if (bytes.Length == 0 || image.LoadPngFromBuffer(bytes) != Error.Ok)
            {
                image = null;
            }
            else
            {
                image.Convert(Image.Format.Rgba8);
            }

            _images[path] = image;
        }

        return image;
    }

    private void PaintGradient(Rect2 rect, GradientTexture2D texture, Color tint)
    {
        if (texture.Gradient is not { } gradient)
        {
            return;
        }

        var table = new Color[GradientSteps];
        for (var i = 0; i < GradientSteps; i++)
        {
            table[i] = gradient.Sample(i / (float)(GradientSteps - 1)) * tint;
        }

        var (from, to) = (texture.FillFrom, texture.FillTo);
        var along = to - from;
        var length2 = Math.Max(1e-6f, along.LengthSquared());
        ForPixels(rect, (x, y) =>
        {
            var uv = (new Vector2(x + 0.5f, y + 0.5f) - rect.Position) / rect.Size;
            var t = texture.Fill switch
            {
                GradientTexture2D.FillEnum.Radial => (uv - from).Length() / Mathf.Sqrt(length2),
                GradientTexture2D.FillEnum.Square => Math.Max(Math.Abs(uv.X - from.X), Math.Abs(uv.Y - from.Y)) / Math.Max(Math.Abs(along.X), Math.Abs(along.Y)),
                _ => (uv - from).Dot(along) / length2,
            };
            var color = table[Math.Clamp((int)(t * (GradientSteps - 1)), 0, GradientSteps - 1)];
            Blend(x, y, color, 1f);
        });
    }

    private void PaintStyleBox(StyleBox? style, Rect2 rect, Color tint)
    {
        if (style is not StyleBoxFlat flat)
        {
            return;
        }

        var box = rect.GrowIndividual(flat.ExpandMarginLeft, flat.ExpandMarginTop, flat.ExpandMarginRight, flat.ExpandMarginBottom);
        var radii = new Vector4(flat.CornerRadiusTopLeft, flat.CornerRadiusTopRight, flat.CornerRadiusBottomRight, flat.CornerRadiusBottomLeft);
        var skew = flat.Skew.X;
        if (flat.ShadowSize > 0 && flat.ShadowColor.A > 0f)
        {
            var shadowBox = new Rect2(box.Position + flat.ShadowOffset, box.Size);
            var spread = flat.ShadowSize;
            var color = flat.ShadowColor * tint;
            ForPixels(Skewed(shadowBox, skew).Grow(spread), (x, y) =>
            {
                var d = RoundRectDistance(Unskew(x, y, shadowBox, skew), shadowBox, radii);
                var strength = d <= 0f ? 1f : Math.Max(0f, 1f - (d / spread));
                Blend(x, y, color, strength * strength);
            });
        }

        var inner = box.GrowIndividual(-flat.BorderWidthLeft, -flat.BorderWidthTop, -flat.BorderWidthRight, -flat.BorderWidthBottom);
        var border = Math.Max(Math.Max(flat.BorderWidthLeft, flat.BorderWidthRight), Math.Max(flat.BorderWidthTop, flat.BorderWidthBottom));
        var innerRadii = new Vector4(
            Math.Max(0f, radii.X - Math.Max(flat.BorderWidthLeft, flat.BorderWidthTop)),
            Math.Max(0f, radii.Y - Math.Max(flat.BorderWidthRight, flat.BorderWidthTop)),
            Math.Max(0f, radii.Z - Math.Max(flat.BorderWidthRight, flat.BorderWidthBottom)),
            Math.Max(0f, radii.W - Math.Max(flat.BorderWidthLeft, flat.BorderWidthBottom)));
        var (background, edge) = (flat.BgColor * tint, flat.BorderColor * tint);
        ForPixels(Skewed(box, skew).Grow(1f), (x, y) =>
        {
            var point = Unskew(x, y, box, skew);
            var outer = Math.Clamp(0.5f - RoundRectDistance(point, box, radii), 0f, 1f);
            if (outer <= 0f)
            {
                return;
            }

            var within = border > 0 ? Math.Clamp(0.5f - RoundRectDistance(point, inner, innerRadii), 0f, 1f) : outer;
            if (flat.DrawCenter && within > 0f)
            {
                Blend(x, y, background, within);
            }

            if (border > 0 && outer - within > 0f)
            {
                Blend(x, y, edge, outer - within);
            }
        });
    }

    // L'inclinazione orizzontale di StyleBoxFlat: la cima va a destra, il fondo a sinistra, attorno al mezzo.
    private static Vector2 Unskew(int x, int y, Rect2 box, float skew) =>
        new(x + 0.5f - (skew * (y + 0.5f - box.GetCenter().Y) * -1f), y + 0.5f);

    private static Rect2 Skewed(Rect2 box, float skew) => box.GrowSide(Side.Left, Math.Abs(skew) * box.Size.Y / 2f).GrowSide(Side.Right, Math.Abs(skew) * box.Size.Y / 2f);

    private static float RoundRectDistance(Vector2 point, Rect2 box, Vector4 radii)
    {
        var half = box.Size / 2f;
        var q = point - box.GetCenter();
        var radius = q.X >= 0f ? (q.Y >= 0f ? radii.Z : radii.Y) : (q.Y >= 0f ? radii.W : radii.X);
        radius = Math.Min(radius, Math.Min(half.X, half.Y));
        var d = q.Abs() - half + new Vector2(radius, radius);
        return new Vector2(Math.Max(d.X, 0f), Math.Max(d.Y, 0f)).Length() + Math.Min(Math.Max(d.X, d.Y), 0f) - radius;
    }

    private void FillRect(Rect2 rect, Color color) => ForPixels(rect, (x, y) =>
    {
        var cover = Math.Clamp(Math.Min(x + 1f, rect.End.X) - Math.Max(x, rect.Position.X), 0f, 1f) * Math.Clamp(Math.Min(y + 1f, rect.End.Y) - Math.Max(y, rect.Position.Y), 0f, 1f);
        Blend(x, y, color, cover);
    });

    private void FillCircle(Vector2 center, float radius, Color color) => ForPixels(new Rect2(center - (Vector2.One * radius), Vector2.One * radius * 2f).Grow(1f), (x, y) =>
        Blend(x, y, color, Math.Clamp(radius - (new Vector2(x + 0.5f, y + 0.5f) - center).Length() + 0.5f, 0f, 1f)));

    // Un arco spesso: fra i raggi inner e outer, da start per sweep radianti in senso orario sullo schermo.
    private void FillArc(Vector2 center, float inner, float outer, float start, float sweep, Color color) =>
        ForPixels(new Rect2(center - (Vector2.One * outer), Vector2.One * outer * 2f).Grow(1f), (x, y) =>
        {
            var offset = new Vector2(x + 0.5f, y + 0.5f) - center;
            var length = offset.Length();
            if (sweep <= 0f || Mathf.PosMod(Mathf.Atan2(offset.Y, offset.X) - start, Mathf.Tau) > sweep)
            {
                return;
            }

            Blend(x, y, color, Math.Clamp(Math.Min(outer - length + 0.5f, length - inner + 0.5f), 0f, 1f));
        });

    private void FillTriangle(Vector2 a, Vector2 b, Vector2 c, Color color)
    {
        var min = new Vector2(Math.Min(a.X, Math.Min(b.X, c.X)), Math.Min(a.Y, Math.Min(b.Y, c.Y)));
        var max = new Vector2(Math.Max(a.X, Math.Max(b.X, c.X)), Math.Max(a.Y, Math.Max(b.Y, c.Y)));
        ForPixels(new Rect2(min, max - min), (x, y) =>
        {
            var p = new Vector2(x + 0.5f, y + 0.5f);
            var (d1, d2, d3) = ((p - b).Cross(a - b), (p - c).Cross(b - c), (p - a).Cross(c - a));
            if (!((d1 < 0 || d2 < 0 || d3 < 0) && (d1 > 0 || d2 > 0 || d3 > 0)))
            {
                Blend(x, y, color, 1f);
            }
        });
    }

    private void ForPixels(Rect2 rect, Action<int, int> paint)
    {
        var (x0, y0) = (Math.Max(0, (int)Math.Floor(rect.Position.X)), Math.Max(0, (int)Math.Floor(rect.Position.Y)));
        var (x1, y1) = (Math.Min(_width, (int)Math.Ceiling(rect.End.X)), Math.Min(_height, (int)Math.Ceiling(rect.End.Y)));
        for (var y = y0; y < y1; y++)
        {
            for (var x = x0; x < x1; x++)
            {
                paint(x, y);
            }
        }
    }

    private void Blend(int x, int y, Color color, float coverage)
    {
        if (x < _clip.Position.X || y < _clip.Position.Y || x >= _clip.End.X || y >= _clip.End.Y)
        {
            return;
        }

        if (x < 0 || y < 0 || x >= _width || y >= _height)
        {
            return;
        }

        var alpha = color.A * coverage;
        if (alpha <= 0f)
        {
            return;
        }

        var at = ((y * _width) + x) * 4;
        _pixels[at] = (color.R * alpha) + (_pixels[at] * (1f - alpha));
        _pixels[at + 1] = (color.G * alpha) + (_pixels[at + 1] * (1f - alpha));
        _pixels[at + 2] = (color.B * alpha) + (_pixels[at + 2] * (1f - alpha));
        _pixels[at + 3] = alpha + (_pixels[at + 3] * (1f - alpha));
    }
}
