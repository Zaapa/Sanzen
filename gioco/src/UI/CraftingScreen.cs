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
/// I riquadri hanno tutti la stessa misura e l'icona sta in un posto quadrato, qualunque sia la misura dell'oggetto nello zaino (SNZ-253, le
/// misure nel tema, tipo <c>CraftingScreen</c>); sopra, le schede: «Tutto» e le categorie della struttura (<c>categories</c> di
/// <c>strutture.json</c>), che si cambiano anche con LB/RB (Q/E).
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
    private static readonly StringName ScreenType = "CraftingScreen";
    private static readonly StringName PreviousTabAction = "menu_tab_previous";
    private static readonly StringName NextTabAction = "menu_tab_next";
    private static readonly StringName HandworkAction = "craft_handwork";
    private const string FrameType = "GridSlot";
    private const string RecipeCategoryTextType = ContentTextKeys.RecipeCategoryType;
    private static readonly StringName RecipeIconName = "recipe_icon";
    private static readonly StringName RecipeHeightName = "recipe_height";
    private static readonly StringName RecipePaddingName = "recipe_padding";
    private static readonly StringName IngredientIconName = "ingredient_icon";
    private static readonly StringName IconMarginName = "icon_margin";

    private CraftingRules? _crafting;
    private ContentDb? _content;
    private CarriedItems? _carried;
    private ItemRules? _rules;
    private IRecipeWork? _work;
    private IHandwork? _handwork;
    private RecipeId? _selected;
    private RecipeId? _asked;
    private int? _storeSlot;
    private string? _message;
    private List<string?> _categories = [null];

    /// <summary>La struttura aperta; <c>null</c> a schermata chiusa.</summary>
    public StructureId? Structure { get; private set; }

    public Label TitleLabel => GetNode<Label>("Box/Header/Title");

    /// <summary>«Serve il job …», per chi non ha il job delle ricette; vuoto per chi ce l'ha.</summary>
    public Label JobLabel => GetNode<Label>("Box/Header/Job");

    /// <summary>I riquadri delle ricette della scheda scelta, nell'ordine di <c>ricette.json</c>.</summary>
    public GridContainer RecipeGrid => GetNode<GridContainer>("Box/Body/RecipesBox/Scroll/Recipes");

    /// <summary>Le schede: «Tutto», poi le categorie della struttura nel loro ordine (SNZ-253).</summary>
    public TabBar CategoryTabs => GetNode<TabBar>("Box/Body/RecipesBox/Tabs");

    /// <summary>La categoria della scheda scelta; <c>null</c> per «Tutto».</summary>
    public string? Category => _categories[Math.Clamp(CategoryTabs.CurrentTab, 0, _categories.Count - 1)];

    /// <summary>Le categorie delle schede, nel loro ordine: la prima, <c>null</c>, è «Tutto».</summary>
    public IReadOnlyList<string?> Categories => _categories;

    /// <summary>Il riquadro di ogni ricetta della scheda scelta, nell'ordine delle ricette.</summary>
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

    /// <summary>Le icone degli ingredienti della ricetta scelta, una per voce, ognuna nel suo posto quadrato (<c>Frame</c>).</summary>
    public IReadOnlyList<TextureRect> IngredientIcons => [.. IngredientList.GetChildren().OfType<HBoxContainer>().Where(row => !row.IsQueuedForDeletion()).Select(row => row.GetNode<TextureRect>("Frame/Icon"))];

    /// <summary>I valori del prodotto confrontati con ciò che si indossa, una riga per valore.</summary>
    public IReadOnlyList<Label> CompareLabels => [.. CompareList.GetChildren().OfType<Label>().Where(label => !label.IsQueuedForDeletion())];

    public Button CraftButton => GetNode<Button>("Box/Body/Detail/Actions/Craft");

    /// <summary>«Lavora a mano» (SNZ-276), accanto a «Lavora»: solo per le ricette che hanno il loro <c>handwork</c>.</summary>
    public Button HandworkButton => GetNode<Button>("Box/Body/Detail/Actions/Handwork");

    /// <summary>Chi decide il lavoro a mano (SNZ-276): dice se la struttura è occupata da un altro.</summary>
    public IHandwork? Handwork
    {
        get => _handwork;
        set
        {
            if (_handwork is not null)
            {
                _handwork.WorkChanged -= OnWorkChanged;
            }

            _handwork = value;
            if (_handwork is not null)
            {
                _handwork.WorkChanged += OnWorkChanged;
            }
        }
    }

    /// <summary>«Lavora a mano» premuto sulla ricetta scelta della struttura aperta: lo comincia chi mostra il lavoro (<see cref="HandworkScreen"/>).</summary>
    public event Action<StructureId, RecipeId>? HandworkRequested;

    /// <summary>Il no di chi decide al lavoro a mano, da leggere sotto la ricetta.</summary>
    public void ShowRefusal(string code) => ShowMessage(Tr(ErrorKeyPrefix + code));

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

    /// <summary>L'icona del prodotto nel riquadro di una ricetta, nel suo posto quadrato.</summary>
    public static TextureRect IconOf(Button tile) => (tile ?? throw new ArgumentNullException(nameof(tile))).GetNode<TextureRect>("Row/Frame/Icon");

    /// <summary>Il nome della ricetta nel suo riquadro.</summary>
    public static Label NameOf(Button tile) => (tile ?? throw new ArgumentNullException(nameof(tile))).GetNode<Label>("Row/Name");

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
        Handwork = null;
    }

    public override void _Ready()
    {
        Visible = false;
        CloseButton.Pressed += Close;
        CraftButton.Pressed += Ask;
        HandworkButton.Pressed += AskHandwork;
        TakeButton.Pressed += TakeChosen;
        CategoryTabs.TabChanged += _ => ShowCategory();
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

    public override void _Input(InputEvent @event)
    {
        // Y lavora a mano la ricetta scelta (MINIGIOCO_FABBRO §2), da dove si è.
        if (Visible && @event.IsActionPressed(HandworkAction) && HandworkButton is { Visible: true, Disabled: false })
        {
            GetViewport().SetInputAsHandled();
            AskHandwork();
            return;
        }

        // LB/RB (Q/E) cambiano scheda da dove si è, come nella creazione del personaggio.
        if (!Visible || _categories.Count < 2 || !(@event.IsActionPressed(PreviousTabAction) || @event.IsActionPressed(NextTabAction)))
        {
            return;
        }

        GetViewport().SetInputAsHandled();
        var step = @event.IsActionPressed(NextTabAction) ? 1 : -1;
        CategoryTabs.CurrentTab = (CategoryTabs.CurrentTab + step + _categories.Count) % _categories.Count;
    }

    /// <summary>Sceglie la scheda della categoria <paramref name="category"/> (<c>null</c> per «Tutto»), se la struttura ce l'ha.</summary>
    public void ShowCategory(string? category)
    {
        var index = _categories.IndexOf(category);
        if (index >= 0)
        {
            CategoryTabs.CurrentTab = index;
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
        var categories = _content is not null && _content.Structures.TryGet(structure, out var definition) ? definition.Categories : [];
        _categories = [null, .. categories];
        BuildTabs();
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

    private IReadOnlyList<RecipeDef> Recipes => Structure is { } structure && _crafting is not null ? _crafting.RecipesAt(structure, Category) : [];

    private void BuildTabs()
    {
        var tabs = CategoryTabs;
        tabs.SetBlockSignals(true);
        tabs.TabCount = _categories.Count;
        tabs.CurrentTab = 0;
        tabs.SetBlockSignals(false);
        tabs.Visible = _categories.Count > 1;
        TitleTabs();
    }

    private void TitleTabs()
    {
        for (var index = 0; index < _categories.Count; index++)
        {
            CategoryTabs.SetTabTitle(index, _categories[index] is { } category
                ? Tr(ContentTextKeys.NameKey(RecipeCategoryTextType, category))
                : Tr("crafting.category.all"));
        }
    }

    // La scheda cambiata: i riquadri della categoria; resta scelta la ricetta se c'è ancora, se no la prima che si può fare.
    private void ShowCategory()
    {
        if (!Visible || Structure is null)
        {
            return;
        }

        BuildTiles();
        if (_selected is not { } chosen || Recipes.All(recipe => recipe.Id != chosen))
        {
            _selected = (Recipes.FirstOrDefault(CanMake) ?? Recipes.FirstOrDefault())?.Id;
        }

        Refresh();
        if (GetViewport().GuiGetFocusOwner() is { } focus && IsAncestorOf(focus) && focus != CategoryTabs && _selected is { } selected)
        {
            RecipeButtonOf(selected)?.GrabFocus();
        }
    }

    private bool CanUse => Structure is { } structure && _carried is not null && _crafting!.CanUse(structure, _carried.Job);

    private bool CanMake(RecipeDef recipe) => CanUse && recipe.Job == _carried!.Job && _crafting!.HasMaterials(recipe, _carried.Inventory, _work?.Reserve);

    private void BuildTiles()
    {
        foreach (var tile in RecipeGrid.GetChildren())
        {
            RecipeGrid.RemoveChild(tile);
            tile.QueueFree();
        }

        var side = GetThemeConstant(RecipeIconName, ScreenType);
        var padding = GetThemeConstant(RecipePaddingName, ScreenType);
        foreach (var recipe in Recipes)
        {
            var id = recipe.Id;
            var tile = new Button
            {
                Name = id.Value,
                AutoTranslateMode = AutoTranslateModeEnum.Disabled,
                CustomMinimumSize = new Vector2(0, GetThemeConstant(RecipeHeightName, ScreenType)),
                SizeFlagsHorizontal = SizeFlags.ExpandFill,
            };
            var row = new HBoxContainer { Name = "Row", MouseFilter = MouseFilterEnum.Ignore };
            row.AddThemeConstantOverride("separation", padding);
            tile.AddChild(row);
            row.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            row.OffsetLeft = padding;
            row.OffsetTop = padding;
            row.OffsetRight = -padding;
            row.OffsetBottom = -padding;
            row.AddChild(IconFrame(ItemIcon.Of(recipe.Product.ItemId), side));
            row.AddChild(new Label
            {
                Name = "Name",
                AutoTranslateMode = AutoTranslateModeEnum.Disabled,
                AutowrapMode = TextServer.AutowrapMode.WordSmart,
                TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
                VerticalAlignment = VerticalAlignment.Center,
                SizeFlagsHorizontal = SizeFlags.ExpandFill,
                SizeFlagsVertical = SizeFlags.Fill,
                MouseFilter = MouseFilterEnum.Ignore,
            });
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

    // Un posto quadrato di side px più il margine, sul fondo delle celle, con l'icona adattata dentro senza deformarla (SNZ-253).
    private Panel IconFrame(Texture2D? icon, int side)
    {
        var margin = GetThemeConstant(IconMarginName, ScreenType);
        var frame = new Panel
        {
            Name = "Frame",
            ThemeTypeVariation = FrameType,
            CustomMinimumSize = new Vector2(side + (2 * margin), side + (2 * margin)),
            SizeFlagsVertical = SizeFlags.ShrinkCenter,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        var image = new TextureRect
        {
            Name = "Icon",
            Texture = icon,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            TextureFilter = TextureFilterEnum.Nearest,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        frame.AddChild(image);
        image.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        image.OffsetLeft = margin;
        image.OffsetTop = margin;
        image.OffsetRight = -margin;
        image.OffsetBottom = -margin;
        return frame;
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

    private void AskHandwork()
    {
        if (_selected is { } recipe && Structure is { } structure)
        {
            _asked = null;
            _message = null;
            HandworkRequested?.Invoke(structure, recipe);
        }
    }

    private void OnWorkChanged(StructureId structure)
    {
        if (structure == Structure)
        {
            Refresh();
        }
    }

    private bool IsBusy => Structure is { } structure && _handwork?.WorkAt(structure) is { IsOwn: false };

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
        TitleTabs();
        var job = _crafting.JobsAt(structure).FirstOrDefault();
        JobLabel.Text = CanUse || job == default ? string.Empty : Fill("crafting.needs_job", ("job", Tr(ContentTextKeys.NameKey(ContentTextKeys.JobType, job.Value))));
        var dim = GetThemeConstant(DimAlphaName, GridType) / 100f;
        foreach (var recipe in Recipes)
        {
            if (RecipeButtonOf(recipe.Id) is not { } tile)
            {
                continue;
            }

            NameOf(tile).Text = Tr(ContentTextKeys.NameKey(RecipeTextType, recipe.Id.Value));
            var dimmed = !CanMake(recipe);
            tile.SetMeta(DimmedMeta, dimmed);
            tile.Modulate = new Color(1f, 1f, 1f, dimmed ? dim : 1f);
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

    private string OfStructure(string key)
    {
        var special = Structure is { } structure ? $"{key}.{structure.Value}" : key;
        return Tr(special) != special ? special : key;
    }

    private void ShowRecipe(RecipeDef? recipe)
    {
        foreach (var row in IngredientList.GetChildren().Concat(CompareList.GetChildren()))
        {
            row.GetParent().RemoveChild(row);
            row.QueueFree();
        }

        // Il nome del lavoro della struttura, se i testi lo hanno (SNZ-284: «Prepara», «Prepara a mano» nel Laboratorio).
        CraftButton.Text = Tr(OfStructure("crafting.craft"));
        HandworkButton.Text = Tr(OfStructure("crafting.handwork"));
        HandworkButton.Visible = recipe?.Handwork is not null && _handwork is not null;
        if (recipe is null || _crafting is null || _carried is null || _content is null)
        {
            ProductIcon.Texture = null;
            ProductName.Text = string.Empty;
            CraftButton.Disabled = true;
            HandworkButton.Disabled = true;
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
            row.AddChild(IconFrame(ItemIcon.Of(ingredient.ItemId), GetThemeConstant(IngredientIconName, ScreenType)));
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

        foreach (var value in ItemComparison.Against(_content.Items.Get(product.ItemId), _carried.Equipment, _content.Items, _content.Parameters.Inventory.Grades))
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
        HandworkButton.Disabled = !CanMake(recipe) || IsBusy;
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
