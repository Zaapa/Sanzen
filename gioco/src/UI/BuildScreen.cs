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
using Sanzen.Core.Rules.Building;
using Sanzen.Gameplay;

namespace Sanzen.UI;

/// <summary>
/// La schermata della costruzione su un lotto libero (SNZ-26), nel tema «Forgia», come quella della lavorazione: le strutture che si possono
/// ancora costruire, dal registro nell'ordine del file (<see cref="BuildingRules.Choices"/>), ognuna col nome, il job di chi ci lavora e il
/// costo (quanti se ne hanno su quanti ne servono, monete comprese), e «Costruisci». Senza abbastanza, premerlo dice «Ti mancano: …» con ciò
/// che manca, e non chiede niente; se no chiede a <see cref="Work"/>: decide l'ospite (da soli, questo PC), e l'esito arriva a schermo quando
/// c'è. Una struttura costruita, da chiunque, non c'è più fra le scelte; un lotto costruito non ne ha più. Si chiude con Indietro (Esc, B) o
/// con «Chiudi». Nessuna regola qui: le chiede a <see cref="BuildingRules"/>.
/// </summary>
public partial class BuildScreen : PanelContainer
{
    private const string ErrorKeyPrefix = "error.";
    private const string StructureTextType = "structure";
    private static readonly StringName CancelAction = "ui_cancel";

    private BuildingRules? _building;
    private BuiltStructures? _built;
    private ContentDb? _content;
    private CarriedItems? _carried;
    private IStructureBuild? _work;
    private StructureId? _asked;
    private string? _message;

    /// <summary>Il lotto aperto; <c>null</c> a schermata chiusa.</summary>
    public string? PlotId { get; private set; }

    public Label TitleLabel => GetNode<Label>("Box/Title");

    public VBoxContainer ChoiceList => GetNode<VBoxContainer>("Box/Choices");

    /// <summary>Le strutture fra cui si sceglie, nell'ordine a schermo.</summary>
    public IReadOnlyList<StructureId> Choices => [.. ChoiceList.GetChildren().OfType<HBoxContainer>().Select(row => new StructureId(row.Name))];

    /// <summary>Il tasto «Costruisci» della struttura <paramref name="structure"/>, se è fra le scelte.</summary>
    public Button? BuildButtonOf(StructureId structure) => ChoiceList.GetNodeOrNull<Button>($"{structure.Value}/Build");

    /// <summary>Il costo di ogni scelta come è a schermo, una voce per oggetto, nell'ordine delle scelte.</summary>
    public IReadOnlyList<IReadOnlyList<string>> CostTexts =>
        [.. ChoiceList.GetChildren().OfType<HBoxContainer>().Select(row => (IReadOnlyList<string>)[.. row.GetNode("Text/Cost").GetChildren().OfType<Label>().Select(label => label.Text)])];

    /// <summary>«Hai già costruito tutto», quando non resta niente da scegliere.</summary>
    public Label EmptyLabel => GetNode<Label>("Box/Empty");

    public Label MessageLabel => GetNode<Label>("Box/Message");

    public Button CloseButton => GetNode<Button>("Box/Close");

    /// <summary>Chi decide la costruzione: l'ospite, o questo PC da soli.</summary>
    public IStructureBuild? Work
    {
        get => _work;
        set
        {
            if (_work is not null)
            {
                _work.Answered -= OnAnswered;
                _work.InventoryChanged -= Refresh;
            }

            _work = value;
            if (_work is not null)
            {
                _work.Answered += OnAnswered;
                _work.InventoryChanged += Refresh;
            }
        }
    }

    /// <summary>Le regole della costruzione, le strutture già costruite, i registri e ciò che il personaggio ha addosso.</summary>
    public void Setup(BuildingRules building, BuiltStructures built, ContentDb content, CarriedItems carried)
    {
        _building = building ?? throw new ArgumentNullException(nameof(building));
        _built = built ?? throw new ArgumentNullException(nameof(built));
        _content = content ?? throw new ArgumentNullException(nameof(content));
        _carried = carried ?? throw new ArgumentNullException(nameof(carried));
    }

    public override void _EnterTree() => Localization.LanguageChanged += Refresh;

    public override void _ExitTree()
    {
        Localization.LanguageChanged -= Refresh;
        Work = null;
    }

    public override void _Ready()
    {
        Visible = false;
        CloseButton.Pressed += Close;
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (Visible && @event.IsActionPressed(CancelAction))
        {
            GetViewport().SetInputAsHandled();
            Close();
        }
    }

    /// <summary>Apre la schermata sul lotto <paramref name="plotId"/>; il focus va sulla prima scelta.</summary>
    public void Open(string plotId)
    {
        if (_building is null || _carried is null)
        {
            return;
        }

        PlotId = plotId;
        _asked = null;
        _message = null;
        Visible = true;
        BuildRows();
        Refresh();
        (BuildButtons.FirstOrDefault() ?? CloseButton).GrabFocus();
    }

    /// <summary>Chiude la schermata e lascia il focus.</summary>
    public void Close()
    {
        if (GetViewport().GuiGetFocusOwner() is { } owner && IsAncestorOf(owner))
        {
            GetViewport().GuiReleaseFocus();
        }

        Visible = false;
        PlotId = null;
    }

    /// <summary>Le strutture sono cambiate (una costruita, da chiunque): la scelta si rifà.</summary>
    public void OnBuiltChanged()
    {
        if (Visible)
        {
            BuildRows();
            Refresh();
        }
    }

    private IEnumerable<Button> BuildButtons => ChoiceList.GetChildren().OfType<HBoxContainer>().Select(row => row.GetNode<Button>("Build"));

    // Sul lotto libero, ciò che non è ancora costruito; su un lotto costruito niente.
    private IReadOnlyList<StructureDef> Offered => PlotId is { } plot && _building is not null && _built is not null && _built.IsFree(plot) ? _building.Choices(_built) : [];

    private void BuildRows()
    {
        foreach (var row in ChoiceList.GetChildren())
        {
            ChoiceList.RemoveChild(row);
            row.QueueFree();
        }

        foreach (var structure in Offered)
        {
            var row = new HBoxContainer { Name = structure.Id.Value };
            row.AddThemeConstantOverride("separation", 16);
            var text = new VBoxContainer { Name = "Text", CustomMinimumSize = new Vector2(640, 0) };
            text.AddChild(new Label { Name = "Name", AutoTranslateMode = AutoTranslateModeEnum.Disabled, ThemeTypeVariation = "ValueLabel" });
            text.AddChild(new Label { Name = "Job", AutoTranslateMode = AutoTranslateModeEnum.Disabled, ThemeTypeVariation = "SmallLabel" });
            var cost = new HBoxContainer { Name = "Cost" };
            cost.AddThemeConstantOverride("separation", 16);
            foreach (var item in structure.Cost)
            {
                cost.AddChild(new Label { Name = item.ItemId.Value, AutoTranslateMode = AutoTranslateModeEnum.Disabled, ThemeTypeVariation = "SmallLabel" });
            }

            text.AddChild(cost);
            var build = new Button { Name = "Build", AutoTranslateMode = AutoTranslateModeEnum.Disabled, SizeFlagsVertical = SizeFlags.ShrinkCenter };
            var id = structure.Id;
            build.Pressed += () => Ask(id);
            row.AddChild(text);
            row.AddChild(build);
            ChoiceList.AddChild(row);
        }
    }

    private void Ask(StructureId structure)
    {
        if (_work is null || PlotId is not { } plot || _building is null || _carried is null || _content is null)
        {
            return;
        }

        // Senza abbastanza non si chiede niente: si dice che cosa manca.
        var missing = _building.Missing(_content.Structures.Get(structure), _carried.Inventory);
        if (missing.Count > 0)
        {
            _asked = null;
            _message = Fill("building.missing", ("items", string.Join(", ", missing.Select(item => Fill(
                "building.missing_item",
                ("item", Tr(ContentTextKeys.NameKey(ContentTextKeys.ItemType, item.ItemId.Value))),
                ("quantity", Number(item.Quantity)))))));
            Refresh();
            return;
        }

        _asked = structure;
        _message = null;
        _work.Build(plot, structure);
    }

    private void OnAnswered(string? code)
    {
        if (!Visible || _asked is not { } structure)
        {
            return;
        }

        // «Costruito» solo per una riuscita, che ha il suo codice: una risposta senza codice non dice niente.
        _message = code switch
        {
            IStructureBuild.Built => Fill("building.built", ("name", Tr(ContentTextKeys.NameKey(StructureTextType, structure.Value)))),
            null => null,
            _ => Tr(ErrorKeyPrefix + code),
        };
        _asked = null;
        BuildRows();
        Refresh();
    }

    private void Refresh()
    {
        if (!IsNodeReady() || !Visible || PlotId is null || _building is null || _carried is null || _content is null)
        {
            return;
        }

        TitleLabel.Text = Tr("building.title");
        var offered = Offered;
        var rows = ChoiceList.GetChildren().OfType<HBoxContainer>().ToList();
        for (var index = 0; index < rows.Count && index < offered.Count; index++)
        {
            var structure = offered[index];
            rows[index].GetNode<Label>("Text/Name").Text = Tr(ContentTextKeys.NameKey(StructureTextType, structure.Id.Value));
            rows[index].GetNode<Label>("Text/Job").Text = Fill("building.job", ("job", Tr(ContentTextKeys.NameKey(ContentTextKeys.JobType, structure.Job.Value))));
            foreach (var item in structure.Cost)
            {
                rows[index].GetNode<Label>($"Text/Cost/{item.ItemId.Value}").Text = Fill(
                    "building.cost_item",
                    ("item", Tr(ContentTextKeys.NameKey(ContentTextKeys.ItemType, item.ItemId.Value))),
                    ("have", Number(BuildingRules.Count(_carried.Inventory, item.ItemId))),
                    ("need", Number(item.Quantity)));
            }

            var build = rows[index].GetNode<Button>("Build");
            build.Text = Tr("building.build");
            build.Disabled = _asked is not null || _carried.Settling;
        }

        EmptyLabel.Text = rows.Count == 0 && _message is null ? Tr("building.nothing_left") : string.Empty;
        EmptyLabel.Visible = EmptyLabel.Text.Length > 0;
        CloseButton.Text = Tr("building.close");
        MessageLabel.Text = _message ?? string.Empty;
        if (GetViewport().GuiGetFocusOwner() is not { } focus || !IsAncestorOf(focus) || focus is Button { Disabled: true })
        {
            (BuildButtons.FirstOrDefault(button => !button.Disabled) ?? CloseButton).GrabFocus();
        }
    }

    private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);

    private string Fill(string key, params (string Name, string Value)[] values) =>
        TextTemplate.Fill(Tr(key), values.ToDictionary(value => value.Name, value => value.Value));
}
