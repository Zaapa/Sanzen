using System;
using Godot;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Rules.Guild;

namespace Sanzen.UI;

/// <summary>
/// Un foglio della bacheca (SNZ-368): la carta (<see cref="QuestPaper"/>), l'icona del tipo d'incarico, il titolo breve, il timbro e i sigilli
/// della difficoltà. Si sceglie col puntatore o con la croce (il focus): sotto il puntatore o col focus si alza appena; un clic, Invio o A lo
/// staccano (<see cref="Opened"/>). Sta dove lo mette la bacheca (<see cref="Home"/>).
/// </summary>
public partial class QuestNote : QuestPaper
{
    private const float Rise = 10f;
    private static readonly StringName AcceptAction = "ui_accept";

    private Vector2 _home;
    private bool _hovered;

    public QuestNote(QuestId quest)
    {
        Quest = quest;
        Name = quest.Value;
        FocusMode = FocusModeEnum.All;
        MouseFilter = MouseFilterEnum.Stop;
        MouseDefaultCursorShape = CursorShape.PointingHand;
        var margin = new MarginContainer { Name = "Margin", MouseFilter = MouseFilterEnum.Ignore };
        margin.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        foreach (var (side, value) in new[] { ("margin_left", 26), ("margin_right", 26), ("margin_top", 34), ("margin_bottom", 18) })
        {
            margin.AddThemeConstantOverride(side, value);
        }

        var box = new VBoxContainer { Name = "Box", MouseFilter = MouseFilterEnum.Ignore };
        box.AddThemeConstantOverride("separation", 8);
        Icon = new QuestKindIcon { Name = "Icon", MouseFilter = MouseFilterEnum.Ignore };
        Title = InkLabel("Title", "ValueLabel");
        var bottom = new HBoxContainer { Name = "Bottom", MouseFilter = MouseFilterEnum.Ignore, SizeFlagsVertical = SizeFlags.ExpandFill, Alignment = BoxContainer.AlignmentMode.End };
        // Il timbro a sinistra, i sigilli in fondo a destra.
        Stamp = new QuestStamp { Name = "Stamp", MouseFilter = MouseFilterEnum.Ignore, SizeFlagsVertical = SizeFlags.ShrinkEnd };
        var gap = new Control { Name = "Gap", MouseFilter = MouseFilterEnum.Ignore, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        Seals = new QuestSeals { Name = "Seals", MouseFilter = MouseFilterEnum.Ignore, SizeFlagsVertical = SizeFlags.ShrinkEnd };
        bottom.AddChild(Stamp);
        bottom.AddChild(gap);
        bottom.AddChild(Seals);
        box.AddChild(Icon);
        box.AddChild(Title);
        box.AddChild(bottom);
        margin.AddChild(box);
        AddChild(margin);
        FocusEntered += Raise;
        FocusExited += Raise;
        MouseEntered += () =>
        {
            _hovered = true;
            Raise();
        };
        MouseExited += () =>
        {
            _hovered = false;
            Raise();
        };
    }

    /// <summary>L'incarico del foglio.</summary>
    public QuestId Quest { get; }

    public QuestKindIcon Icon { get; }

    public Label Title { get; }

    public QuestStamp Stamp { get; }

    public QuestSeals Seals { get; }

    /// <summary>Il foglio si stacca dalla bacheca: un clic, Invio o A.</summary>
    public event Action<QuestNote>? Opened;

    /// <summary>Dove sta il foglio non sollevato.</summary>
    public Vector2 Home
    {
        get => _home;
        set
        {
            _home = value;
            Raise();
        }
    }

    /// <summary>Mostra l'incarico: il tipo, il titolo, il timbro e i sigilli.</summary>
    public void Fill(QuestNotice notice, string title)
    {
        ArgumentNullException.ThrowIfNull(notice);
        Icon.Kind = notice.Quest.Kind;
        Title.Text = title;
        Stamp.Standing = notice.Standing;
        Seals.Count = notice.Quest.Stars;
    }

    public override void _GuiInput(InputEvent @event)
    {
        if (@event is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true }
            || (@event.IsActionPressed(AcceptAction) && !@event.IsEcho()))
        {
            AcceptEvent();
            Opened?.Invoke(this);
        }
    }

    // Sotto il puntatore o col focus il foglio si alza appena, e la sua ombra si allunga.
    private void Raise()
    {
        Lifted = _hovered || HasFocus();
        Position = _home - (Lifted ? new Vector2(0f, Rise) : Vector2.Zero);
        QueueRedraw();
    }
}
