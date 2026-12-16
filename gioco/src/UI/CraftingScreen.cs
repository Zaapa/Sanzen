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
using Sanzen.Core.Rules.Crafting;
using Sanzen.Gameplay;

namespace Sanzen.UI;

/// <summary>
/// La schermata minima della lavorazione (SNZ-27), nel tema «Forgia»: per la struttura aperta le sue ricette, dal registro filtrato per
/// <c>structureId</c> (<see cref="CraftingRules.RecipesAt"/>), ognuna col nome e coi materiali (quanti se ne hanno su quanti ne servono), e
/// «Lavora». Chi non ha il job delle ricette vede «Serve il job …», col nome del job scritto nei dati, e niente si lavora. Lavorare passa
/// da <see cref="Work"/>: decide l'ospite (da soli, questo PC), e l'esito arriva a schermo quando c'è. Si chiude con Indietro (Esc, B) o
/// con «Chiudi». Aperta tiene il focus, quindi il personaggio sta fermo, ma il gioco non si ferma. Nessuna regola qui: le chiede a
/// <see cref="CraftingRules"/>. La schermata completa, coi materiali in icone e la chiusura allontanandosi, è di SNZ-29.
/// </summary>
public partial class CraftingScreen : PanelContainer
{
    private const string ErrorKeyPrefix = "error.";
    private const string RecipeTextType = "recipe";
    private const string StructureTextType = "structure";
    private static readonly StringName CancelAction = "ui_cancel";

    private CraftingRules? _crafting;
    private ContentDb? _content;
    private CarriedItems? _carried;
    private IRecipeWork? _work;
    private RecipeId? _asked;
    private string? _message;

    /// <summary>La struttura aperta; <c>null</c> a schermata chiusa.</summary>
    public StructureId? Structure { get; private set; }

    public Label TitleLabel => GetNode<Label>("Box/Title");

    /// <summary>«Serve il job …», per chi non ha il job delle ricette; vuoto per chi ce l'ha.</summary>
    public Label JobLabel => GetNode<Label>("Box/Job");

    public VBoxContainer RecipeList => GetNode<VBoxContainer>("Box/Recipes");

    /// <summary>Il tasto «Lavora» di ogni ricetta, nell'ordine delle ricette.</summary>
    public IReadOnlyList<Button> CraftButtons => [.. RecipeList.GetChildren().OfType<HBoxContainer>().Select(row => row.GetNode<Button>("Craft"))];

    /// <summary>Il tasto «Lavora» della ricetta <paramref name="recipe"/>, se la struttura aperta ce l'ha.</summary>
    public Button? CraftButtonOf(RecipeId recipe) => RecipeList.GetNodeOrNull<Button>($"{recipe.Value}/Craft");

    /// <summary>I materiali di ogni ricetta come sono a schermo, uno per voce, nell'ordine delle ricette.</summary>
    public IReadOnlyList<IReadOnlyList<string>> MaterialTexts =>
        [.. RecipeList.GetChildren().OfType<HBoxContainer>().Select(row => (IReadOnlyList<string>)[.. row.GetNode("Materials").GetChildren().OfType<Label>().Select(label => label.Text)])];

    public Label MessageLabel => GetNode<Label>("Box/Message");

    public Button CloseButton => GetNode<Button>("Box/Close");

    /// <summary>Chi decide la lavorazione: l'ospite, o questo PC da soli.</summary>
    public IRecipeWork? Work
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

    /// <summary>Le regole della lavorazione, i registri e ciò che il personaggio ha addosso, col suo job.</summary>
    public void Setup(CraftingRules crafting, ContentDb content, CarriedItems carried)
    {
        _crafting = crafting ?? throw new ArgumentNullException(nameof(crafting));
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

    /// <summary>Apre la schermata sulle ricette della struttura <paramref name="structure"/>; il focus va sulla prima ricetta che si lavora.</summary>
    public void Open(StructureId structure)
    {
        if (_crafting is null || _carried is null)
        {
            return;
        }

        Structure = structure;
        _asked = null;
        _message = null;
        BuildRows();
        Visible = true;
        Refresh();
        (CraftButtons.FirstOrDefault(button => !button.Disabled) ?? CloseButton).GrabFocus();
    }

    /// <summary>Chiude la schermata e lascia il focus.</summary>
    public void Close()
    {
        if (GetViewport().GuiGetFocusOwner() is { } owner && IsAncestorOf(owner))
        {
            GetViewport().GuiReleaseFocus();
        }

        Visible = false;
        Structure = null;
    }

    private IReadOnlyList<RecipeDef> Recipes => Structure is { } structure && _crafting is not null ? _crafting.RecipesAt(structure) : [];

    private bool CanUse => Structure is { } structure && _carried is not null && _crafting!.CanUse(structure, _carried.Job);

    private void BuildRows()
    {
        foreach (var row in RecipeList.GetChildren())
        {
            RecipeList.RemoveChild(row);
            row.QueueFree();
        }

        foreach (var recipe in Recipes)
        {
            var row = new HBoxContainer { Name = recipe.Id.Value };
            row.AddThemeConstantOverride("separation", 16);
            var name = new Label { Name = "Name", AutoTranslateMode = AutoTranslateModeEnum.Disabled, ThemeTypeVariation = "ValueLabel", CustomMinimumSize = new Vector2(320, 0) };
            var materials = new HBoxContainer { Name = "Materials", CustomMinimumSize = new Vector2(360, 0) };
            materials.AddThemeConstantOverride("separation", 16);
            foreach (var ingredient in recipe.Ingredients)
            {
                materials.AddChild(new Label { Name = ingredient.ItemId.Value, AutoTranslateMode = AutoTranslateModeEnum.Disabled, ThemeTypeVariation = "SmallLabel" });
            }

            var craft = new Button { Name = "Craft", AutoTranslateMode = AutoTranslateModeEnum.Disabled };
            var id = recipe.Id;
            craft.Pressed += () => Ask(id);
            row.AddChild(name);
            row.AddChild(materials);
            row.AddChild(craft);
            RecipeList.AddChild(row);
        }
    }

    private void Ask(RecipeId recipe)
    {
        if (_work is null)
        {
            return;
        }

        _asked = recipe;
        _message = null;
        _work.Craft(recipe);
    }

    private void OnAnswered(string? code)
    {
        if (!Visible || _asked is not { } recipe)
        {
            return;
        }

        var product = Tr(ContentTextKeys.NameKey(ContentTextKeys.ItemType, _content!.Recipes.Get(recipe).Product.ItemId.Value));
        // «Pronto» solo per una riuscita, che ha il suo codice: una risposta senza codice non dice niente.
        _message = code switch
        {
            IRecipeWork.Crafted => Fill("crafting.crafted", ("item", product)),
            IRecipeWork.CraftedOnGround => Fill("crafting.crafted_ground", ("item", product)),
            null => null,
            _ => Tr(ErrorKeyPrefix + code),
        };
        _asked = null;
        Refresh();
    }

    private void Refresh()
    {
        if (!IsNodeReady() || !Visible || Structure is not { } structure || _crafting is null || _carried is null || _content is null)
        {
            return;
        }

        TitleLabel.Text = Tr(ContentTextKeys.NameKey(StructureTextType, structure.Value));
        var canUse = CanUse;
        var job = _crafting.JobsAt(structure).FirstOrDefault();
        JobLabel.Text = canUse || job == default ? string.Empty : Fill("crafting.needs_job", ("job", Tr(ContentTextKeys.NameKey(ContentTextKeys.JobType, job.Value))));
        var recipes = Recipes;
        var rows = RecipeList.GetChildren().OfType<HBoxContainer>().ToList();
        for (var index = 0; index < rows.Count && index < recipes.Count; index++)
        {
            var recipe = recipes[index];
            rows[index].GetNode<Label>("Name").Text = Tr(ContentTextKeys.NameKey(RecipeTextType, recipe.Id.Value));
            foreach (var ingredient in recipe.Ingredients)
            {
                rows[index].GetNode<Label>($"Materials/{ingredient.ItemId.Value}").Text = Fill(
                    "crafting.ingredient",
                    ("item", Tr(ContentTextKeys.NameKey(ContentTextKeys.ItemType, ingredient.ItemId.Value))),
                    ("have", Number(_crafting.Count(_carried.Inventory, ingredient.ItemId))),
                    ("need", Number(ingredient.Quantity)));
            }

            var craft = rows[index].GetNode<Button>("Craft");
            craft.Text = Tr("crafting.craft");
            craft.Disabled = !canUse || recipe.Job != _carried.Job || !_crafting.HasMaterials(recipe, _carried.Inventory);
        }

        CloseButton.Text = Tr("crafting.close");
        MessageLabel.Text = _message ?? string.Empty;
        if (GetViewport().GuiGetFocusOwner() is not { } focus || !IsAncestorOf(focus) || (focus is Button { Disabled: true }))
        {
            (CraftButtons.FirstOrDefault(button => !button.Disabled) ?? CloseButton).GrabFocus();
        }
    }

    private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);

    private string Fill(string key, params (string Name, string Value)[] values) =>
        TextTemplate.Fill(Tr(key), values.ToDictionary(value => value.Name, value => value.Value));
}
