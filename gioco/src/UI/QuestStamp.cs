using System.Collections.Generic;
using Godot;
using Sanzen.Core.Rules.Guild;

namespace Sanzen.UI;

/// <summary>
/// Il timbro su un foglio della bacheca (SNZ-368): «Preso» rosso per un incarico preso, «Pronto» verde per uno da consegnare, «Fatto» bruno per
/// uno consegnato; su un foglio libero non c'è. Il riquadro è disegnato, la parola è il testo del timbro.
/// </summary>
public partial class QuestStamp : Control, IPaintedShapes
{
    private const float Line = 4f;
    private static readonly Color TakenInk = Color.FromHtml("#a3352b");
    private static readonly Color ReadyInk = Color.FromHtml("#2f7d3a");
    private static readonly Color DoneInk = Color.FromHtml("#6b5a45");

    private QuestStanding _standing;
    private Label? _word;

    /// <summary>A che punto è l'incarico: libero non ha timbro.</summary>
    public QuestStanding Standing
    {
        get => _standing;
        set
        {
            _standing = value;
            Refresh();
        }
    }

    /// <summary>La parola del timbro.</summary>
    public Label Word => _word ??= MakeWord();

    /// <summary>Il colore del timbro.</summary>
    public Color Ink => _standing switch
    {
        QuestStanding.Ready => ReadyInk,
        QuestStanding.Done => DoneInk,
        _ => TakenInk,
    };

    public override void _EnterTree() => Boot.Localization.LanguageChanged += Refresh;

    public override void _ExitTree() => Boot.Localization.LanguageChanged -= Refresh;

    public override void _Ready() => Refresh();

    public IReadOnlyList<PaintedShape> Shapes()
    {
        if (_standing == QuestStanding.Free)
        {
            return [];
        }

        var shapes = new List<PaintedShape>(4);
        foreach (var band in ShapeKit.Border(ShapeKit.Rect(Vector2.Zero, Size), Line))
        {
            shapes.Add(new PaintedShape(band, Ink));
        }

        return shapes;
    }

    public override void _Draw() => ShapeKit.Draw(this, Shapes());

    private Label MakeWord()
    {
        var word = new Label
        {
            Name = "Word",
            AutoTranslateMode = AutoTranslateModeEnum.Disabled,
            ThemeTypeVariation = "SubheaderLabel",
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        word.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        word.AddThemeColorOverride("font_shadow_color", Colors.Transparent);
        AddChild(word);
        return word;
    }

    private void Refresh()
    {
        Visible = _standing != QuestStanding.Free;
        Word.Text = _standing switch
        {
            QuestStanding.Ready => Tr("quest.stamp.ready"),
            QuestStanding.Done => Tr("quest.stamp.done"),
            QuestStanding.Taken => Tr("quest.stamp.taken"),
            _ => string.Empty,
        };
        Word.AddThemeColorOverride("font_color", Ink);
        CustomMinimumSize = new Vector2(Word.GetMinimumSize().X + 28f, 50f);
        QueueRedraw();
    }
}
