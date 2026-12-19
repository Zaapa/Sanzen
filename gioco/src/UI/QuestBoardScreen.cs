using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Localization;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Net.Protocol;
using Sanzen.Core.Rules.Characters;
using Sanzen.Core.Rules.Guild;
using Sanzen.Gameplay;
using Sanzen.Net;

namespace Sanzen.UI;

/// <summary>
/// La bacheca degli incarichi della gilda (SNZ-368, docs/BACHECA_QUEST.md §5): la bacheca stessa, una tavola di sughero in una cornice di legno,
/// coi fogli di pergamena appesi con la puntina, un po' storti e di misure diverse (<see cref="QuestNote"/>): l'icona del tipo, il titolo breve,
/// i sigilli di ceralacca della difficoltà e il timbro «Preso» o «Pronto». Sotto il puntatore o col focus un foglio si alza; un clic, Invio o A
/// lo staccano e lo portano davanti, grande, con la descrizione, l'obiettivo, il premio e «Prendi»; «Indietro» (o Esc, B) lo rimette sulla
/// bacheca. In alto, piccolo, «Presi 2/3». Sotto, i tasti disegnati come nel resto del gioco. La consegna non è qui: si parla con la segretaria
/// al bancone (il dialogo, <see cref="DialogueScreen.TurnIns"/>). Mostra il diario che dice chi decide (<see cref="MatchQuests"/>); prendere lo
/// chiede a lui. Nessuna regola qui: i fogli sono di <see cref="QuestSheet"/>.
/// </summary>
public partial class QuestBoardScreen : Control
{
    /// <summary>La scena della schermata.</summary>
    public const string Scene = "res://scenes/ui/quest_board_screen.tscn";

    private const string ErrorKeyPrefix = "error.";
    private const int Columns = 3;
    private static readonly StringName CancelAction = "ui_cancel";
    private static readonly StringName AcceptAction = "ui_accept";

    // Il sughero, la cornice di legno e il velo sotto il foglio in primo piano.
    private static readonly Color Cork = Color.FromHtml("#9a6c3f");
    private static readonly Color Wood = Color.FromHtml("#4e3220");
    private static readonly Color Veil = new(0.04f, 0.03f, 0.02f, 0.62f);

    // Di quanti gradi è storto un foglio e di quanto cambia la sua misura, uno dopo l'altro: la bacheca sembra appesa a mano.
    private static readonly float[] Tilts = [-2.5f, 1.8f, -1.2f, 2.6f, -2.0f, 1.1f, 2.2f, -1.6f, 0.8f];
    private static readonly Vector2[] Sizes = [new(420, 300), new(400, 320), new(440, 290), new(410, 310), new(430, 300), new(400, 290), new(420, 320), new(440, 300), new(410, 290)];

    private readonly List<QuestNote> _notes = [];
    private ContentDb? _content;
    private MatchQuests? _quests;
    private Func<ItemId, int>? _held;
    private Func<ControlDevice>? _device;
    private ControlDevice? _glyphDevice;
    private IReadOnlyList<QuestNotice> _shown = [];
    private QuestId? _opened;
    private QuestId? _lastOpened;
    private string? _message;
    private bool _waiting;

    /// <summary>I fogli mostrati, nell'ordine dei fogli.</summary>
    public IReadOnlyList<QuestNotice> Shown => _shown;

    /// <summary>I fogli sulla bacheca, nell'ordine di <see cref="Shown"/>.</summary>
    public IReadOnlyList<QuestNote> Notes => _notes;

    /// <summary>Il foglio staccato e in primo piano, o <c>null</c>.</summary>
    public QuestNotice? Opened => _opened is { } id ? _shown.FirstOrDefault(notice => notice.Quest.Id == id) : null;

    public Panel Board => GetNode<Panel>("Board");

    public Label TitleLabel => GetNode<Label>("Board/Title");

    public Label TakenLabel => GetNode<Label>("Board/Taken");

    public Control NoteArea => GetNode<Control>("Board/Notes");

    public Label EmptyLabel => GetNode<Label>("Board/Empty");

    /// <summary>I tasti disegnati in basso, coi loro testi brevi.</summary>
    public HBoxContainer KeyHints => GetNode<HBoxContainer>("Footer/Keys");

    /// <summary>Il foglio in primo piano, col velo sotto.</summary>
    public Control Detail => GetNode<Control>("Detail");

    public QuestPaper Sheet => GetNode<QuestPaper>("Detail/Sheet");

    public QuestKindIcon SheetIcon => GetNode<QuestKindIcon>("Detail/Sheet/Margin/Box/Head/Icon");

    public QuestSeals SheetSeals => GetNode<QuestSeals>("Detail/Sheet/Margin/Box/Head/Seals");

    public Label NameLabel => GetNode<Label>("Detail/Sheet/Margin/Box/Name");

    public Label DescriptionLabel => GetNode<Label>("Detail/Sheet/Margin/Box/Description");

    public Label GoalLabel => GetNode<Label>("Detail/Sheet/Margin/Box/Goal");

    public HBoxContainer RewardRow => GetNode<HBoxContainer>("Detail/Sheet/Margin/Box/Reward");

    public Button ActionButton => GetNode<Button>("Detail/Sheet/Margin/Box/Foot/Action");

    public Button BackButton => GetNode<Button>("Detail/Sheet/Margin/Box/Foot/Back");

    public QuestStamp SheetStamp => GetNode<QuestStamp>("Detail/Sheet/Margin/Box/Foot/Stamp");

    public Label MessageLabel => GetNode<Label>("Detail/Sheet/Margin/Box/Message");

    /// <summary>Collega la schermata alla bacheca della partita, allo zaino e al dispositivo usato per ultimo (per i tasti disegnati).</summary>
    public void Setup(ContentDb content, MatchQuests quests, Func<ItemId, int> held, Func<ControlDevice> device)
    {
        _content = content ?? throw new ArgumentNullException(nameof(content));
        _quests = quests ?? throw new ArgumentNullException(nameof(quests));
        _held = held ?? throw new ArgumentNullException(nameof(held));
        _device = device ?? throw new ArgumentNullException(nameof(device));
        quests.JournalChanged += OnJournal;
        quests.Answered += OnAnswered;
    }

    public override void _EnterTree() => Localization.LanguageChanged += OnLanguageChanged;

    public override void _ExitTree()
    {
        Localization.LanguageChanged -= OnLanguageChanged;
        if (_quests is { } quests)
        {
            quests.JournalChanged -= OnJournal;
            quests.Answered -= OnAnswered;
        }
    }

    public override void _Ready()
    {
        Visible = false;
        Board.AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = Cork,
            BorderColor = Wood,
            BorderWidthLeft = 22,
            BorderWidthRight = 22,
            BorderWidthTop = 22,
            BorderWidthBottom = 22,
            CornerRadiusTopLeft = 6,
            CornerRadiusTopRight = 6,
            CornerRadiusBottomLeft = 6,
            CornerRadiusBottomRight = 6,
            ShadowColor = new Color(0f, 0f, 0f, 0.45f),
            ShadowSize = 18,
        });
        GetNode<ColorRect>("Detail/Dim").Color = Veil;
        foreach (var label in new[] { NameLabel, DescriptionLabel, GoalLabel, GetNode<Label>("Detail/Sheet/Margin/Box/RewardTitle"), MessageLabel })
        {
            label.AddThemeColorOverride("font_color", QuestPaper.InkColor);
            label.AddThemeColorOverride("font_shadow_color", Colors.Transparent);
            label.AddThemeColorOverride("font_outline_color", Colors.Transparent);
        }

        Sheet.Pinned = false;
        Sheet.Tilt = -0.8f;
        ActionButton.Pressed += Take;
        BackButton.Pressed += Back;
        ActionButton.MouseEntered += ActionButton.GrabFocus;
        BackButton.MouseEntered += BackButton.GrabFocus;
    }

    public override void _Process(double delta)
    {
        if (Visible && _device?.Invoke() is { } device && device != _glyphDevice)
        {
            _glyphDevice = device;
            ShowKeys();
        }
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (!Visible || !@event.IsActionPressed(CancelAction))
        {
            return;
        }

        GetViewport().SetInputAsHandled();
        if (_opened is not null)
        {
            Back();
        }
        else
        {
            Close();
        }
    }

    /// <summary>Apre la bacheca, col focus sul primo foglio, e chiede a chi decide il diario di adesso.</summary>
    public void Open()
    {
        _message = null;
        _waiting = false;
        _opened = null;
        _lastOpened = null;
        Visible = true;
        // Da soli il diario arriva subito, dentro la richiesta; da client arriva dopo, e i fogli che nascono prendono il focus da sé.
        _quests?.RequestLook();
        Refresh();
        FocusBoard();
    }

    /// <summary>Chiude la bacheca e lascia il focus.</summary>
    public void Close()
    {
        if (GetViewport()?.GuiGetFocusOwner() is { } owner && IsAncestorOf(owner))
        {
            GetViewport().GuiReleaseFocus();
        }

        Visible = false;
        _waiting = false;
        _message = null;
        _opened = null;
    }

    /// <summary>Stacca il foglio di <paramref name="quest"/> e lo porta in primo piano.</summary>
    public void OpenNote(QuestId quest)
    {
        if (!_shown.Any(notice => notice.Quest.Id == quest))
        {
            return;
        }

        _opened = quest;
        _lastOpened = quest;
        _message = null;
        Refresh();
        if (ActionButton.Disabled)
        {
            BackButton.GrabFocus();
        }
        else
        {
            ActionButton.GrabFocus();
        }
    }

    /// <summary>Rimette il foglio in primo piano sulla bacheca, col focus su di lui.</summary>
    public void Back()
    {
        _opened = null;
        _message = null;
        Refresh();
        FocusBoard();
    }

    /// <summary>Lo zaino è cambiato: il conto delle raccolte si rilegge.</summary>
    public void OnInventoryChanged()
    {
        if (Visible)
        {
            Refresh();
        }
    }

    private void OnLanguageChanged()
    {
        _glyphDevice = null;
        Refresh();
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
        if (!Visible || answer.Act != QuestActs.Take)
        {
            return;
        }

        _waiting = false;
        _message = answer.Code is { } code ? Tr(ErrorKeyPrefix + code) : Tr("quest.board.taken");
        Refresh();
        if (_opened is not null)
        {
            BackButton.GrabFocus();
        }
    }

    // «Prendi» sul foglio in primo piano: decide chi decide.
    private void Take()
    {
        if (_quests is null || _waiting || Opened is not { CanTake: true } notice)
        {
            return;
        }

        _waiting = true;
        _message = null;
        _quests.RequestTake(notice.Quest.Id);
        Refresh();
    }

    private IReadOnlyList<QuestNotice> Notices() => _content is null || _quests?.Journal is not { } update || _held is null
        ? []
        : QuestSheet.Board(QuestDiaries.FromNet(update), _content, _quests.Difficulty, _held);

    private void Refresh()
    {
        if (!IsInsideTree())
        {
            return;
        }

        // Il focus è della bacheca (o di nessuno): se i fogli rinascono, torna sul foglio di prima.
        var hadFocus = Visible && _opened is null && (GetViewport().GuiGetFocusOwner() is not { } owner || IsAncestorOf(owner));
        _shown = Notices();
        if (_opened is { } opened && !_shown.Any(notice => notice.Quest.Id == opened))
        {
            _opened = null;
        }

        TitleLabel.Text = Tr("quest.board.title");
        var active = _quests?.Journal?.Active.Count ?? 0;
        TakenLabel.Text = _content is null ? string.Empty : TextTemplate.Fill(Tr("quest.board.active"), new Dictionary<string, string>
        {
            ["count"] = active.ToString(CultureInfo.InvariantCulture),
            ["most"] = _content.Parameters.Guild.ActivePerPlayer.ToString(CultureInfo.InvariantCulture),
        });
        EmptyLabel.Visible = _shown.Count == 0;
        PinNotes(hadFocus);
        ShowDetail(Opened);
        ShowKeys();
    }

    // I fogli sulla bacheca, tre per riga, ognuno un po' storto e di misura sua; rifatti solo se cambiano gli incarichi.
    private void PinNotes(bool hadFocus)
    {
        var same = _notes.Count == _shown.Count && _notes.Select(note => note.Quest).SequenceEqual(_shown.Select(notice => notice.Quest.Id));
        if (!same)
        {
            foreach (var old in _notes)
            {
                NoteArea.RemoveChild(old);
                old.QueueFree();
            }

            _notes.Clear();
            var area = NoteArea.Size == Vector2.Zero ? new Vector2(1472, 748) : NoteArea.Size;
            var rows = Math.Max(1, (_shown.Count + Columns - 1) / Columns);
            var cell = new Vector2(area.X / Columns, area.Y / Math.Max(2, rows));
            for (var index = 0; index < _shown.Count; index++)
            {
                var size = Sizes[index % Sizes.Length];
                var scale = Math.Min(1f, Math.Min((cell.X - 24f) / size.X, (cell.Y - 24f) / size.Y));
                var note = new QuestNote(_shown[index].Quest.Id)
                {
                    Size = size * scale,
                    Tilt = Tilts[index % Tilts.Length],
                };
                var column = index % Columns;
                var row = index / Columns;
                // Il foglio sta al centro della sua cella, spostato appena: non sono in fila col righello.
                var jitter = new Vector2(((index * 37) % 29) - 14, ((index * 23) % 19) - 9);
                note.Home = new Vector2((column * cell.X) + ((cell.X - note.Size.X) / 2f), (row * cell.Y) + ((cell.Y - note.Size.Y) / 2f)) + jitter;
                // Il bordo del focus è quello dei tasti del tema, color brace.
                note.AddThemeStyleboxOverride("focus", ActionButton.GetThemeStylebox("focus"));
                note.Opened += picked => OpenNote(picked.Quest);
                note.MouseEntered += note.GrabFocus;
                NoteArea.AddChild(note);
                _notes.Add(note);
            }

            // La croce e le frecce vanno da un foglio all'altro come sono appesi: tre per riga.
            for (var index = 0; index < _notes.Count; index++)
            {
                var note = _notes[index];
                NodePath Path(int other) => other >= 0 && other < _notes.Count ? note.GetPathTo(_notes[other]) : note.GetPathTo(note);
                note.FocusNeighborLeft = Path(index % Columns == 0 ? index : index - 1);
                note.FocusNeighborRight = Path(index % Columns == Columns - 1 || index + 1 >= _notes.Count ? index : index + 1);
                note.FocusNeighborTop = Path(index - Columns);
                note.FocusNeighborBottom = Path(index + Columns < _notes.Count ? index + Columns : index);
                note.FocusPrevious = Path(index - 1 < 0 ? index : index - 1);
                note.FocusNext = Path(index + 1 >= _notes.Count ? index : index + 1);
            }
        }

        var waiting = _opened is not null;
        for (var index = 0; index < _notes.Count; index++)
        {
            var notice = _shown[index];
            _notes[index].Fill(notice, Tr(ContentTextKeys.NameKey(ContentTextKeys.QuestType, notice.Quest.Id.Value)));
            _notes[index].FocusMode = waiting ? FocusModeEnum.None : FocusModeEnum.All;
        }

        if (!same && hadFocus)
        {
            FocusBoard();
        }
    }

    // Il focus sul foglio visto per ultimo, o sul primo.
    private void FocusBoard()
    {
        if (_opened is not null || _notes.Count == 0)
        {
            return;
        }

        (_notes.FirstOrDefault(note => note.Quest == _lastOpened) ?? _notes[0]).GrabFocus();
    }

    // I tasti disegnati, come il resto del gioco: il simbolo del tasto per il dispositivo usato per ultimo e una parola.
    private void ShowKeys()
    {
        var device = _device?.Invoke() ?? ControlDevice.KeyboardMouse;
        var keys = KeyHints;
        foreach (var old in keys.GetChildren())
        {
            keys.RemoveChild(old);
            old.QueueFree();
        }

        var accept = _opened is null ? "quest.hint.open" : Opened is { CanTake: true } ? "quest.board.take" : null;
        if (accept is not null)
        {
            AddKey(keys, AcceptAction, accept, device);
        }

        AddKey(keys, CancelAction, _opened is null ? "quest.close" : "quest.back", device);
    }

    private void AddKey(HBoxContainer keys, StringName action, string textKey, ControlDevice device)
    {
        var glyph = ControlScheme.Glyph(InputMapBindings.Of(action), device) switch
        {
            { IsTextKey: true } key => Tr(key.Value),
            { } literal => literal.Value,
            null => string.Empty,
        };
        keys.AddChild(new Label
        {
            Name = action + "Key",
            AutoTranslateMode = AutoTranslateModeEnum.Disabled,
            ThemeTypeVariation = "InviteKey",
            Text = glyph,
            SizeFlagsVertical = SizeFlags.ShrinkCenter,
            MouseFilter = MouseFilterEnum.Ignore,
        });
        keys.AddChild(new Label
        {
            Name = action + "Text",
            AutoTranslateMode = AutoTranslateModeEnum.Disabled,
            Text = Tr(textKey),
            SizeFlagsVertical = SizeFlags.ShrinkCenter,
            MouseFilter = MouseFilterEnum.Ignore,
        });
    }

    private void ShowDetail(QuestNotice? notice)
    {
        Detail.Visible = notice is not null;
        MessageLabel.Text = _message ?? string.Empty;
        MessageLabel.Visible = _message is not null;
        if (notice is null)
        {
            return;
        }

        var id = notice.Quest.Id.Value;
        SheetIcon.Kind = notice.Quest.Kind;
        SheetSeals.Count = notice.Quest.Stars;
        SheetStamp.Standing = notice.Standing;
        NameLabel.Text = Tr(ContentTextKeys.NameKey(ContentTextKeys.QuestType, id));
        DescriptionLabel.Text = Tr(ContentTextKeys.DescriptionKey(ContentTextKeys.QuestType, id));
        GoalLabel.Text = GoalText(notice);
        ShowReward(notice);
        foreach (var label in RewardRow.GetChildren().OfType<Label>())
        {
            label.AddThemeColorOverride("font_color", QuestPaper.InkColor);
            label.AddThemeColorOverride("font_shadow_color", Colors.Transparent);
        }

        ActionButton.Text = Tr(notice.Standing == QuestStanding.Free ? "quest.board.take" : "quest.board.taken_already");
        ActionButton.Disabled = _waiting || !notice.CanTake;
        ActionButton.Visible = notice.Standing == QuestStanding.Free;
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
