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
using Sanzen.Core.Rules.Inventory;
using Sanzen.Gameplay;

namespace Sanzen.UI;

/// <summary>
/// La schermata della lavorazione (SNZ-27, SNZ-216), una sola per tutte le strutture (la Fucina, il Laboratorio…), nel tema «Forgia». A
/// sinistra le ricette della struttura aperta, dal registro filtrato per <c>structureId</c> (<see cref="CraftingRules.RecipesAt"/>), come
/// riquadri con l'icona del prodotto e il nome: quelle che ora non si possono fare (materiali mancanti, o un altro job) si vedono spente.
/// Al centro la ricetta scelta: il prodotto, gli ingredienti con l'icona e «posseduti/richiesti» (in rosso dove mancano), i valori del
/// prodotto confrontati con ciò che si indossa (<see cref="ItemComparison"/>) e «Lavora». A destra il deposito della struttura, una griglia
/// come quella dell'inventario, dove va il prodotto, e sotto lo zaino: dal deposito una pila si trascina nello zaino, o si sceglie e si
/// preme «Nello zaino». Chi non ha il job delle ricette vede «Serve il job …», col nome del job scritto nei dati, e niente si lavora.
/// Lavorare e prendere passano da <see cref="Work"/>: decide l'ospite (da soli, questo PC), e l'esito arriva a schermo quando c'è; se il
/// deposito è pieno la lavorazione non parte e si legge «Il deposito è pieno». Si chiude con Indietro (Esc, B) o con «Chiudi». Aperta tiene
/// il focus, quindi il personaggio sta fermo, ma il gioco non si ferma. Nessuna regola qui: le chiede a <see cref="CraftingRules"/>.
/// </summary>
public partial class CraftingScreen : PanelContainer
{
    private const string ErrorKeyPrefix = "error.";
    private const string RecipeTextType = "recipe";
    private const string StructureTextType = "structure";
    private const string CompareKeyPrefix = "crafting.stat.";
    private const string DimmedMeta = "dimmed";
    private static readonly StringName CancelAction = "ui_cancel";
    private static readonly StringName GridType = "InventoryGrid";
    private static readonly StringName DimAlphaName = "held_icon_alpha";

    private CraftingRules? _crafting;
    private ContentDb? _content;
    private CarriedItems? _carried;
    private ItemRules? _rules;
    private IRecipeWork? _work;
    private RecipeId? _selected;
    private RecipeId? _asked;
    private int? _storeSlot;
    private string? _message;

    /// <summary>La struttura aperta; <c>null</c> a schermata chiusa.</summary>
    public StructureId? Structure { get; private set; }

    public Label TitleLabel => GetNode<Label>("Box/Header/Title");

    /// <summary>«Serve il job …», per chi non ha il job delle ricette; vuoto per chi ce l'ha.</summary>
    public Label JobLabel => GetNode<Label>("Box/Header/Job");

    /// <summary>I riquadri delle ricette, nell'ordine di <c>ricette.json</c>.</summary>
    public GridContainer RecipeGrid => GetNode<GridContainer>("Box/Body/RecipesBox/Recipes");

    /// <summary>Il riquadro di ogni ricetta, nell'ordine delle ricette.</summary>
    public IReadOnlyList<Button> RecipeButtons => [.. RecipeGrid.GetChildren().OfType<Button>()];

    /// <summary>Il riquadro della ricetta <paramref name="recipe"/>, se la struttura aperta ce l'ha.</summary>
    public Button? RecipeButtonOf(RecipeId recipe) => RecipeGrid.GetNodeOrNull<Button>(recipe.Value);

    /// <summary>La ricetta scelta, di cui si vedono gli ingredienti; <c>null</c> se la struttura non ne ha.</summary>
    public RecipeId? Selected => _selected;

    public TextureRect ProductIcon => GetNode<TextureRect>("Box/Body/Detail/Product/Icon");

    public Label ProductName => GetNode<Label>("Box/Body/Detail/Product/Name");

    /// <summary>Gli ingredienti della ricetta scelta, una riga per ingrediente: l'icona e «nome posseduti/richiesti».</summary>
    public VBoxContainer IngredientList => GetNode<VBoxContainer>("Box/Body/Detail/Ingredients");

    /// <summary>I testi degli ingredienti della ricetta scelta, uno per voce.</summary>
    public IReadOnlyList<Label> IngredientLabels => [.. IngredientList.GetChildren().OfType<HBoxContainer>().Where(row => !row.IsQueuedForDeletion()).Select(row => row.GetNode<Label>("Text"))];

    /// <summary>Le icone degli ingredienti della ricetta scelta, una per voce.</summary>
    public IReadOnlyList<TextureRect> IngredientIcons => [.. IngredientList.GetChildren().OfType<HBoxContainer>().Where(row => !row.IsQueuedForDeletion()).Select(row => row.GetNode<TextureRect>("Icon"))];

    /// <summary>I valori del prodotto confrontati con ciò che si indossa, una riga per valore.</summary>
    public IReadOnlyList<Label> CompareLabels => [.. CompareList.GetChildren().OfType<Label>().Where(label => !label.IsQueuedForDeletion())];

    public Button CraftButton => GetNode<Button>("Box/Body/Detail/Craft");

    public Label MessageLabel => GetNode<Label>("Box/Body/Detail/Message");

    /// <summary>Il deposito della struttura (SNZ-216).</summary>
    public InventoryGrid StoreGrid => GetNode<InventoryGrid>("Box/Body/Storage/Store");

    /// <summary>«Nello zaino»: la pila scelta del deposito va nello zaino.</summary>
    public Button TakeButton => GetNode<Button>("Box/Body/Storage/Take");

    /// <summary>Lo zaino, da guardare: qui non si sposta niente.</summary>
    public InventoryGrid BagGrid => GetNode<InventoryGrid>("Box/Body/Storage/Bag");

    public Button CloseButton => GetNode<Button>("Box/Footer/Close");

    private VBoxContainer CompareList => GetNode<VBoxContainer>("Box/Body/Detail/Compare");

    /// <summary>Chi decide la lavorazione e il deposito: l'ospite, o questo PC da soli.</summary>
    public IRecipeWork? Work
    {
        get => _work;
        set
        {
            if (_work is not null)
            {
                _work.Answered -= OnAnswered;
                _work.InventoryChanged -= Refresh;
                _work.StoresChanged -= Refresh;
            }

            _work = value;
            if (_work is not null)
            {
                _work.Answered += OnAnswered;
                _work.InventoryChanged += Refresh;
                _work.StoresChanged += Refresh;
            }
        }
    }

    /// <summary>Vero se il riquadro è spento: la ricetta ora non si può fare.</summary>
    public static bool IsDimmed(Button tile)
    {
        ArgumentNullException.ThrowIfNull(tile);
        return tile.GetMeta(DimmedMeta, false).AsBool();
    }

    /// <summary>Le regole della lavorazione e dell'inventario, i registri e ciò che il personaggio ha addosso, col suo job.</summary>
    public void Setup(CraftingRules crafting, ItemRules rules, ContentDb content, CarriedItems carried)
    {
        _crafting = crafting ?? throw new ArgumentNullException(nameof(crafting));
        _rules = rules ?? throw new ArgumentNullException(nameof(rules));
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
        CraftButton.Pressed += Ask;
        TakeButton.Pressed += TakeChosen;
        StoreGrid.Selected += slot =>
        {
            _storeSlot = slot;
            RefreshTake();
        };
        StoreGrid.Refused += code => ShowMessage(Tr(ErrorKeyPrefix + code));
        StoreGrid.HeldBecause = () => _carried?.HeldBecause;
        StoreGrid.HeldChanged += RefreshTake;

        // Nel deposito non si riordina: posata altrove, la pila torna dov'era.
        StoreGrid.PlaceRequested += (_, _) => StoreGrid.Release();
        StoreGrid.DroppedOutside = (slot, point) =>
        {
            if (!BagGrid.GetGlobalRect().HasPoint(point))
            {
                return false;
            }

            StoreGrid.Release();
            Take(slot);
            return true;
        };
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (!Visible || !@event.IsActionPressed(CancelAction))
        {
            return;
        }

        GetViewport().SetInputAsHandled();
        if (!StoreGrid.Release())
        {
            Close();
        }
    }

    /// <summary>
    /// Apre la schermata sulle ricette della struttura <paramref name="structure"/>: è scelta la prima ricetta che si può fare (o la prima),
    /// e il focus va sul suo riquadro.
    /// </summary>
    public void Open(StructureId structure)
    {
        if (_crafting is null || _carried is null || _rules is null)
        {
            return;
        }

        Structure = structure;
        _asked = null;
        _message = null;
        _storeSlot = null;
        BuildTiles();
        var store = _work?.Stores?.Of(structure);
        GetNode<Control>("Box/Body/Storage/StoreTitle").Visible = store is not null;
        StoreGrid.Visible = store is not null;
        TakeButton.Visible = store is not null;
        if (store is not null)
        {
            StoreGrid.Setup(_rules, store);
        }

        BagGrid.Setup(_rules, _carried.Inventory);
        ReadOnly(BagGrid);
        Visible = true;
        var first = Recipes.FirstOrDefault(CanMake) ?? Recipes.FirstOrDefault();
        _selected = first?.Id;
        Refresh();
        (first is null ? CloseButton : RecipeButtonOf(first.Id)!).GrabFocus();
    }

    /// <summary>Chiude la schermata e lascia il focus.</summary>
    public void Close()
    {
        if (GetViewport().GuiGetFocusOwner() is { } owner && IsAncestorOf(owner))
        {
            GetViewport().GuiReleaseFocus();
        }

        StoreGrid.Release();
        Visible = false;
        Structure = null;
    }

    /// <summary>Sceglie la ricetta <paramref name="recipe"/>: se ne vedono gli ingredienti e i valori.</summary>
    public void Select(RecipeId recipe)
    {
        if (_selected == recipe)
        {
            return;
        }

        _selected = recipe;
        Refresh();
    }

    /// <summary>Chiede di mettere nello zaino la pila del posto <paramref name="slot"/> del deposito.</summary>
    public void Take(int slot)
    {
        if (_work is null || Structure is not { } structure)
        {
            return;
        }

        _message = null;
        _asked = null;
        _work.TakeFromStore(structure, slot);
    }

    private IReadOnlyList<RecipeDef> Recipes => Structure is { } structure && _crafting is not null ? _crafting.RecipesAt(structure) : [];

    private bool CanUse => Structure is { } structure && _carried is not null && _crafting!.CanUse(structure, _carried.Job);

    private bool CanMake(RecipeDef recipe) => CanUse && recipe.Job == _carried!.Job && _crafting!.HasMaterials(recipe, _carried.Inventory, _work?.Reserve);

    private void BuildTiles()
    {
        foreach (var tile in RecipeGrid.GetChildren())
        {
            RecipeGrid.RemoveChild(tile);
            tile.QueueFree();
        }

        foreach (var recipe in Recipes)
        {
            var id = recipe.Id;
            var tile = new Button
            {
                Name = id.Value,
                AutoTranslateMode = AutoTranslateModeEnum.Disabled,
                Icon = ItemIcon.Of(recipe.Product.ItemId),
                ExpandIcon = true,
                IconAlignment = HorizontalAlignment.Left,
                Alignment = HorizontalAlignment.Left,
                AutowrapMode = TextServer.AutowrapMode.WordSmart,
                TextureFilter = TextureFilterEnum.Nearest,
                CustomMinimumSize = new Vector2(274, 104),
                SizeFlagsHorizontal = SizeFlags.ExpandFill,
            };
            tile.FocusEntered += () => Select(id);
            tile.Pressed += () =>
            {
                Select(id);
                if (!CraftButton.Disabled)
                {
                    CraftButton.GrabFocus();
                }
            };
            RecipeGrid.AddChild(tile);
        }
    }

    // Lo zaino qui si guarda soltanto: niente focus e niente mouse sulle sue celle.
    private static void ReadOnly(InventoryGrid grid)
    {
        grid.MouseFilter = MouseFilterEnum.Ignore;
        foreach (var cell in grid.Cells)
        {
            cell.FocusMode = FocusModeEnum.None;
        }
    }

    private void Ask()
    {
        if (_work is null || _selected is not { } recipe)
        {
            return;
        }

        _asked = recipe;
        _message = null;
        _work.Craft(recipe);
    }

    private void TakeChosen()
    {
        if ((StoreGrid.Held ?? _storeSlot) is { } slot)
        {
            StoreGrid.Release();
            Take(slot);
        }
    }

    private void OnAnswered(string? code)
    {
        if (!Visible || _content is null)
        {
            return;
        }

        // «Pronto» solo per una riuscita, che ha il suo codice: una risposta senza codice non dice niente.
        _message = code switch
        {
            IRecipeWork.Crafted when _asked is { } recipe => Fill("crafting.crafted", ("item", ItemName(_content.Recipes.Get(recipe).Product.ItemId))),
            IRecipeWork.Crafted => null,
            IRecipeWork.Taken => Tr("crafting.taken"),
            null => null,
            _ => Tr(ErrorKeyPrefix + code),
        };
        _asked = null;
        Refresh();
    }

    private void ShowMessage(string? text)
    {
        _message = text;
        MessageLabel.Text = text ?? string.Empty;
    }

    private void Refresh()
    {
        if (!IsNodeReady() || !Visible || Structure is not { } structure || _crafting is null || _carried is null || _content is null)
        {
            return;
        }

        TitleLabel.Text = Tr(ContentTextKeys.NameKey(StructureTextType, structure.Value));
        var job = _crafting.JobsAt(structure).FirstOrDefault();
        JobLabel.Text = CanUse || job == default ? string.Empty : Fill("crafting.needs_job", ("job", Tr(ContentTextKeys.NameKey(ContentTextKeys.JobType, job.Value))));
        var dim = GetThemeConstant(DimAlphaName, GridType) / 100f;
        foreach (var recipe in Recipes)
        {
            if (RecipeButtonOf(recipe.Id) is not { } tile)
            {
                continue;
            }

            tile.Text = Tr(ContentTextKeys.NameKey(RecipeTextType, recipe.Id.Value));
            var dimmed = !CanMake(recipe);
            tile.SetMeta(DimmedMeta, dimmed);
            tile.SelfModulate = new Color(1f, 1f, 1f, dimmed ? dim : 1f);
        }

        ShowRecipe(_selected is { } selected ? _content.Recipes.Get(selected) : null);
        CloseButton.Text = Tr("crafting.close");
        TakeButton.Text = Tr("crafting.take");
        MessageLabel.Text = _message ?? string.Empty;
        StoreGrid.Refresh();
        BagGrid.Refresh();
        RefreshTake();
        if (GetViewport().GuiGetFocusOwner() is not { } focus || !IsAncestorOf(focus) || focus is Button { Disabled: true })
        {
            ((_selected is { } chosen ? RecipeButtonOf(chosen) : null) ?? CloseButton).GrabFocus();
        }
    }

    private void ShowRecipe(RecipeDef? recipe)
    {
        foreach (var row in IngredientList.GetChildren().Concat(CompareList.GetChildren()))
        {
            row.GetParent().RemoveChild(row);
            row.QueueFree();
        }

        CraftButton.Text = Tr("crafting.craft");
        if (recipe is null || _crafting is null || _carried is null || _content is null)
        {
            ProductIcon.Texture = null;
            ProductName.Text = string.Empty;
            CraftButton.Disabled = true;
            return;
        }

        var product = recipe.Product;
        ProductIcon.Texture = ItemIcon.Of(product.ItemId);
        ProductName.Text = product.Quantity > 1
            ? Fill("inventory.pile", ("item", ItemName(product.ItemId)), ("quantity", Number(product.Quantity)))
            : ItemName(product.ItemId);
        foreach (var ingredient in recipe.Ingredients)
        {
            var have = _crafting.Count(_carried.Inventory, _work?.Reserve, ingredient.ItemId);
            var row = new HBoxContainer { Name = ingredient.ItemId.Value };
            row.AddThemeConstantOverride("separation", 12);
            row.AddChild(new TextureRect
            {
                Name = "Icon",
                Texture = ItemIcon.Of(ingredient.ItemId),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                TextureFilter = TextureFilterEnum.Nearest,
                CustomMinimumSize = new Vector2(48, 48),
            });
            row.AddChild(new Label
            {
                Name = "Text",
                AutoTranslateMode = AutoTranslateModeEnum.Disabled,
                ThemeTypeVariation = have >= ingredient.Quantity ? "ValueLabel" : "ErrorLabel",
                SizeFlagsVertical = SizeFlags.ShrinkCenter,
                Text = Fill("crafting.ingredient", ("item", ItemName(ingredient.ItemId)), ("have", Number(have)), ("need", Number(ingredient.Quantity))),
            });
            IngredientList.AddChild(row);
        }

        foreach (var value in ItemComparison.Against(_content.Items.Get(product.ItemId), _carried.Equipment, _content.Items))
        {
            var stat = Fill(CompareKeyPrefix + value.Stat.ToString().ToLowerInvariant(), ("value", Number(value.Value)));
            var text = value switch
            {
                { Stat: ComparedStat.Heal } => stat,
                { Worn: { } worn, Difference: { } difference } => Fill("crafting.compare.worn", ("stat", stat), ("worn", Number(worn)), ("difference", Signed(difference))),
                _ => Fill("crafting.compare.nothing", ("stat", stat)),
            };
            CompareList.AddChild(new Label
            {
                AutoTranslateMode = AutoTranslateModeEnum.Disabled,
                ThemeTypeVariation = value.Difference < 0 ? "ErrorLabel" : "ValueLabel",
                AutowrapMode = TextServer.AutowrapMode.WordSmart,
                Text = text,
            });
        }

        CraftButton.Disabled = !CanMake(recipe);
    }

    private void RefreshTake()
    {
        var slot = StoreGrid.Held ?? _storeSlot;
        var store = Structure is { } structure ? _work?.Stores?.Of(structure) : null;
        TakeButton.Disabled = store is null || slot is not { } chosen || chosen < 0 || chosen >= store.Slots.Count || store.Slots[chosen] is null;
    }

    private string ItemName(ItemId item) => Tr(ContentTextKeys.NameKey(ContentTextKeys.ItemType, item.Value));

    private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);

    private static string Signed(int value) => value.ToString("+0;-0;0", CultureInfo.InvariantCulture);

    private string Fill(string key, params (string Name, string Value)[] values) =>
        TextTemplate.Fill(Tr(key), values.ToDictionary(value => value.Name, value => value.Value));
}
