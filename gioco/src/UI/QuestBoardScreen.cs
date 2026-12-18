using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Localization;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Net.Protocol;
using Sanzen.Core.Rules.Guild;
using Sanzen.Gameplay;
using Sanzen.Net;

namespace Sanzen.UI;

/// <summary>Che cosa si fa nella schermata della bacheca (SNZ-368).</summary>
public enum QuestScreenMode
{
    /// <summary>Alla bacheca: si leggono gli annunci e si prendono.</summary>
    Board,

    /// <summary>Al bancone della segretaria: si consegnano le quest prese e si ritira il premio.</summary>
    Desk,
}

/// <summary>
/// La schermata della bacheca degli incarichi e del bancone della gilda (SNZ-368, docs/BACHECA_QUEST.md §1 e §7 Q-5), una sola, nel tema «Forgia».
/// Si apre con E sulla bacheca (<see cref="QuestScreenMode.Board"/>: gli annunci della settimana del personaggio) o sul bancone
/// (<see cref="QuestScreenMode.Desk"/>: le quest prese). A sinistra l'elenco, a destra l'annuncio scelto: le stelle, il nome, la descrizione, che
/// cosa chiede col conto, il premio e un tasto, «Prendi» o «Consegna», acceso solo quando si può (<see cref="QuestSheet"/>). Mouse, tastiera
/// (frecce, Invio, Esc) e controller (croce, A, B). Prendere e consegnare li chiede a chi decide (<see cref="MatchQuests"/>): fino alla risposta
/// il tasto è spento, e il no arriva col suo motivo. Aperta tiene il focus, quindi il personaggio sta fermo. Nessuna regola qui.
/// </summary>
public partial class QuestBoardScreen : PanelContainer
{
    /// <summary>La scena della schermata.</summary>
    public const string Scene = "res://scenes/ui/quest_board_screen.tscn";

    private const string ErrorKeyPrefix = "error.";
    private static readonly StringName CancelAction = "ui_cancel";

    private readonly List<Button> _buttons = [];
    private ContentDb? _content;
    private MatchQuests? _quests;
    private Func<ItemId, int>? _held;
    private IReadOnlyList<QuestNotice> _shown = [];
    private QuestId? _selected;
    private string? _message;
    private bool _waiting;

    /// <summary>Alla bacheca o al bancone.</summary>
    public QuestScreenMode Mode { get; private set; }

    /// <summary>Gli annunci (o le quest prese, al bancone) mostrati, nell'ordine a schermo.</summary>
    public IReadOnlyList<QuestNotice> Shown => _shown;

    /// <summary>L'annuncio scelto, di cui si vede il dettaglio; <c>null</c> se non ce n'è.</summary>
    public QuestNotice? Selected => _shown.FirstOrDefault(notice => notice.Quest.Id == _selected);

    /// <summary>I tasti dell'elenco, uno per annuncio, nell'ordine a schermo.</summary>
    public IReadOnlyList<Button> NoticeButtons => _buttons;

    public Label TitleLabel => GetNode<Label>("Box/Header/Title");

    public Label TakenLabel => GetNode<Label>("Box/Header/Taken");

    public VBoxContainer NoticeList => GetNode<VBoxContainer>("Box/Body/Notices");

    public Label EmptyLabel => GetNode<Label>("Box/Body/Notices/Empty");

    public VBoxContainer Detail => GetNode<VBoxContainer>("Box/Body/Detail");

    public QuestStars Stars => GetNode<QuestStars>("Box/Body/Detail/Stars");

    public Label NameLabel => GetNode<Label>("Box/Body/Detail/Name");

    public Label DescriptionLabel => GetNode<Label>("Box/Body/Detail/Description");

    public Label GoalLabel => GetNode<Label>("Box/Body/Detail/Goal");

    public HBoxContainer RewardRow => GetNode<HBoxContainer>("Box/Body/Detail/Reward");

    public Button ActionButton => GetNode<Button>("Box/Body/Detail/Action");

    public Label MessageLabel => GetNode<Label>("Box/Body/Detail/Message");

    public Button CloseButton => GetNode<Button>("Box/Footer/Close");

    /// <summary>I dati, la bacheca in partita e quanti oggetti di un tipo ha lo zaino di chi gioca (per le raccolte).</summary>
    public void Setup(ContentDb content, MatchQuests quests, Func<ItemId, int> held)
    {
        _content = content ?? throw new ArgumentNullException(nameof(content));
        _quests = quests ?? throw new ArgumentNullException(nameof(quests));
        _held = held ?? throw new ArgumentNullException(nameof(held));
        quests.JournalChanged += OnJournal;
        quests.Answered += OnAnswered;
    }

    public override void _EnterTree() => Localization.LanguageChanged += Refresh;

    public override void _ExitTree()
    {
        Localization.LanguageChanged -= Refresh;
        if (_quests is { } quests)
        {
            quests.JournalChanged -= OnJournal;
            quests.Answered -= OnAnswered;
        }
    }

    public override void _Ready()
    {
        Visible = false;
        ActionButton.Pressed += Act;
        CloseButton.Pressed += Close;
        ActionButton.MouseEntered += ActionButton.GrabFocus;
        CloseButton.MouseEntered += CloseButton.GrabFocus;
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (!Visible || !@event.IsActionPressed(CancelAction))
        {
            return;
        }

        GetViewport().SetInputAsHandled();
        Close();
    }

    /// <summary>Apre la schermata nel modo <paramref name="mode"/>, col focus sul primo annuncio, e chiede a chi decide il diario di adesso.</summary>
    public void Open(QuestScreenMode mode)
    {
        Mode = mode;
        _message = null;
        _waiting = false;
        _selected = null;
        Visible = true;
        // Da soli il diario arriva subito, dentro la richiesta; da client arriva dopo, e l'elenco che nasce prende il focus da sé.
        _quests?.RequestLook();
        Refresh();
        FocusSelected();
    }

    /// <summary>Chiude la schermata e lascia il focus.</summary>
    public void Close()
    {
        if (GetViewport()?.GuiGetFocusOwner() is { } owner && IsAncestorOf(owner))
        {
            GetViewport().GuiReleaseFocus();
        }

        Visible = false;
        _waiting = false;
        _message = null;
    }

    /// <summary>Lo zaino è cambiato: il conto delle raccolte si rilegge.</summary>
    public void OnInventoryChanged()
    {
        if (Visible)
        {
            Refresh();
        }
    }

    private void OnJournal(QuestJournalUpdate update)
    {
        if (Visible)
        {
            Refresh();
        }
    }

    private void OnAnswered(QuestAnswer answer)
    {
        if (!Visible)
        {
            return;
        }

        _waiting = false;
        _message = answer.Code is { } code ? Tr(ErrorKeyPrefix + code)
            : answer.Act == QuestActs.TurnIn ? TextTemplate.Fill(Tr("quest.desk.paid"), new Dictionary<string, string> { ["coins"] = answer.Coins.ToString(System.Globalization.CultureInfo.InvariantCulture) })
            : Tr("quest.board.taken");
        Refresh();
        FocusSelected();
    }

    // Il tasto del dettaglio: prende alla bacheca, consegna al bancone. Decide chi decide.
    private void Act()
    {
        if (_quests is null || _waiting || Selected is not { } notice || !CanAct(notice))
        {
            return;
        }

        _waiting = true;
        _message = null;
        if (Mode == QuestScreenMode.Board)
        {
            _quests.RequestTake(notice.Quest.Id);
        }
        else
        {
            _quests.RequestTurnIn(notice.Quest.Id);
        }

        Refresh();
    }

    private bool CanAct(QuestNotice notice) => Mode == QuestScreenMode.Board ? notice.CanTake : notice.Standing == QuestStanding.Ready;

    private IReadOnlyList<QuestNotice> Notices()
    {
        if (_content is null || _quests?.Journal is not { } update || _held is null)
        {
            return [];
        }

        var journal = QuestDiaries.FromNet(update);
        return Mode == QuestScreenMode.Board
            ? QuestSheet.Board(journal, _content, _quests.Difficulty, _held)
            : QuestSheet.Active(journal, _content, _quests.Difficulty, _held);
    }

    private void Refresh()
    {
        if (!IsInsideTree())
        {
            return;
        }

        // Il focus è della schermata (o di nessuno): se l'elenco rinasce, torna sull'annuncio scelto.
        var hadFocus = Visible && (GetViewport().GuiGetFocusOwner() is not { } owner || IsAncestorOf(owner));
        _shown = Notices();
        if (_selected is null || !_shown.Any(notice => notice.Quest.Id == _selected))
        {
            _selected = _shown.FirstOrDefault()?.Quest.Id;
        }

        TitleLabel.Text = Tr(Mode == QuestScreenMode.Board ? "quest.board.title" : "quest.desk.title");
        var active = _quests?.Journal?.Active.Count ?? 0;
        TakenLabel.Text = _content is null ? string.Empty : TextTemplate.Fill(Tr("quest.board.active"), new Dictionary<string, string>
        {
            ["count"] = active.ToString(System.Globalization.CultureInfo.InvariantCulture),
            ["most"] = _content.Parameters.Guild.ActivePerPlayer.ToString(System.Globalization.CultureInfo.InvariantCulture),
        });
        RebuildButtons(hadFocus);
        EmptyLabel.Text = Tr(Mode == QuestScreenMode.Board ? "quest.board.empty" : "quest.desk.empty");
        EmptyLabel.Visible = _shown.Count == 0;
        ShowDetail(Selected);
        CloseButton.Text = Tr("quest.close");
    }

    private void RebuildButtons(bool hadFocus)
    {
        var same = _buttons.Count == _shown.Count && _buttons.Select(button => button.Name.ToString()).SequenceEqual(_shown.Select(notice => notice.Quest.Id.Value));
        if (!same)
        {
            foreach (var old in _buttons)
            {
                NoticeList.RemoveChild(old);
                old.QueueFree();
            }

            _buttons.Clear();
            foreach (var notice in _shown)
            {
                _buttons.Add(NewButton(notice.Quest.Id));
            }
        }

        for (var index = 0; index < _buttons.Count; index++)
        {
            var notice = _shown[index];
            var button = _buttons[index];
            button.Text = Tr(ContentTextKeys.NameKey(ContentTextKeys.QuestType, notice.Quest.Id.Value));
            var state = button.GetNode<Label>("Tags/State");
            state.Text = StateText(notice);
            button.GetNode<QuestStars>("Tags/Stars").Count = notice.Quest.Stars;
        }

        if (!same && hadFocus)
        {
            FocusSelected();
        }
    }

    private Button NewButton(QuestId id)
    {
        var button = new Button
        {
            Name = id.Value,
            AutoTranslateMode = AutoTranslateModeEnum.Disabled,
            Alignment = HorizontalAlignment.Left,
            FocusMode = FocusModeEnum.All,
            ClipText = true,
            CustomMinimumSize = new Vector2(0, 64),
        };
        var tags = new HBoxContainer { Name = "Tags", MouseFilter = MouseFilterEnum.Ignore, Alignment = BoxContainer.AlignmentMode.End };
        tags.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        tags.OffsetRight = -20;
        tags.AddThemeConstantOverride("separation", 14);
        var state = new Label { Name = "State", AutoTranslateMode = AutoTranslateModeEnum.Disabled, ThemeTypeVariation = "SmallLabel", VerticalAlignment = VerticalAlignment.Center, MouseFilter = MouseFilterEnum.Ignore };
        state.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        var stars = new QuestStars { Name = "Stars", MouseFilter = MouseFilterEnum.Ignore, SizeFlagsVertical = SizeFlags.ShrinkCenter };
        tags.AddChild(state);
        tags.AddChild(stars);
        button.AddChild(tags);
        button.FocusEntered += () => Select(id);
        button.MouseEntered += button.GrabFocus;
        button.Pressed += () =>
        {
            Select(id);
            if (!ActionButton.Disabled)
            {
                ActionButton.GrabFocus();
            }
        };
        NoticeList.AddChild(button);
        return button;
    }

    private void Select(QuestId id)
    {
        if (_selected == id)
        {
            return;
        }

        _selected = id;
        _message = null;
        ShowDetail(Selected);
    }

    private void FocusSelected()
    {
        var index = _shown.ToList().FindIndex(notice => notice.Quest.Id == _selected);
        if (index >= 0 && index < _buttons.Count)
        {
            _buttons[index].GrabFocus();
        }
        else
        {
            CloseButton.GrabFocus();
        }
    }

    private string StateText(QuestNotice notice) => notice.Standing switch
    {
        QuestStanding.Taken => Count(notice),
        QuestStanding.Ready => Tr("quest.state.ready"),
        QuestStanding.Done => Tr("quest.state.done"),
        _ => string.Empty,
    };

    private static string Count(QuestNotice notice) => $"{notice.Count}/{notice.Goal}";

    private void ShowDetail(QuestNotice? notice)
    {
        Detail.Visible = notice is not null;
        MessageLabel.Text = _message ?? string.Empty;
        MessageLabel.Visible = _message is not null;
        if (notice is null)
        {
            // Al bancone vuoto resta il messaggio del premio appena ritirato, sotto l'elenco.
            EmptyLabel.Text = _message is null ? EmptyLabel.Text : $"{EmptyLabel.Text}\n{_message}";
            return;
        }

        var id = notice.Quest.Id.Value;
        Stars.Count = notice.Quest.Stars;
        NameLabel.Text = Tr(ContentTextKeys.NameKey(ContentTextKeys.QuestType, id));
        DescriptionLabel.Text = Tr(ContentTextKeys.DescriptionKey(ContentTextKeys.QuestType, id));
        GoalLabel.Text = GoalText(notice);
        ShowReward(notice);
        ActionButton.Text = Tr(Mode == QuestScreenMode.Desk ? "quest.desk.turn_in" : notice.Standing switch
        {
            QuestStanding.Free => "quest.board.take",
            QuestStanding.Done => "quest.state.done",
            _ => "quest.board.taken_already",
        });
        ActionButton.Disabled = _waiting || !CanAct(notice);
    }

    private string GoalText(QuestNotice notice)
    {
        var quest = notice.Quest;
        var goal = quest.Goal;
        var values = new Dictionary<string, string>
        {
            ["count"] = notice.Count.ToString(System.Globalization.CultureInfo.InvariantCulture),
            ["goal"] = notice.Goal.ToString(System.Globalization.CultureInfo.InvariantCulture),
            ["floor"] = goal.Floor.ToString(System.Globalization.CultureInfo.InvariantCulture),
        };
        if (goal.SpeciesId is { } species)
        {
            values["species"] = Tr(ContentTextKeys.NameKey("species", species.Value));
        }

        if (goal.ItemId is { } item)
        {
            values["item"] = ItemText.Name(item);
        }

        if (quest.Floors is { Count: 2 } floors)
        {
            values["from"] = floors[0].ToString(System.Globalization.CultureInfo.InvariantCulture);
            values["to"] = floors[1].ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        var key = quest.Kind switch
        {
            QuestKind.Hunt when quest.Floors is { Count: 2 } => "quest.goal.hunt_floors",
            QuestKind.Hunt => "quest.goal.hunt",
            QuestKind.Deliver => "quest.goal.deliver",
            QuestKind.ReachFloor => "quest.goal.reach_floor",
            _ => "quest.goal.defeat_boss",
        };
        return TextTemplate.Fill(Tr(key), values);
    }

    private void ShowReward(QuestNotice notice)
    {
        foreach (var old in RewardRow.GetChildren())
        {
            RewardRow.RemoveChild(old);
            old.QueueFree();
        }

        if (_content is null)
        {
            return;
        }

        AddReward(new ItemId(_content.Parameters.Guild.CoinItem), notice.Coins.ToString(System.Globalization.CultureInfo.InvariantCulture));
        foreach (var item in notice.Quest.Reward.Items)
        {
            AddReward(item.ItemId, $"×{item.Count}");
        }

        if (notice.Quest.Reward.ClassPoints > 0)
        {
            RewardRow.AddChild(new Label
            {
                AutoTranslateMode = AutoTranslateModeEnum.Disabled,
                ThemeTypeVariation = "ValueLabel",
                SizeFlagsVertical = SizeFlags.ShrinkCenter,
                Text = TextTemplate.Fill(Tr("quest.reward.class_points"), new Dictionary<string, string> { ["points"] = notice.Quest.Reward.ClassPoints.ToString(System.Globalization.CultureInfo.InvariantCulture) }),
            });
        }
    }

    private void AddReward(ItemId item, string amount)
    {
        RewardRow.AddChild(new TextureRect
        {
            Texture = ItemIcon.Of(item),
            CustomMinimumSize = new Vector2(48, 48),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            TooltipText = ItemText.Name(item),
        });
        RewardRow.AddChild(new Label
        {
            AutoTranslateMode = AutoTranslateModeEnum.Disabled,
            ThemeTypeVariation = "ValueLabel",
            SizeFlagsVertical = SizeFlags.ShrinkCenter,
            Text = amount,
        });
    }
}
