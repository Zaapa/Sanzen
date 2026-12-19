using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Definitions.Trees;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Localization;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Net.Protocol;
using Sanzen.Core.Rules.Characters;

namespace Sanzen.UI;

/// <summary>
/// La schermata dell'albero della classe (SNZ-351, ND-09, RF-139), alla gilda (D-98), nel tema «Forgia»: una sola per ogni classe, costruita
/// dai dati. In alto le schede delle classi sbloccate del personaggio (<see cref="ClassTrees.UnlockedClasses"/>: le base e le sottoclassi
/// sbloccate), che si cambiano anche con LB/RB (Q/E), e i punti non spesi della classe scelta; per una sottoclasse, di chi eredita i
/// potenziamenti. Al centro l'albero: un riquadro per nodo, a gradini da sinistra a destra secondo i prerequisiti
/// (<see cref="ClassTrees.Tiers"/>), coi tratti che li legano; sbloccati, disponibili e bloccati hanno ognuno il suo aspetto
/// (<see cref="ClassTrees.StatusOf"/>). A destra il nodo scelto: nome, stato, costo, prerequisiti, descrizione e, se è bloccato, il motivo.
/// Scegliere un nodo disponibile (clic o A) porta su «Sblocca», che conferma: la richiesta va a chi decide (<see cref="UnlockRequested"/>,
/// l'ospite o da soli questo PC) e la schermata si aggiorna quando il libro del personaggio cambia (<see cref="Refresh"/>); il no arriva con
/// <see cref="ShowAnswer"/>. Si chiude con Indietro (Esc, B) o con «Chiudi». Aperta tiene il focus, quindi il personaggio sta fermo.
/// <para>Sotto l'albero, la configurazione della classe scelta (SNZ-351, <see cref="ClassLoadouts"/>): i posti della run
/// (<c>combat.abilitySlots</c>), ognuno con l'icona della sua abilità e il suo tasto (R, F, T, G; LB+X, Y, A, B col controller), e accanto le
/// abilità sbloccate. Si sceglie un posto (clic o A), poi un'abilità, o «Svuota»: la richiesta va a chi decide (<see cref="SlotRequested"/>) e
/// la risposta arriva con <see cref="ShowSlotAnswer"/>; i posti si vedono col libro di adesso.</para>
/// Nessuna regola qui e nessun ramo sugli ID di classi, nodi o abilità.
/// </summary>
public partial class ClassTreeScreen : PanelContainer
{
    public const string Scene = "res://scenes/ui/class_tree_screen.tscn";

    public const string PointsKey = "class_tree.points";
    public const string ParentKey = "class_tree.parent";
    public const string CostKey = "class_tree.cost";
    public const string TileCostKey = "class_tree.tile_cost";
    public const string RequiresKey = "class_tree.requires";
    public const string RequiresNoneKey = "class_tree.requires_none";
    public const string UnlockKey = "class_tree.unlock";
    public const string UnlockedKey = "class_tree.unlocked";
    public const string StateKeyPrefix = "class_tree.state.";
    public const string SlotEmptyKey = "class_loadout.empty";
    private const string ErrorKeyPrefix = "error.";
    private const string NodePlaceholder = "node";

    private static readonly StringName CancelAction = "ui_cancel";
    private static readonly StringName PreviousTabAction = "menu_tab_previous";
    private static readonly StringName NextTabAction = "menu_tab_next";
    private static readonly StringName ScreenType = "ClassTreeScreen";
    private static readonly StringName TileWidthName = "tile_width";
    private static readonly StringName TileHeightName = "tile_height";
    private static readonly StringName TierGapName = "tier_gap";
    private static readonly StringName RowGapName = "row_gap";
    private static readonly StringName LinkWidthName = "link_width";
    private static readonly StringName DetailWidthName = "detail_width";
    private static readonly StringName LinkUnlockedName = "link_unlocked";
    private static readonly StringName LinkOpenName = "link_open";
    private static readonly StringName LinkLockedName = "link_locked";
    private static readonly StringName SlotWidthName = "slot_width";
    private static readonly StringName SlotHeightName = "slot_height";
    private static readonly StringName AbilityWidthName = "ability_width";

    private static readonly Dictionary<ClassNodeState, StringName> TileTypes = new()
    {
        [ClassNodeState.Unlocked] = "ClassNodeUnlocked",
        [ClassNodeState.Available] = "ClassNodeAvailable",
        [ClassNodeState.Locked] = "ClassNodeLocked",
    };

    private ContentDb? _content;
    private Func<ClassBook>? _book;
    private ClassBook? _shown;
    private List<ClassDef> _classes = [];
    private ClassNodeId? _selected;
    private ClassNodeId? _asked;
    private string? _message;
    private Func<ControlDevice>? _device;
    private ControlDevice? _deviceShown;
    private int _slotCount;
    private int _armed;
    private bool _slotAsked;
    private string? _slotMessage;

    /// <summary>Lo sblocco confermato di un nodo disponibile: lo chiede a chi decide chi ha aperto la schermata.</summary>
    public event Action<ClassId, ClassNodeId>? UnlockRequested;

    /// <summary>Un'abilità (o niente) per un posto della configurazione della classe scelta (SNZ-351): lo chiede a chi decide chi ha aperto la schermata.</summary>
    public event Action<ClassId, int, AbilityId?>? SlotRequested;

    /// <summary>Lo stemma della classe scelta (SNZ-380), accanto al titolo.</summary>
    public TextureRect Crest => GetNode<TextureRect>("Box/Header/Crest");

    public Label PointsLabel => GetNode<Label>("Box/Header/Points");

    /// <summary>Le schede delle classi sbloccate, nell'ordine di <c>classi.json</c>.</summary>
    public TabBar ClassTabs => GetNode<TabBar>("Box/Tabs");

    /// <summary>Per una sottoclasse, «Eredita i potenziamenti di: ‹madre›»; nascosto per una classe base.</summary>
    public Label ParentLabel => GetNode<Label>("Box/Parent");

    /// <summary>Il posto dell'albero: i riquadri dei nodi e, sotto, i tratti (<see cref="Links"/>).</summary>
    public Control TreeArea => GetNode<Control>("Box/Body/Scroll/Tree");

    /// <summary>I tratti fra un nodo e quelli che richiede.</summary>
    public Control Links => GetNode<Control>("Box/Body/Scroll/Tree/Links");

    public Label NodeNameLabel => GetNode<Label>("Box/Body/Detail/Name");

    public Label StateLabel => GetNode<Label>("Box/Body/Detail/State");

    public Label CostLabel => GetNode<Label>("Box/Body/Detail/Cost");

    public Label RequiresLabel => GetNode<Label>("Box/Body/Detail/Requires");

    public Label DescriptionLabel => GetNode<Label>("Box/Body/Detail/Description");

    /// <summary>Perché il nodo scelto non si sblocca adesso; vuoto se si sblocca o è già sbloccato.</summary>
    public Label ReasonLabel => GetNode<Label>("Box/Body/Detail/Reason");

    /// <summary>«Sblocca (N punti)»: la conferma, accesa solo su un nodo disponibile.</summary>
    public Button UnlockButton => GetNode<Button>("Box/Body/Detail/Actions/Unlock");

    /// <summary>L'esito dell'ultima richiesta: «‹Nodo› sbloccato» o il no di chi decide.</summary>
    public Label MessageLabel => GetNode<Label>("Box/Body/Detail/Message");

    public Button CloseButton => GetNode<Button>("Box/Footer/Close");

    /// <summary>I posti della run (SNZ-351), uno per posto, nell'ordine dei comandi.</summary>
    public IReadOnlyList<Button> SlotButtons => [.. GetNode<Control>("Box/Loadout/Slots").GetChildren().OfType<Button>().Where(button => !button.IsQueuedForDeletion())];

    /// <summary>Le abilità sbloccate della classe scelta, che si mettono nei posti.</summary>
    public IReadOnlyList<Button> AbilityButtons => [.. GetNode<Control>("Box/Loadout/Abilities").GetChildren().OfType<Button>().Where(button => button != ClearButton && !button.IsQueuedForDeletion())];

    /// <summary>«Svuota»: toglie l'abilità dal posto scelto.</summary>
    public Button ClearButton => GetNode<Button>("Box/Loadout/Abilities/Clear");

    /// <summary>Il no all'ultimo cambio dei posti; nascosto se è andato.</summary>
    public Label SlotMessageLabel => GetNode<Label>("Box/Loadout/Message");

    /// <summary>Il posto scelto, dove va l'abilità che si sceglie (da 0).</summary>
    public int ArmedSlot => _armed;

    /// <summary>Le classi delle schede.</summary>
    public IReadOnlyList<ClassId> Classes => [.. _classes.Select(each => each.Id)];

    /// <summary>La classe della scheda scelta; <c>null</c> se non ce n'è nessuna.</summary>
    public ClassDef? CurrentClass => _classes.Count == 0 ? null : _classes[Math.Clamp(ClassTabs.CurrentTab, 0, _classes.Count - 1)];

    /// <summary>Il nodo scelto, di cui si vede il dettaglio.</summary>
    public ClassNodeId? Selected => _selected;

    /// <summary>I riquadri dei nodi della classe scelta, nell'ordine dell'albero.</summary>
    public IReadOnlyList<Button> NodeButtons => [.. TreeArea.GetChildren().OfType<Button>().Where(button => !button.IsQueuedForDeletion())];

    /// <summary>Il riquadro del nodo <paramref name="node"/> della classe scelta, se c'è.</summary>
    public Button? NodeButtonOf(ClassNodeId node) => TreeArea.GetNodeOrNull<Button>(node.Value) is { } button && !button.IsQueuedForDeletion() ? button : null;

    /// <summary>Lo stato del nodo <paramref name="node"/> della classe scelta, come lo mostra la schermata.</summary>
    public ClassNodeStatus? StatusOf(ClassNodeId node) =>
        CurrentClass is { } characterClass && _book is not null && characterClass.NodeOf(node) is not null ? ClassTrees.StatusOf(_book(), characterClass, node) : null;

    /// <param name="content">I dati: le classi coi loro alberi e i testi.</param>
    /// <param name="book">Il libro delle classi del personaggio di questo PC, com'è adesso.</param>
    /// <param name="device">Il dispositivo usato per ultimo, per i tasti dei posti; senza, la tastiera.</param>
    public void Setup(ContentDb content, Func<ClassBook> book, Func<ControlDevice>? device = null)
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(book);
        (_content, _book, _device) = (content, book, device);
        _slotCount = content.Parameters.Combat.AbilitySlots;
    }

    public override void _EnterTree() => Localization.LanguageChanged += OnLanguageChanged;

    public override void _ExitTree() => Localization.LanguageChanged -= OnLanguageChanged;

    public override void _Ready()
    {
        Visible = false;
        CloseButton.Pressed += Close;
        UnlockButton.Pressed += Confirm;
        ClearButton.Pressed += () => RequestSlot(null);
        ClassTabs.TabChanged += _ => ShowClass();
        GetNode<Control>("Box/Body/Detail").CustomMinimumSize = new Vector2(GetThemeConstant(DetailWidthName, ScreenType), 0f);
    }

    // Il libro cambia quando chi decide sblocca (sull'ospite subito, sul client col prossimo aggiornamento): la schermata lo segue.
    public override void _Process(double delta)
    {
        if (Visible && _book is not null && (!ReferenceEquals(_book(), _shown) || (_device?.Invoke() ?? ControlDevice.KeyboardMouse) != _deviceShown))
        {
            Refresh();
        }
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (!Visible || !@event.IsActionPressed(CancelAction))
        {
            return;
        }

        GetViewport().SetInputAsHandled();

        // Da «Sblocca» si torna al riquadro, da un'abilità al posto scelto; dal resto si chiude.
        if (UnlockButton.HasFocus() && _selected is { } node && NodeButtonOf(node) is { } tile)
        {
            tile.GrabFocus();
            return;
        }

        if ((ClearButton.HasFocus() || AbilityButtons.Any(button => button.HasFocus())) && SlotButtons is { Count: > 0 } slots)
        {
            slots[Math.Clamp(_armed, 0, slots.Count - 1)].GrabFocus();
            return;
        }

        Close();
    }

    public override void _Input(InputEvent @event)
    {
        // LB/RB (Q/E) cambiano classe da dove si è, come le schede della lavorazione.
        if (!Visible || _classes.Count < 2 || !(@event.IsActionPressed(PreviousTabAction) || @event.IsActionPressed(NextTabAction)))
        {
            return;
        }

        GetViewport().SetInputAsHandled();
        var step = @event.IsActionPressed(NextTabAction) ? 1 : -1;
        ClassTabs.CurrentTab = (ClassTabs.CurrentTab + step + _classes.Count) % _classes.Count;
    }

    /// <summary>
    /// Apre la schermata sulle classi sbloccate del personaggio, sulla prima (o su <paramref name="characterClass"/>, se è fra quelle); il focus va
    /// sul primo nodo disponibile, o sul primo.
    /// </summary>
    public void Open(ClassId? characterClass = null)
    {
        if (_content is null || _book is null)
        {
            return;
        }

        _message = null;
        _asked = null;
        (_slotMessage, _slotAsked, _armed) = (null, false, 0);
        _classes = [.. ClassTrees.UnlockedClasses(_book(), _content.Classes.All)];
        ClassTabs.ClearTabs();
        foreach (var each in _classes)
        {
            ClassTabs.AddTab(ClassName(each.Id));
        }

        var index = characterClass is { } wanted ? Math.Max(0, _classes.FindIndex(each => each.Id == wanted)) : 0;
        Visible = true;
        if (_classes.Count > 0)
        {
            ClassTabs.CurrentTab = index;
        }

        ShowClass();
    }

    /// <summary>Chiude la schermata e lascia il focus.</summary>
    public void Close()
    {
        if (GetViewport().GuiGetFocusOwner() is { } owner && IsAncestorOf(owner))
        {
            GetViewport().GuiReleaseFocus();
        }

        Visible = false;
    }

    /// <summary>Sceglie la scheda della classe <paramref name="characterClass"/>, se è sbloccata.</summary>
    public void ShowClass(ClassId characterClass)
    {
        var index = _classes.FindIndex(each => each.Id == characterClass);
        if (index >= 0)
        {
            ClassTabs.CurrentTab = index;
            ShowClass();
        }
    }

    /// <summary>Sceglie il nodo <paramref name="node"/> della classe scelta: se ne vede il dettaglio.</summary>
    public void Select(ClassNodeId node)
    {
        if (CurrentClass?.NodeOf(node) is null)
        {
            return;
        }

        _selected = node;
        Refresh();
    }

    /// <summary>Conferma lo sblocco del nodo scelto, se è disponibile: la richiesta va a chi decide, una alla volta.</summary>
    public void Confirm()
    {
        if (CurrentClass is not { } characterClass || _selected is not { } node || _asked is not null || StatusOf(node)?.State != ClassNodeState.Available)
        {
            return;
        }

        _asked = node;
        _message = null;
        Refresh();
        UnlockRequested?.Invoke(characterClass.Id, node);
    }

    /// <summary>La risposta di chi decide a una richiesta di questo PC: il sì dice il nodo sbloccato, il no il suo motivo.</summary>
    public void ShowAnswer(ClassNodeAnswer answer)
    {
        ArgumentNullException.ThrowIfNull(answer);
        _asked = null;
        if (CurrentClass is not { } characterClass)
        {
            return;
        }

        _message = answer.Code is null
            ? Fill(UnlockedKey, (NodePlaceholder, NodeName(characterClass.Id, new ClassNodeId(answer.Node))))
            : ReasonText(characterClass.Id, answer.Code, answer.Detail);
        Refresh();
        if (answer.Code is null && NodeButtonOf(new ClassNodeId(answer.Node)) is { } tile && Visible)
        {
            tile.GrabFocus();
        }
    }

    /// <summary>Ridisegna la classe scelta col libro di adesso: i punti, i riquadri coi loro stati, i tratti e il dettaglio.</summary>
    public void Refresh()
    {
        if (_book is null)
        {
            return;
        }

        var book = _shown = _book();
        var characterClass = CurrentClass;
        var points = characterClass is null ? 0 : book.Of(characterClass.Id).Points;
        PointsLabel.Text = Fill(PointsKey, ("points", points.ToString(CultureInfo.InvariantCulture)));
        Crest.Texture = characterClass is null ? null : HudIcons.CrestOf(characterClass.Id);
        ParentLabel.Visible = characterClass?.Parent is not null;
        ParentLabel.Text = characterClass?.Parent is { } parent ? Fill(ParentKey, ("class", ClassName(parent))) : string.Empty;
        foreach (var tile in NodeButtons)
        {
            var node = new ClassNodeId(tile.Name);
            if (characterClass is not null && characterClass.NodeOf(node) is { } definition)
            {
                var status = ClassTrees.StatusOf(book, characterClass, node);
                tile.ThemeTypeVariation = TileTypes[status.State];
                tile.Text = $"{NodeName(characterClass.Id, node)}\n{TileLine(definition, status)}";
                tile.Icon = HudIcons.Of(definition);
                tile.SetPressedNoSignal(_selected == node);
            }
        }

        DrawLinks(book);
        ShowDetail(book);
        ShowLoadout(book);
    }

    /// <summary>Sceglie il posto <paramref name="slot"/> (da 0): l'abilità che si sceglie dopo va lì.</summary>
    public void Arm(int slot)
    {
        if (slot < 0 || slot >= _slotCount)
        {
            return;
        }

        _armed = slot;
        Refresh();
    }

    /// <summary>Mette <paramref name="ability"/> (o niente) nel posto scelto della classe scelta: la richiesta va a chi decide, una alla volta.</summary>
    public void RequestSlot(AbilityId? ability)
    {
        if (CurrentClass is not { } characterClass || _slotAsked)
        {
            return;
        }

        _slotAsked = true;
        _slotMessage = null;
        SlotRequested?.Invoke(characterClass.Id, _armed, ability);
    }

    /// <summary>La risposta di chi decide a un cambio dei posti: <c>null</c> se è fatto (il focus torna al posto), se no il codice del no.</summary>
    public void ShowSlotAnswer(string? code)
    {
        _slotAsked = false;
        _slotMessage = code is null ? null : Tr(ErrorKeyPrefix + code);
        Refresh();
        if (code is null && Visible && SlotButtons is { Count: > 0 } slots)
        {
            slots[Math.Clamp(_armed, 0, slots.Count - 1)].GrabFocus();
        }
    }

    // I posti della run e le abilità sbloccate della classe scelta, col libro di adesso. I riquadri si rifanno solo se cambia quali sono.
    private void ShowLoadout(ClassBook book)
    {
        var characterClass = CurrentClass;
        var device = _device?.Invoke() ?? ControlDevice.KeyboardMouse;
        _deviceShown = device;
        GetNode<Control>("Box/Loadout").Visible = characterClass is not null && _slotCount > 0;
        if (characterClass is null)
        {
            return;
        }

        var slots = ClassLoadouts.SlotsOf(book, characterClass, _slotCount);
        var slotBox = GetNode<Control>("Box/Loadout/Slots");
        if (SlotButtons.Count != _slotCount)
        {
            foreach (var child in slotBox.GetChildren())
            {
                slotBox.RemoveChild(child);
                child.QueueFree();
            }

            for (var slot = 0; slot < _slotCount; slot++)
            {
                var index = slot;
                var button = Tile($"Slot{slot}", GetThemeConstant(SlotWidthName, ScreenType));
                button.Pressed += () => ChooseSlot(index);
                slotBox.AddChild(button);
            }
        }

        var slotButtons = SlotButtons;
        for (var slot = 0; slot < slotButtons.Count; slot++)
        {
            var button = slotButtons[slot];
            var key = AbilityKeys.OfSlot(slot, device, text => Tr(text));
            button.ThemeTypeVariation = slot == _armed ? TileTypes[ClassNodeState.Available] : TileTypes[slots[slot] is null ? ClassNodeState.Locked : ClassNodeState.Unlocked];
            button.Icon = slots[slot] is { } ability ? HudIcons.Of(ability) : null;
            button.Text = slots[slot] is null ? $"{key}\n{Tr(SlotEmptyKey)}" : key;
            button.TooltipText = slots[slot] is { } named ? AbilityName(named) : string.Empty;
            button.SetPressedNoSignal(slot == _armed);
        }

        var available = ClassLoadouts.Available(book, characterClass);
        var abilityBox = GetNode<Control>("Box/Loadout/Abilities");
        if (!AbilityButtons.Select(button => button.Name.ToString()).SequenceEqual(available.Select(ability => ability.Value)))
        {
            foreach (var old in AbilityButtons)
            {
                abilityBox.RemoveChild(old);
                old.QueueFree();
            }

            foreach (var ability in available)
            {
                var chosen = ability;
                var button = Tile(ability.Value, GetThemeConstant(AbilityWidthName, ScreenType));
                button.Pressed += () => RequestSlot(chosen);
                abilityBox.AddChild(button);
                abilityBox.MoveChild(button, ClearButton.GetIndex());
            }
        }

        foreach (var button in AbilityButtons)
        {
            var ability = new AbilityId(button.Name);
            var at = -1;
            for (var slot = 0; slot < slots.Count && at < 0; slot++)
            {
                at = slots[slot] == ability ? slot : -1;
            }

            button.ThemeTypeVariation = TileTypes[at >= 0 ? ClassNodeState.Unlocked : ClassNodeState.Available];
            button.Icon = HudIcons.Of(ability);
            button.Text = at >= 0 ? $"{AbilityName(ability)}\n{AbilityKeys.OfSlot(at, device, text => Tr(text))}" : AbilityName(ability);
            button.Disabled = _slotAsked;
        }

        ClearButton.Disabled = _slotAsked || slots[Math.Clamp(_armed, 0, slots.Count - 1)] is null;
        ClearButton.CustomMinimumSize = new Vector2(0f, GetThemeConstant(SlotHeightName, ScreenType));
        SlotMessageLabel.Text = _slotMessage ?? string.Empty;
        SlotMessageLabel.Visible = _slotMessage is not null;
    }

    // Un riquadro della configurazione: l'icona a sinistra, il testo accanto, della misura del tema.
    private Button Tile(string name, int width) => new()
    {
        Name = name,
        ToggleMode = true,
        AutoTranslateMode = AutoTranslateModeEnum.Disabled,
        ClipText = true,
        ExpandIcon = false,
        CustomMinimumSize = new Vector2(width, GetThemeConstant(SlotHeightName, ScreenType)),
    };

    // Un clic o A su un posto: lo sceglie, e il focus va sull'abilità che ci sta o sulla prima.
    private void ChooseSlot(int slot)
    {
        Arm(slot);
        var buttons = AbilityButtons;
        var inSlot = CurrentClass is { } characterClass && _book is not null ? ClassLoadouts.InSlot(_book(), characterClass, slot) : null;
        Control? focus = buttons.FirstOrDefault(button => inSlot is { } ability && button.Name == ability.Value) ?? buttons.FirstOrDefault();
        (focus ?? ClearButton).GrabFocus();
    }

    private string AbilityName(AbilityId ability) => Tr(ContentTextKeys.NameKey(ContentTextKeys.AbilityType, ability.Value));

    private void ShowClass()
    {
        _selected = null;
        foreach (var child in TreeArea.GetChildren().OfType<Button>())
        {
            TreeArea.RemoveChild(child);
            child.QueueFree();
        }

        var characterClass = CurrentClass;
        var tiers = characterClass is null ? [] : ClassTrees.Tiers(characterClass);
        GetNode<Control>("Box/Body/Scroll/Tree/Empty").Visible = tiers.Count == 0;
        var (width, height) = (GetThemeConstant(TileWidthName, ScreenType), GetThemeConstant(TileHeightName, ScreenType));
        var (tierGap, rowGap) = (GetThemeConstant(TierGapName, ScreenType), GetThemeConstant(RowGapName, ScreenType));
        var rows = tiers.Count == 0 ? 0 : tiers.Max(tier => tier.Count);
        var fullHeight = Math.Max(0, (rows * height) + ((rows - 1) * rowGap));
        for (var column = 0; column < tiers.Count; column++)
        {
            var tier = tiers[column];
            var top = (fullHeight - ((tier.Count * height) + ((tier.Count - 1) * rowGap))) / 2f;
            for (var row = 0; row < tier.Count; row++)
            {
                var node = tier[row].Id;
                var tile = new Button
                {
                    Name = node.Value,
                    ToggleMode = true,
                    AutoTranslateMode = AutoTranslateModeEnum.Disabled,
                    ClipText = true,
                    ExpandIcon = false,
                    Position = new Vector2(column * (width + tierGap), top + (row * (height + rowGap))),
                    Size = new Vector2(width, height),
                    CustomMinimumSize = new Vector2(width, height),
                };
                tile.Pressed += () => Choose(node);
                tile.FocusEntered += () => Select(node);
                TreeArea.AddChild(tile);
            }
        }

        TreeArea.CustomMinimumSize = new Vector2(Math.Max(0, (tiers.Count * width) + ((tiers.Count - 1) * tierGap)), fullHeight);
        var first = tiers.SelectMany(tier => tier).ToList();
        var start = characterClass is null ? null : first.FirstOrDefault(node => ClassTrees.StatusOf(_book!(), characterClass, node.Id).State == ClassNodeState.Available) ?? first.FirstOrDefault();
        _selected = start?.Id;
        Refresh();
        if (Visible)
        {
            Control focus = (_selected is { } chosen ? NodeButtonOf(chosen) : null) ?? CloseButton;
            focus.GrabFocus();
        }
    }

    // Un clic o A su un riquadro: lo sceglie, e se è disponibile porta su «Sblocca», che conferma.
    private void Choose(ClassNodeId node)
    {
        Select(node);
        if (StatusOf(node)?.State == ClassNodeState.Available)
        {
            UnlockButton.GrabFocus();
        }
    }

    private void ShowDetail(ClassBook book)
    {
        var characterClass = CurrentClass;
        var definition = characterClass is not null && _selected is { } node ? characterClass.NodeOf(node) : null;
        GetNode<Control>("Box/Body/Detail").Visible = definition is not null;
        if (characterClass is null || definition is null)
        {
            return;
        }

        var status = ClassTrees.StatusOf(book, characterClass, definition.Id);
        NodeNameLabel.Text = NodeName(characterClass.Id, definition.Id);
        StateLabel.Text = Tr(StateKeyPrefix + StateWord(status.State));
        CostLabel.Text = Fill(CostKey, ("points", definition.Cost.ToString(CultureInfo.InvariantCulture)));
        RequiresLabel.Text = definition.Requires.Count == 0
            ? Tr(RequiresNoneKey)
            : Fill(RequiresKey, ("nodes", string.Join(", ", definition.Requires.Select(required => NodeName(characterClass.Id, required)))));
        DescriptionLabel.Text = Tr(ContentTextKeys.ClassNodeDescriptionKey(characterClass.Id.Value, definition.Id.Value));
        ReasonLabel.Text = status.Reason is { } reason ? ReasonText(characterClass.Id, reason.Code, reason.Detail) : string.Empty;
        ReasonLabel.Visible = status.Reason is not null;
        UnlockButton.Visible = status.State != ClassNodeState.Unlocked;
        UnlockButton.Disabled = status.State != ClassNodeState.Available || _asked is not null;
        UnlockButton.Text = Fill(UnlockKey, ("points", definition.Cost.ToString(CultureInfo.InvariantCulture)));
        MessageLabel.Text = _message ?? string.Empty;
        MessageLabel.Visible = _message is not null;
    }

    // I tratti a gomito fra il riquadro di un nodo richiesto e quello che lo richiede: oro se sono sbloccati tutti e due, brace se il
    // richiesto è sbloccato, ferro spento altrimenti.
    private void DrawLinks(ClassBook book)
    {
        foreach (var child in Links.GetChildren())
        {
            Links.RemoveChild(child);
            child.QueueFree();
        }

        if (CurrentClass is not { } characterClass)
        {
            return;
        }

        var line = GetThemeConstant(LinkWidthName, ScreenType);
        var standing = book.Of(characterClass.Id);
        foreach (var node in characterClass.Tree)
        {
            if (NodeButtonOf(node.Id) is not { } to)
            {
                continue;
            }

            foreach (var required in node.Requires)
            {
                if (NodeButtonOf(required) is not { } from)
                {
                    continue;
                }

                var color = GetThemeColor(standing.Has(required) ? (standing.Has(node.Id) ? LinkUnlockedName : LinkOpenName) : LinkLockedName, ScreenType);
                var start = new Vector2(from.Position.X + from.Size.X, from.Position.Y + (from.Size.Y / 2f));
                var end = new Vector2(to.Position.X, to.Position.Y + (to.Size.Y / 2f));
                var middle = Mathf.Round((start.X + end.X) / 2f);
                AddSegment(new Vector2(start.X, start.Y), new Vector2(middle, start.Y), line, color);
                AddSegment(new Vector2(middle, Math.Min(start.Y, end.Y)), new Vector2(middle, Math.Max(start.Y, end.Y)), line, color);
                AddSegment(new Vector2(middle, end.Y), new Vector2(end.X, end.Y), line, color);
            }
        }
    }

    private void AddSegment(Vector2 from, Vector2 to, int line, Color color)
    {
        var half = line / 2f;
        Links.AddChild(new ColorRect
        {
            Color = color,
            MouseFilter = MouseFilterEnum.Ignore,
            Position = new Vector2(Math.Min(from.X, to.X) - half, Math.Min(from.Y, to.Y) - half),
            Size = new Vector2(Math.Abs(to.X - from.X) + line, Math.Abs(to.Y - from.Y) + line),
        });
    }

    private string TileLine(ClassNodeDef definition, ClassNodeStatus status) => status.State == ClassNodeState.Unlocked
        ? Tr(StateKeyPrefix + StateWord(status.State))
        : Fill(TileCostKey, ("points", definition.Cost.ToString(CultureInfo.InvariantCulture)));

    private static string StateWord(ClassNodeState state) => state switch
    {
        ClassNodeState.Unlocked => "unlocked",
        ClassNodeState.Available => "available",
        _ => "locked",
    };

    // Il motivo di un no, coi nomi dei nodi: «Serve prima: ‹nodo›», «Punti insufficienti».
    private string ReasonText(ClassId characterClass, string code, string? detail) =>
        Fill(ErrorKeyPrefix + code, (NodePlaceholder, string.IsNullOrEmpty(detail) ? string.Empty : NodeName(characterClass, new ClassNodeId(detail))));

    private string NodeName(ClassId characterClass, ClassNodeId node) => Tr(ContentTextKeys.ClassNodeNameKey(characterClass.Value, node.Value));

    private string ClassName(ClassId characterClass) => Tr(ContentTextKeys.NameKey(ContentTextKeys.ClassType, characterClass.Value));

    private string Fill(string key, params (string Name, string Value)[] values) =>
        TextTemplate.Fill(Tr(key), values.ToDictionary(value => value.Name, value => value.Value));

    private void OnLanguageChanged()
    {
        for (var index = 0; index < _classes.Count && index < ClassTabs.TabCount; index++)
        {
            ClassTabs.SetTabTitle(index, ClassName(_classes[index].Id));
        }

        Refresh();
    }
}
