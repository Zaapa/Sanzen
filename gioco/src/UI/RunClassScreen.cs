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
using Sanzen.Core.Rules.Characters;

namespace Sanzen.UI;

/// <summary>
/// La scelta della classe della run all'altare (SNZ-350, ND-08, ND-10, D-91), nel tema «Forgia», come la costruzione: si apre col portale della città,
/// prima di entrare nel dungeon. Una riga per ogni classe sbloccata del personaggio (<see cref="RunClassChoice.Options"/>, nell'ordine dei dati): il
/// nome, che si sceglie, la riga di descrizione della classe e le sue abilità sbloccate (<see cref="ClassLoadouts.Available"/>); la classe della run
/// di prima (<see cref="RunClassChoice.Proposed"/>) è già scelta, col segno «Ultima run», e ha il focus. «Entra» chiede la classe scelta
/// (<see cref="Confirmed"/>): decide chi decide, e col sì la schermata si chiude ed entra; col no dice il motivo e resta. «Annulla», Indietro (Esc, B)
/// chiudono senza entrare. Mouse e controller: ogni scelta è un tasto. Nessuna regola qui: le chiede a <see cref="RunClassChoice"/>.
/// </summary>
public partial class RunClassScreen : PanelContainer
{
    /// <summary>La scena della schermata.</summary>
    public const string Scene = "res://scenes/ui/run_class_screen.tscn";

    private const string ErrorKeyPrefix = "error.";
    private static readonly StringName CancelAction = "ui_cancel";

    private readonly ButtonGroup _group = new();
    private ContentDb? _content;
    private Func<ClassBook>? _book;
    private Func<ClassId>? _last;
    private Action? _enter;
    private ClassId? _asked;
    private string? _message;

    /// <summary>
    /// La classe scelta, che il giocatore conferma con «Entra»: decide chi decide. Chi la riceve risponde con <see cref="ShowAnswer"/> (o
    /// <see cref="ShowRefusal"/>, se non la chiede neanche).
    /// </summary>
    public event Action<ClassId>? Confirmed;

    public Label TitleLabel => GetNode<Label>("Box/Title");

    public VBoxContainer ChoiceList => GetNode<VBoxContainer>("Box/Choices");

    public Label MessageLabel => GetNode<Label>("Box/Message");

    public Button ConfirmButton => GetNode<Button>("Box/Buttons/Confirm");

    public Button CancelButton => GetNode<Button>("Box/Buttons/Cancel");

    /// <summary>Le classi fra cui si sceglie, nell'ordine a schermo.</summary>
    public IReadOnlyList<ClassId> Classes => [.. Rows.Select(row => new ClassId(row.Name))];

    /// <summary>La classe proposta, quella della run di prima se è ancora sbloccata; <c>null</c> a schermata chiusa.</summary>
    public ClassId? Proposed { get; private set; }

    /// <summary>La classe scelta adesso; <c>null</c> se non ce n'è.</summary>
    public ClassId? Selected => Rows.FirstOrDefault(row => row.GetNode<Button>("Pick").ButtonPressed) is { } row ? new ClassId(row.Name) : null;

    /// <summary>Il tasto che sceglie <paramref name="characterClass"/>, se è fra le classi.</summary>
    public Button? PickButtonOf(ClassId characterClass) => ChoiceList.GetNodeOrNull<Button>($"{characterClass.Value}/Pick");

    /// <summary>La riga di descrizione e quella delle abilità di <paramref name="characterClass"/>, come sono a schermo.</summary>
    public (string Description, string Abilities) TextsOf(ClassId characterClass) =>
        ChoiceList.GetNodeOrNull<Control>(characterClass.Value) is { } row
            ? (row.GetNode<Label>("Text/Description").Text, row.GetNode<Label>("Text/Abilities").Text)
            : (string.Empty, string.Empty);

    /// <summary>Se la riga di <paramref name="characterClass"/> ha il segno «Ultima run».</summary>
    public bool IsMarkedLast(ClassId characterClass) => ChoiceList.GetNodeOrNull<Label>($"{characterClass.Value}/Text/Last") is { Visible: true };

    private IEnumerable<HBoxContainer> Rows => ChoiceList.GetChildren().OfType<HBoxContainer>();

    /// <summary>I dati, il libro delle classi del personaggio di questo PC e la classe della sua ultima run.</summary>
    public void Setup(ContentDb content, Func<ClassBook> book, Func<ClassId> last)
    {
        _content = content ?? throw new ArgumentNullException(nameof(content));
        _book = book ?? throw new ArgumentNullException(nameof(book));
        _last = last ?? throw new ArgumentNullException(nameof(last));
    }

    public override void _EnterTree() => Localization.LanguageChanged += Refresh;

    public override void _ExitTree() => Localization.LanguageChanged -= Refresh;

    public override void _Ready()
    {
        Visible = false;
        ConfirmButton.Pressed += Confirm;
        CancelButton.Pressed += Close;
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (Visible && @event.IsActionPressed(CancelAction))
        {
            GetViewport().SetInputAsHandled();
            Close();
        }
    }

    /// <summary>
    /// Apre la scelta sulle classi sbloccate del personaggio, con quella della run di prima scelta e col focus; confermata e accettata,
    /// <paramref name="enter"/> porta nel dungeon.
    /// </summary>
    public void Open(Action enter)
    {
        if (_content is null || _book is null || _last is null)
        {
            return;
        }

        _enter = enter ?? throw new ArgumentNullException(nameof(enter));
        (_asked, _message) = (null, null);
        var options = RunClassChoice.Options(_book(), _content.Classes.All);
        Proposed = RunClassChoice.Proposed(options, _last());
        Visible = true;
        BuildRows(options);
        if (Proposed is { } proposed && PickButtonOf(proposed) is { } pick)
        {
            pick.ButtonPressed = true;
            pick.GrabFocus();
        }
        else
        {
            CancelButton.GrabFocus();
        }

        Refresh();
    }

    /// <summary>Chiude la schermata senza entrare e lascia il focus.</summary>
    public void Close()
    {
        if (GetViewport().GuiGetFocusOwner() is { } owner && IsAncestorOf(owner))
        {
            GetViewport().GuiReleaseFocus();
        }

        Visible = false;
        (_enter, _asked, Proposed) = (null, null, null);
    }

    /// <summary>
    /// La risposta di chi decide alla classe chiesta da qui: col sì la schermata si chiude ed entra nel dungeon; col no dice il motivo e resta aperta.
    /// Una risposta che non è per la classe chiesta non cambia niente.
    /// </summary>
    public void ShowAnswer(RunClassAnswer answer)
    {
        ArgumentNullException.ThrowIfNull(answer);
        if (!Visible || _asked is not { } asked || asked.Value != answer.Class)
        {
            return;
        }

        if (answer.Code is { } code)
        {
            ShowRefusal(code);
            return;
        }

        var enter = _enter;
        Close();
        enter?.Invoke();
    }

    /// <summary>La classe non si chiede: il motivo (<c>error.&lt;codice&gt;</c>) a schermo, e si sceglie di nuovo.</summary>
    public void ShowRefusal(string code)
    {
        (_asked, _message) = (null, Tr(ErrorKeyPrefix + code));
        Refresh();
    }

    private void Confirm()
    {
        if (_asked is not null || Selected is not { } chosen)
        {
            return;
        }

        (_asked, _message) = (chosen, null);
        Refresh();
        Confirmed?.Invoke(chosen);
    }

    private void BuildRows(IReadOnlyList<ClassDef> options)
    {
        foreach (var row in ChoiceList.GetChildren())
        {
            ChoiceList.RemoveChild(row);
            row.QueueFree();
        }

        foreach (var option in options)
        {
            var row = new HBoxContainer { Name = option.Id.Value };
            row.AddThemeConstantOverride("separation", 16);
            var pick = new Button
            {
                Name = "Pick",
                ToggleMode = true,
                ButtonGroup = _group,
                AutoTranslateMode = AutoTranslateModeEnum.Disabled,
                CustomMinimumSize = new Vector2(220, 0),
                SizeFlagsVertical = SizeFlags.ShrinkCenter,
            };
            pick.Toggled += _ => Refresh();
            var text = new VBoxContainer { Name = "Text", CustomMinimumSize = new Vector2(640, 0) };
            text.AddChild(new Label { Name = "Last", AutoTranslateMode = AutoTranslateModeEnum.Disabled, ThemeTypeVariation = "SmallLabel", Visible = option.Id == Proposed });
            text.AddChild(new Label { Name = "Description", AutoTranslateMode = AutoTranslateModeEnum.Disabled, ThemeTypeVariation = "ValueLabel", AutowrapMode = TextServer.AutowrapMode.WordSmart });
            text.AddChild(new Label { Name = "Abilities", AutoTranslateMode = AutoTranslateModeEnum.Disabled, ThemeTypeVariation = "SmallLabel", AutowrapMode = TextServer.AutowrapMode.WordSmart });
            row.AddChild(pick);
            row.AddChild(text);
            ChoiceList.AddChild(row);
        }
    }

    private void Refresh()
    {
        if (!IsNodeReady() || !Visible || _content is null || _book is null)
        {
            return;
        }

        TitleLabel.Text = Tr("run_class.title");
        var book = _book();
        foreach (var row in Rows)
        {
            var id = new ClassId(row.Name);
            if (!_content.Classes.TryGet(id, out var characterClass))
            {
                continue;
            }

            var pick = row.GetNode<Button>("Pick");
            pick.Text = Tr(ContentTextKeys.NameKey(ContentTextKeys.ClassType, id.Value));
            pick.Disabled = _asked is not null;
            row.GetNode<Label>("Text/Last").Text = Tr("run_class.last");
            row.GetNode<Label>("Text/Description").Text = Tr(ContentTextKeys.DescriptionKey(ContentTextKeys.ClassType, id.Value));
            var abilities = ClassLoadouts.Available(book, characterClass);
            var names = abilities.Count == 0
                ? Tr("run_class.no_abilities")
                : string.Join(", ", abilities.Select(ability => Tr(ContentTextKeys.NameKey(ContentTextKeys.AbilityType, ability.Value))));
            row.GetNode<Label>("Text/Abilities").Text = Fill("run_class.abilities", ("abilities", names));
        }

        ConfirmButton.Text = Tr(_asked is null ? "run_class.confirm" : "run_class.waiting");
        ConfirmButton.Disabled = _asked is not null || Selected is null;
        CancelButton.Text = Tr("run_class.cancel");
        MessageLabel.Text = _message ?? string.Empty;
    }

    private string Fill(string key, params (string Name, string Value)[] values) =>
        TextTemplate.Fill(Tr(key), values.ToDictionary(value => value.Name, value => value.Value));
}
