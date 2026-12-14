using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Localization;
using Sanzen.Core.Save;
using Sanzen.Gameplay;

namespace Sanzen.UI;

/// <summary>
/// La creazione del personaggio (T-013, RF-10, RF-11), aperta da «Nuova partita»: il nome della partita e
/// quello del personaggio, poi razza, classe e job, ognuno una voce di <see cref="CharacterChoices"/> (i
/// registri, nell'ordine dei file) col nome e, per classi e job, la descrizione dalle chiavi ricavate.
/// All'apertura è scelta la prima voce di ogni elenco. «Crea» è attivo solo quando lo dice
/// <see cref="NewGame.CanCreate"/>, e manda l'intenzione <see cref="CreateRequested"/>: la partita la
/// crea chi ospita il menu. Nodo sottile: nessun elenco e nessuna regola qui.
/// Accanto, l'aspetto (SNZ-121): <see cref="AppearancePicker"/>.
/// I nomi si scrivono con la tastiera; col solo controller il campo si raggiunge, ma non c'è una
/// tastiera a schermo (dichiarato in T-013).
/// <para>T-011: per chi entra nella partita di un altro la stessa schermata, con <see cref="ForJoinedGame"/>:
/// senza il nome della partita (che c'è già), «Crea» chiede il personaggio all'ospite e «Esci dalla partita»
/// prende il posto di «Indietro».</para>
/// </summary>
public partial class CharacterCreationScreen : VBoxContainer, IMenuScreen
{
    private const string ErrorKeyPrefix = "error.";
    private const string CharacterNameTitleKey = "menu.create.character_name";
    private const string BackKey = "menu.common.back";
    private const string LeaveKey = "menu.create.leave";
    private const float OptionWidth = 256f;
    private static readonly StringName CancelAction = "ui_cancel";
    private static readonly StringName MenuAction = "menu_toggle";
    private static readonly StringName UpAction = "ui_up";
    private static readonly StringName DownAction = "ui_down";

    private readonly List<(CharacterChoice Choice, Button Button)> _races = [];
    private readonly List<(CharacterChoice Choice, Button Button)> _classes = [];
    private readonly List<(CharacterChoice Choice, Button Button)> _jobs = [];
    private CharacterChoices _choices = new([], [], []);
    private bool _forJoinedGame;

    public event Action? Closed;

    public event Action<NewGameRequest>? CreateRequested;

    /// <summary>
    /// La schermata è per chi entra nella partita di un altro (T-011): niente nome della partita, e
    /// «Esci dalla partita» al posto di «Indietro». Si decide prima che la schermata entri nell'albero.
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

    public LineEdit CampaignNameEdit => GetNode<LineEdit>("Columns/Form/CampaignName");

    public Label CampaignNameTitle => GetNode<Label>("Columns/Form/CampaignNameTitle");

    public LineEdit CharacterNameEdit => GetNode<LineEdit>("Columns/Form/CharacterName");

    public Label CharacterNameTitle => GetNode<Label>("Columns/Form/CharacterNameTitle");

    public HFlowContainer RaceList => GetNode<HFlowContainer>("Columns/Form/Races");

    public HFlowContainer ClassList => GetNode<HFlowContainer>("Columns/Form/Classes");

    public HFlowContainer JobList => GetNode<HFlowContainer>("Columns/Form/Jobs");

    /// <summary>L'aspetto, con l'anteprima (SNZ-121).</summary>
    public AppearancePicker Look => GetNode<AppearancePicker>("Columns/Look");

    public Label ErrorLabel => GetNode<Label>("Error");

    public Button BackButton => GetNode<Button>("Buttons/Back");

    public Button CreateButton => GetNode<Button>("Buttons/Create");

    /// <summary>I pulsanti delle razze, nell'ordine del registro.</summary>
    public IReadOnlyList<Button> RaceButtons => [.. _races.Select(option => option.Button)];

    /// <summary>I pulsanti delle classi, nell'ordine del registro.</summary>
    public IReadOnlyList<Button> ClassButtons => [.. _classes.Select(option => option.Button)];

    /// <summary>I pulsanti dei job, nell'ordine del registro.</summary>
    public IReadOnlyList<Button> JobButtons => [.. _jobs.Select(option => option.Button)];

    /// <summary>Le voci offerte, come le ha date <see cref="ShowChoices"/>.</summary>
    public CharacterChoices Choices => _choices;

    public override void _EnterTree() => Localization.LanguageChanged += RefreshTexts;

    public override void _ExitTree() => Localization.LanguageChanged -= RefreshTexts;

    public override void _Ready()
    {
        ApplyMode();
        RefreshTexts();
        CampaignNameEdit.TextChanged += text => Fit(CampaignNameEdit, NameText.RemoveInvisible(text));
        CharacterNameEdit.TextChanged += text => Fit(CharacterNameEdit, CharacterName.FitField(text));
        BackButton.Pressed += () => Closed?.Invoke();
        CreateButton.Pressed += RequestCreate;
        RefreshCreate();
    }

    // Il campo di testo tiene per sé su, giù e il primo «annulla» mentre si scrive: col controller o con la
    // tastiera si esce comunque al primo colpo, verso la voce prima o dopo, o indietro al menu come con B.
    // _Input arriva prima che il campo veda l'evento.
    public override void _Input(InputEvent @event)
    {
        if (!IsVisibleInTree() || GetViewport().GuiGetFocusOwner() is not LineEdit edit || !IsAncestorOf(edit))
        {
            return;
        }

        if (@event.IsActionPressed(CancelAction))
        {
            GetViewport().SetInputAsHandled();
            Closed?.Invoke();
            return;
        }

        // L'ordine del focus è quello della scena: il nome della partita, quello del personaggio, poi le razze.
        var next = @event.IsActionPressed(DownAction) ? edit.FindNextValidFocus()
            : @event.IsActionPressed(UpAction) ? edit.FindPrevValidFocus()
            : null;
        if (next is not null)
        {
            GetViewport().SetInputAsHandled();
            next.GrabFocus();
        }
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        // Sopra la partita di un altro anche Start chiude la schermata, come le altre in partita (SNZ-93).
        if (IsVisibleInTree() && (@event.IsActionPressed(CancelAction) || (ForJoinedGame && @event.IsActionPressed(MenuAction))))
        {
            GetViewport().SetInputAsHandled();
            Closed?.Invoke();
        }
    }

    /// <summary>Costruisce le voci dai registri; la prima di ogni elenco è già scelta. L'aspetto si sceglie se c'è chi veste.</summary>
    public void ShowChoices(CharacterChoices choices, Wardrobe? wardrobe)
    {
        Look.Setup(wardrobe);
        _choices = choices;
        Fill(RaceList, _races, choices.Races);
        Fill(ClassList, _classes, choices.Classes, Look.ShowClass);
        Fill(JobList, _jobs, choices.Jobs);
        RefreshCreate();
    }

    /// <summary>All'apertura la schermata ricomincia vuota, col focus sul nome della partita.</summary>
    public void FocusFirst()
    {
        CampaignNameEdit.Text = string.Empty;
        CharacterNameEdit.Text = string.Empty;
        foreach (var options in new[] { _races, _classes, _jobs })
        {
            if (options.Count > 0)
            {
                options[0].Button.ButtonPressed = true;
            }
        }

        Look.Restart();
        ShowError(null);
        RefreshCreate();
        (ForJoinedGame ? CharacterNameEdit : CampaignNameEdit).GrabFocus();
    }

    /// <summary>Mostra il motivo per cui la partita non si è creata (la chiave <c>error.&lt;codice&gt;</c>), o lo toglie.</summary>
    public void ShowError(string? errorCode)
    {
        ErrorLabel.Visible = errorCode is not null;
        ErrorLabel.Text = errorCode is null ? string.Empty : ErrorKeyPrefix + errorCode;
    }

    private static void Fill(HFlowContainer list, List<(CharacterChoice Choice, Button Button)> options, IReadOnlyList<CharacterChoice> choices, Action<string>? chosen = null)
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
            // Il pulsante e la descrizione portano le chiavi: si traducono da sole, anche cambiando lingua.
            var option = new VBoxContainer { CustomMinimumSize = new Vector2(OptionWidth, 0f) };
            var button = new Button { Text = choice.NameKey, ToggleMode = true, ButtonGroup = group };
            option.AddChild(button);
            if (chosen is not null)
            {
                button.Toggled += pressed =>
                {
                    if (pressed)
                    {
                        chosen(choice.Id);
                    }
                };
            }

            if (choice.DescriptionKey is { } descriptionKey)
            {
                option.AddChild(new Label { Text = descriptionKey, AutowrapMode = TextServer.AutowrapMode.WordSmart });
            }

            list.AddChild(option);
            options.Add((choice, button));
        }

        if (options.Count > 0)
        {
            options[0].Button.ButtonPressed = true;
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
            : NewGame.CanCreate(CampaignNameEdit.Text, CharacterNameEdit.Text, _choices);
        CreateButton.Disabled = !available;
        CreateButton.FocusMode = available ? FocusModeEnum.All : FocusModeEnum.None;
    }

    private void ApplyMode()
    {
        CampaignNameTitle.Visible = !ForJoinedGame;
        CampaignNameEdit.Visible = !ForJoinedGame;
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
            CampaignNameEdit.Text,
            CharacterNameEdit.Text,
            new RaceId(race),
            new ClassId(characterClass),
            new JobId(job),
            Look.Chosen));
    }
}
