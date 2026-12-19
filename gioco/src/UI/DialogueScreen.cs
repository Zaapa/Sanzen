using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Localization;
using Sanzen.Core.Rules.Dialogue;

namespace Sanzen.UI;

/// <summary>
/// La finestra dei dialoghi degli NPC (SNZ-308), una sola per tutti, nel tema «Forgia»: in basso al centro, il nome di chi parla, la
/// sua battuta e le scelte che per chi parla adesso si vedono (<see cref="DialogueRules"/>), una per riga. Si apre con E sull'NPC
/// (l'interazione chiama <see cref="Open"/>); si sceglie col mouse, con le frecce e Invio o con la croce e A; si chiude con Esc o B, o
/// con una scelta che finisce il dialogo. La scelta la decide <see cref="Talk"/> (da soli questo PC, in gruppo l'ospite): fino alla
/// risposta le scelte sono spente. Gli effetti che arrivano li fa <see cref="DialogueEffects"/>. Aperta tiene il focus, quindi il
/// personaggio sta fermo, ma il gioco non si ferma. Nessuna regola qui.
/// </summary>
public partial class DialogueScreen : PanelContainer
{
    private const string ErrorKeyPrefix = "error.";
    private static readonly StringName CancelAction = "ui_cancel";

    private DialogueRules? _rules;
    private Func<DialogueFacts>? _facts;
    private DialogueEffects? _effects;
    private DialogueView? _view;
    private string? _message;
    private bool _waiting;
    private IQuestTurnIns? _turnIns;
    private IReadOnlyList<QuestId> _turnInShown = [];

    /// <summary>Chi decide le scelte; senza, le decide questo PC.</summary>
    public IDialogueTalk? Talk { get; set; }

    /// <summary>
    /// Gli incarichi della gilda da consegnare (SNZ-368): su un nodo con <see cref="DialogueView.TurnInNext"/> ognuno pronto è una scelta in più,
    /// «Ho finito: …», prima di quelle dei dati; senza, quei nodi mostrano solo le scelte dei dati.
    /// </summary>
    public IQuestTurnIns? TurnIns
    {
        get => _turnIns;
        set
        {
            if (_turnIns is { } old)
            {
                old.TurnedIn -= OnTurnedIn;
                old.Changed -= OnTurnInsChanged;
            }

            _turnIns = value;
            if (value is not null)
            {
                value.TurnedIn += OnTurnedIn;
                value.Changed += OnTurnInsChanged;
            }
        }
    }

    /// <summary>Il prefisso del nome dei tasti degli incarichi da consegnare, seguito dall'ID dell'incarico.</summary>
    public const string TurnInPrefix = "turn_in_";

    /// <summary>Il nodo mostrato; <c>null</c> a finestra chiusa.</summary>
    public DialogueView? View => _view;

    public Label SpeakerLabel => GetNode<Label>("Box/Speaker");

    public Label LineLabel => GetNode<Label>("Box/Line");

    public Label MessageLabel => GetNode<Label>("Box/Message");

    public VBoxContainer ChoiceList => GetNode<VBoxContainer>("Box/Choices");

    /// <summary>I tasti delle scelte, nell'ordine a schermo.</summary>
    public IReadOnlyList<Button> ChoiceButtons => [.. ChoiceList.GetChildren().OfType<Button>().Where(button => !button.IsQueuedForDeletion())];

    /// <summary>Le regole dei dialoghi, i fatti di chi parla su questo PC e i gestori degli effetti.</summary>
    public void Setup(DialogueRules rules, Func<DialogueFacts> facts, DialogueEffects effects)
    {
        _rules = rules ?? throw new ArgumentNullException(nameof(rules));
        _facts = facts ?? throw new ArgumentNullException(nameof(facts));
        _effects = effects ?? throw new ArgumentNullException(nameof(effects));
    }

    public override void _EnterTree() => Localization.LanguageChanged += Refresh;

    public override void _ExitTree()
    {
        Localization.LanguageChanged -= Refresh;
        TurnIns = null;
    }

    public override void _Ready() => Visible = false;

    public override void _UnhandledInput(InputEvent @event)
    {
        if (!Visible || !@event.IsActionPressed(CancelAction))
        {
            return;
        }

        GetViewport().SetInputAsHandled();
        Close();
    }

    /// <summary>
    /// Apre il dialogo dell'NPC <paramref name="npc"/> dalla sua apertura che vale adesso, col focus sulla prima scelta. Falso, e niente
    /// si apre, se l'NPC non ha un dialogo.
    /// </summary>
    public bool Open(string npc)
    {
        if (_rules is null || _facts is null || npc is null)
        {
            return false;
        }

        var opened = _rules.Open(new DialogueId(npc), _facts());
        if (!opened.IsSuccess)
        {
            return false;
        }

        Visible = true;
        Show(opened.Value, null);
        return true;
    }

    /// <summary>Sceglie <paramref name="choice"/> nel nodo mostrato, come un clic sul suo tasto.</summary>
    public void Choose(string choice)
    {
        if (_view is not { } view || _waiting || _rules is null || _facts is null)
        {
            return;
        }

        _waiting = true;
        Refresh();
        var talk = Talk ?? new LocalDialogueTalk(_rules, _facts);
        talk.Choose(view.Npc, view.Node, choice, answer => OnAnswered(view, answer));
    }

    /// <summary>Chiude la finestra e lascia il focus.</summary>
    public void Close()
    {
        if (GetViewport()?.GuiGetFocusOwner() is { } owner && IsAncestorOf(owner))
        {
            GetViewport().GuiReleaseFocus();
        }

        Visible = false;
        _view = null;
        _waiting = false;
        _message = null;
    }

    // SNZ-368: la consegna di un incarico la decide chi decide la bacheca; fino alla risposta le scelte sono spente.
    private void TurnIn(QuestId quest)
    {
        if (_view is null || _waiting || _turnIns is null)
        {
            return;
        }

        _waiting = true;
        Refresh();
        _turnIns.TurnIn(quest);
    }

    private void OnTurnedIn(QuestId quest, string? code, int coins)
    {
        if (!IsInstanceValid(this) || !Visible || _view is not { TurnInNext: { } thanks } view || !_waiting || _rules is null || _facts is null)
        {
            return;
        }

        _waiting = false;
        if (code is not null)
        {
            Show(view, Tr(ErrorKeyPrefix + code));
            return;
        }

        var paid = TextTemplate.Fill(Tr("quest.desk.paid"), new Dictionary<string, string> { ["coins"] = coins.ToString(System.Globalization.CultureInfo.InvariantCulture) });
        var next = _rules.Show(view.Npc, thanks, _facts());
        if (next.IsSuccess)
        {
            Show(next.Value, paid);
        }
        else
        {
            Show(view, paid);
        }
    }

    // Il diario o lo zaino sono cambiati: il nodo mostrato si rifà coi fatti di adesso (gli incarichi pronti e le scelte che dipendono da loro).
    private void OnTurnInsChanged()
    {
        if (!IsInstanceValid(this) || !Visible || _waiting || _view is not { } view || _rules is null || _facts is null)
        {
            return;
        }

        var again = _rules.Show(view.Npc, view.Node, _facts());
        if (again.IsSuccess)
        {
            Show(again.Value, _message);
        }
    }

    private void OnAnswered(DialogueView asked, DialogueAnswer answer)
    {
        // Una risposta che arriva a finestra chiusa, o su un altro nodo, non riapre niente.
        if (!IsInstanceValid(this) || _view != asked)
        {
            return;
        }

        _waiting = false;
        if (answer.ErrorCode is { } code)
        {
            Show(asked, Tr(ErrorKeyPrefix + code));
            return;
        }

        if (answer.Next is { } next)
        {
            Show(next, null);
        }
        else
        {
            Close();
        }

        _effects?.Apply(asked.Npc, answer.Effects);
    }

    private void Show(DialogueView view, string? message)
    {
        _view = view;
        _message = message;
        foreach (var old in ChoiceButtons)
        {
            ChoiceList.RemoveChild(old);
            old.QueueFree();
        }

        // SNZ-368: gli incarichi pronti, prima delle scelte dei dati.
        _turnInShown = view.TurnInNext is not null && _turnIns is { } turnIns ? [.. turnIns.Ready().Select(notice => notice.Quest.Id)] : [];
        foreach (var quest in _turnInShown)
        {
            var button = new Button
            {
                Name = TurnInPrefix + quest.Value,
                AutoTranslateMode = AutoTranslateModeEnum.Disabled,
                Alignment = HorizontalAlignment.Left,
                FocusMode = FocusModeEnum.All,
            };
            button.Pressed += () => TurnIn(quest);
            button.MouseEntered += button.GrabFocus;
            ChoiceList.AddChild(button);
        }

        foreach (var option in view.Choices)
        {
            var button = new Button
            {
                Name = option.Id,
                AutoTranslateMode = AutoTranslateModeEnum.Disabled,
                Alignment = HorizontalAlignment.Left,
                FocusMode = FocusModeEnum.All,
            };
            var id = option.Id;
            button.Pressed += () => Choose(id);
            button.MouseEntered += button.GrabFocus;
            ChoiceList.AddChild(button);
        }

        Refresh();
        ChoiceButtons.FirstOrDefault()?.GrabFocus();
    }

    private void Refresh()
    {
        if (_view is not { } view)
        {
            return;
        }

        SpeakerLabel.Text = Tr(ContentTextKeys.NameKey(ContentTextKeys.MerchantType, view.Npc.Value));
        LineLabel.Text = Tr(view.LineKey);
        MessageLabel.Text = _message ?? string.Empty;
        MessageLabel.Visible = _message is not null;
        var buttons = ChoiceButtons;
        var line = Tr("quest.desk.turn_in_line");
        for (var index = 0; index < buttons.Count && index < _turnInShown.Count; index++)
        {
            var name = Tr(ContentTextKeys.NameKey(ContentTextKeys.QuestType, _turnInShown[index].Value));
            buttons[index].Text = TextTemplate.Fill(line, new Dictionary<string, string> { ["name"] = name });
            buttons[index].Disabled = _waiting;
        }

        for (var index = _turnInShown.Count; index < buttons.Count && index - _turnInShown.Count < view.Choices.Count; index++)
        {
            buttons[index].Text = Tr(view.Choices[index - _turnInShown.Count].TextKey);
            buttons[index].Disabled = _waiting;
        }
    }
}
