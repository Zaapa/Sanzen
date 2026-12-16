using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Localization;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Save;
using Sanzen.Gameplay;

namespace Sanzen.UI;

/// <summary>
/// La schermata del personaggio (T-013, RF-10, RF-11; a tutto schermo con le schede da SNZ-195), il secondo passo di «Nuova
/// partita» dopo il salvataggio (<see cref="NewGameScreen"/>, che le dà <see cref="CampaignName"/>). Il nome del personaggio sta
/// sopra le schede di <see cref="CreationTabs"/>: razza e classe, corpo e viso, capelli, vestiti; accanto, il personaggio grande
/// che cambia subito (<see cref="AppearancePicker"/>). Razze, classi e job sono riquadri (<see cref="ChoiceCard"/>) col nome e la
/// descrizione dai registri, nell'ordine dei file; all'apertura è scelta la prima voce di ogni elenco. LB e RB del controller (Q
/// ed E della tastiera, quando non si scrive il nome) cambiano scheda, e il focus va alla prima voce della scheda.
/// «Crea» è attivo solo quando lo dice <see cref="NewGame.CanCreate"/>, e manda l'intenzione <see cref="CreateRequested"/>: la
/// partita la crea chi ospita il menu. Nodo sottile: nessun elenco e nessuna regola qui.
/// I nomi si scrivono con la tastiera; col solo controller il campo si raggiunge, ma non c'è una tastiera a schermo (T-013).
/// <para>T-011: per chi entra nella partita di un altro la stessa schermata, con <see cref="ForJoinedGame"/>: la partita c'è già,
/// «Crea» chiede il personaggio all'ospite e «Esci dalla partita» prende il posto di «Indietro».</para>
/// </summary>
public partial class CharacterCreationScreen : PanelContainer, IMenuScreen
{
    private const string ErrorKeyPrefix = "error.";
    private const string CharacterNameTitleKey = "menu.create.character_name";
    private const string BackKey = "menu.common.back";
    private const string LeaveKey = "menu.create.leave";
    private const string ChoiceCardScene = "res://scenes/ui/choice_card.tscn";
    private static readonly StringName CancelAction = "ui_cancel";
    private static readonly StringName MenuAction = "menu_toggle";
    private static readonly StringName UpAction = "ui_up";
    private static readonly StringName DownAction = "ui_down";
    private static readonly StringName PreviousTabAction = "menu_tab_previous";
    private static readonly StringName NextTabAction = "menu_tab_next";

    private readonly List<(CharacterChoice Choice, Button Button)> _races = [];
    private readonly List<(CharacterChoice Choice, Button Button)> _classes = [];
    private readonly List<(CharacterChoice Choice, Button Button)> _jobs = [];
    private CharacterChoices _choices = new([], [], []);
    private bool _forJoinedGame;
    private string _campaignName = string.Empty;

    public event Action? Closed;

    public event Action<NewGameRequest>? CreateRequested;

    /// <summary>
    /// La schermata è per chi entra nella partita di un altro (T-011): niente partita da creare, e «Esci dalla partita» al posto
    /// di «Indietro». Si decide prima che la schermata entri nell'albero.
    /// </summary>
    public bool ForJoinedGame
    {
        get => _forJoinedGame;
        set
        {
            _forJoinedGame = value;
            if (IsInsideTree())
            {
                ApplyMode();
            }
        }
    }

    /// <summary>Il nome della partita, scelto nel passo del salvataggio; con «Crea» va nella partita nuova.</summary>
    public string CampaignName
    {
        get => _campaignName;
        set
        {
            _campaignName = value ?? string.Empty;
            if (IsInsideTree())
            {
                RefreshCreate();
            }
        }
    }

    public LineEdit CharacterNameEdit => GetNode<LineEdit>("Margin/Rows/Columns/Form/CharacterName");

    public Label CharacterNameTitle => GetNode<Label>("Margin/Rows/Columns/Form/CharacterNameTitle");

    /// <summary>Le schede, nell'ordine di <see cref="CreationTabs.All"/>.</summary>
    public TabContainer Tabs => GetNode<TabContainer>("Margin/Rows/Columns/Form/Tabs");

    public HFlowContainer RaceList => GetNode<HFlowContainer>("Margin/Rows/Columns/Form/Tabs/Lineage/List/Races");

    public HFlowContainer ClassList => GetNode<HFlowContainer>("Margin/Rows/Columns/Form/Tabs/Lineage/List/Classes");

    public HFlowContainer JobList => GetNode<HFlowContainer>("Margin/Rows/Columns/Form/Tabs/Lineage/List/Jobs");

    /// <summary>L'aspetto, col personaggio grande (SNZ-121).</summary>
    public AppearancePicker Look => GetNode<AppearancePicker>("Margin/Rows/Columns/Look");

    public Label ErrorLabel => GetNode<Label>("Margin/Rows/Error");

    /// <summary>La descrizione intera del riquadro col focus o sotto il mouse, sotto le schede: nel riquadro può finire coi puntini.</summary>
    public Label Detail => GetNode<Label>("Margin/Rows/Columns/Form/Detail");

    public Button BackButton => GetNode<Button>("Margin/Rows/Buttons/Back");

    public Button CreateButton => GetNode<Button>("Margin/Rows/Buttons/Create");

    /// <summary>La scheda aperta.</summary>
    public CreationTab CurrentTab => CreationTabs.All[Tabs.CurrentTab];

    /// <summary>I riquadri delle razze, nell'ordine del registro.</summary>
    public IReadOnlyList<Button> RaceButtons => [.. _races.Select(option => option.Button)];

    /// <summary>I riquadri delle classi, nell'ordine del registro.</summary>
    public IReadOnlyList<Button> ClassButtons => [.. _classes.Select(option => option.Button)];

    /// <summary>I riquadri dei job, nell'ordine del registro.</summary>
    public IReadOnlyList<Button> JobButtons => [.. _jobs.Select(option => option.Button)];

    /// <summary>Le voci offerte, come le ha date <see cref="ShowChoices"/>.</summary>
    public CharacterChoices Choices => _choices;

    public override void _EnterTree() => Localization.LanguageChanged += RefreshTexts;

    public override void _ExitTree() => Localization.LanguageChanged -= RefreshTexts;

    public override void _Ready()
    {
        Tabs.TabFocusMode = FocusModeEnum.None;
        foreach (var tab in CreationTabs.All)
        {
            Tabs.SetTabTitle((int)tab, TabTitleKey(tab));
        }

        Tabs.TabChanged += _ =>
        {
            Detail.Text = string.Empty;
            KeepFocusInView();
        };
        ApplyMode();
        RefreshTexts();
        CharacterNameEdit.TextChanged += text => Fit(CharacterNameEdit, CharacterName.FitField(text));
        BackButton.Pressed += () => Closed?.Invoke();
        CreateButton.Pressed += RequestCreate;
        RefreshCreate();
    }

    // Il campo di testo tiene per sé su, giù e il primo «annulla» mentre si scrive: col controller o con la
    // tastiera si esce comunque al primo colpo, verso la voce prima o dopo, o indietro come con B.
    // _Input arriva prima che il campo veda l'evento.
    public override void _Input(InputEvent @event)
    {
        if (!IsVisibleInTree())
        {
            return;
        }

        if (GetViewport().GuiGetFocusOwner() is not LineEdit edit || !IsAncestorOf(edit))
        {
            if ((@event.IsActionPressed(DownAction, allowEcho: true) || @event.IsActionPressed(UpAction, allowEcho: true))
                && MoveInTab(@event.IsActionPressed(DownAction, allowEcho: true)))
            {
                GetViewport().SetInputAsHandled();
            }

            return;
        }

        if (@event.IsActionPressed(CancelAction))
        {
            GetViewport().SetInputAsHandled();
            Closed?.Invoke();
            return;
        }

        // L'ordine del focus è quello della scena: il nome del personaggio, poi la scheda aperta.
        var next = @event.IsActionPressed(DownAction) ? edit.FindNextValidFocus()
            : @event.IsActionPressed(UpAction) ? edit.FindPrevValidFocus()
            : null;
        if (next is not null)
        {
            GetViewport().SetInputAsHandled();
            next.GrabFocus();
        }
    }

    // Q ed E scritti nel nome li tiene il campo: qui arrivano solo fuori dal campo, e LB e RB sempre.
    public override void _UnhandledInput(InputEvent @event)
    {
        if (!IsVisibleInTree())
        {
            return;
        }

        if (@event.IsActionPressed(PreviousTabAction) || @event.IsActionPressed(NextTabAction))
        {
            GetViewport().SetInputAsHandled();
            ShowTab(CreationTabs.Step(CurrentTab, @event.IsActionPressed(NextTabAction) ? 1 : -1));
            return;
        }

        // Sopra la partita di un altro anche Start chiude la schermata, come le altre in partita (SNZ-93).
        if (@event.IsActionPressed(CancelAction) || (ForJoinedGame && @event.IsActionPressed(MenuAction)))
        {
            GetViewport().SetInputAsHandled();
            Closed?.Invoke();
        }
    }

    /// <summary>Costruisce le voci dai registri; la prima di ogni elenco è già scelta. L'aspetto si sceglie se c'è chi veste.</summary>
    public void ShowChoices(CharacterChoices choices, Wardrobe? wardrobe)
    {
        Look.Setup(wardrobe, tab => TabList(tab));
        foreach (var tab in CreationTabs.All.Where(tab => CreationTabs.SlotsOf(tab).Count > 0))
        {
            Tabs.SetTabHidden((int)tab, wardrobe is null);
        }

        _choices = choices;
        Fill(RaceList, _races, choices.Races);
        Fill(ClassList, _classes, choices.Classes, Look.ShowClass);
        Fill(JobList, _jobs, choices.Jobs);
        RefreshCreate();
    }

    /// <summary>Si ricomincia da capo: nome vuoto, la prima voce di ogni elenco, l'aspetto di partenza, la prima scheda.</summary>
    public void Restart()
    {
        CharacterNameEdit.Text = string.Empty;
        foreach (var options in new[] { _races, _classes, _jobs })
        {
            if (options.Count > 0)
            {
                options[0].Button.ButtonPressed = true;
            }
        }

        Look.Restart();
        Tabs.CurrentTab = (int)CreationTab.Lineage;
        ShowError(null);
        RefreshCreate();
    }

    /// <summary>Il focus sul nome del personaggio, il primo campo della schermata.</summary>
    public void FocusFirst() => CharacterNameEdit.GrabFocus();

    /// <summary>Apre la scheda <paramref name="tab"/>, col focus sulla sua prima voce.</summary>
    public void ShowTab(CreationTab tab)
    {
        Tabs.CurrentTab = (int)tab;
        FirstIn(TabList(tab))?.GrabFocus();
    }

    /// <summary>Mostra il motivo per cui il personaggio non si è creato (la chiave <c>error.&lt;codice&gt;</c>), o lo toglie.</summary>
    public void ShowError(string? errorCode)
    {
        ErrorLabel.Visible = errorCode is not null;
        ErrorLabel.Text = errorCode is null ? string.Empty : ErrorKeyPrefix + errorCode;
    }

    /// <summary>Il contenitore delle voci di una scheda.</summary>
    public Container TabList(CreationTab tab) => Tabs.GetChild<Control>((int)tab).GetNode<Container>("List");

    private static string TabTitleKey(CreationTab tab) => tab switch
    {
        CreationTab.Lineage => "menu.create.tab_lineage",
        CreationTab.BodyAndFace => "menu.create.tab_body",
        CreationTab.Hair => "menu.create.tab_hair",
        _ => "menu.create.tab_clothes",
    };

    private static Control? FirstIn(Node root) => Focusable(root).FirstOrDefault();

    private void Fill(HFlowContainer list, List<(CharacterChoice Choice, Button Button)> options, IReadOnlyList<CharacterChoice> choices, Action<string>? chosen = null)
    {
        foreach (var child in list.GetChildren())
        {
            list.RemoveChild(child);
            child.QueueFree();
        }

        options.Clear();
        var group = new ButtonGroup();
        foreach (var choice in choices)
        {
            // Il riquadro porta le chiavi: si traduce da solo, anche cambiando lingua.
            var card = GameScenes.Instantiate<ChoiceCard>(ChoiceCardScene);
            card.ButtonGroup = group;
            list.AddChild(card);
            card.SetTexts(choice.NameKey, choice.DescriptionKey);
            card.FocusEntered += () => Detail.Text = choice.DescriptionKey ?? string.Empty;
            card.MouseEntered += () => Detail.Text = choice.DescriptionKey ?? string.Empty;
            if (chosen is not null)
            {
                card.Toggled += pressed =>
                {
                    if (pressed)
                    {
                        chosen(choice.Id);
                    }
                };
            }

            options.Add((choice, card));
        }

        if (options.Count > 0)
        {
            options[0].Button.ButtonPressed = true;
        }
    }

    // Su e giù dentro una scheda vanno alla riga di voci prima o dopo, anche quella che lo scorrimento della scheda nasconde
    // ancora: il motore cerca solo fra ciò che si vede, e la scheda poi scorre fin lì. Dalla prima e dall'ultima riga si esce
    // come sempre, verso il nome o i pulsanti.
    private bool MoveInTab(bool down)
    {
        var list = TabList(CurrentTab);
        if (GetViewport().GuiGetFocusOwner() is not { } owner || !list.IsAncestorOf(owner))
        {
            return false;
        }

        var lines = Focusable(list).GroupBy(control => Mathf.RoundToInt(control.GetGlobalRect().Position.Y)).OrderBy(line => line.Key).ToList();
        var at = lines.FindIndex(line => line.Contains(owner));
        var target = at + (down ? 1 : -1);
        if (at < 0 || target < 0 || target >= lines.Count)
        {
            return false;
        }

        var x = owner.GetGlobalRect().GetCenter().X;
        lines[target].MinBy(control => Math.Abs(control.GetGlobalRect().GetCenter().X - x))!.GrabFocus();
        return true;
    }

    private static IEnumerable<Control> Focusable(Node root)
    {
        foreach (var child in root.GetChildren())
        {
            if (child is Control { Visible: true } control)
            {
                if (control.FocusMode == FocusModeEnum.All && control is not BaseButton { Disabled: true })
                {
                    yield return control;
                }

                foreach (var inner in Focusable(control))
                {
                    yield return inner;
                }
            }
        }
    }

    // Cambiando scheda col mouse, il focus che stava nella scheda di prima andrebbe perso: passa alla nuova.
    private void KeepFocusInView()
    {
        if (GetViewport()?.GuiGetFocusOwner() is not { } owner || !owner.IsVisibleInTree())
        {
            FirstIn(TabList(CurrentTab))?.GrabFocus();
        }
    }

    private static string? Selected(List<(CharacterChoice Choice, Button Button)> options) =>
        options.FirstOrDefault(option => option.Button.ButtonPressed).Choice?.Id;

    // Il limite del nome viene da Sanzen.Core, e il testo lo riceve col marcatore {max}.
    private void RefreshTexts() =>
        CharacterNameTitle.Text = TextTemplate.Fill(Tr(CharacterNameTitleKey), new Dictionary<string, string>
        {
            ["max"] = CharacterName.MaxLength.ToString(CultureInfo.InvariantCulture),
        });

    // Il campo filtra mentre si scrive (o si incolla) con la regola di Sanzen.Core: il limite vale sul nome
    // che si salverà. Cambiare il testo da qui non fa ripartire TextChanged.
    private void Fit(LineEdit edit, string fitted)
    {
        if (edit.Text != fitted)
        {
            var caret = edit.CaretColumn;
            edit.Text = fitted;
            edit.CaretColumn = Math.Min(caret, fitted.EnumerateRunes().Count());
        }

        RefreshCreate();
    }

    private void RefreshCreate()
    {
        var available = ForJoinedGame
            ? NewGame.CanCreateCharacter(CharacterNameEdit.Text, _choices)
            : NewGame.CanCreate(CampaignName, CharacterNameEdit.Text, _choices);
        CreateButton.Disabled = !available;
        CreateButton.FocusMode = available ? FocusModeEnum.All : FocusModeEnum.None;
    }

    private void ApplyMode()
    {
        BackButton.Text = ForJoinedGame ? LeaveKey : BackKey;
        RefreshCreate();
    }

    private void RequestCreate()
    {
        var race = Selected(_races);
        var characterClass = Selected(_classes);
        var job = Selected(_jobs);
        if (CreateButton.Disabled || race is null || characterClass is null || job is null)
        {
            return;
        }

        CreateRequested?.Invoke(new NewGameRequest(
            CampaignName,
            CharacterNameEdit.Text,
            new RaceId(race),
            new ClassId(characterClass),
            new JobId(job),
            Look.Chosen));
    }
}
