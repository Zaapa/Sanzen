using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Common;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Localization;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Rules.Characters;
using Sanzen.Core.Rules.Inventory;
using Sanzen.Core.Rules.Stats;
using Sanzen.Gameplay;

namespace Sanzen.UI;

/// <summary>
/// La schermata dell'inventario e dell'equipaggiamento (T-016, sopra le regole di T-015). Si apre e si chiude
/// con l'azione <c>inventory_toggle</c> (tasto I, Back del controller), si chiude anche con Indietro (Esc, B) e con Start;
/// non si apre sopra un'altra schermata.
/// Mostra i posti e le pile, l'arma e l'armatura, il livello e le statistiche (livello ed esperienza di
/// T-014; vita massima, danno e difesa dalle statistiche del combattente di T-018, già sommate), i dettagli
/// dell'oggetto col focus (<see cref="ItemDetails"/>) e il mucchio a terra. Si sceglie un posto e poi
/// un'azione (indossa, lascia a terra, dai a un compagno), si preme l'arma o l'armatura per toglierla e una
/// pila a terra per raccoglierla. Lasciare, raccogliere e dare passano da <see cref="Exchange"/>: decide
/// l'ospite (da soli, questo PC), e la risposta arriva a schermo quando c'è. A terra si vedono le pile che si
/// raccolgono da dove si sta, anche quelle lasciate dagli altri. Sotto, i corpi a portata (SNZ-43): per ognuno il nome del morto, ciò che
/// porta (si preme una pila per prenderla) e «Prendi tutto»; anche questo decide l'ospite, e un corpo cambiato rinasce con un numero nuovo,
/// così la lista si rifà. «Dai» c'è per ogni compagno che <see cref="Companions"/> dice nel luogo e
/// che <see cref="ItemRules.CanGive"/> trova entro <c>inventory.giveDistance</c>; senza, la voce è
/// disattivata. Aperta, la schermata tiene il focus (il personaggio sta fermo, <see cref="PlayerController"/>)
/// ma non ferma il gioco: niente pausa dell'albero di scena. Il nodo non ha regole: chiama
/// <see cref="ItemRules"/> e <see cref="Progression"/> e mostra l'esito, col testo <c>error.&lt;codice&gt;</c>.
/// </summary>
public partial class InventoryScreen : PanelContainer
{
    // Il tipo del tema «Forgia» per i posti (SNZ-75).
    private const string SlotVariation = "SlotButton";

    private const string ErrorKeyPrefix = "error.";
    private static readonly StringName ToggleAction = "inventory_toggle";
    private static readonly StringName CancelAction = "ui_cancel";
    private static readonly StringName MenuAction = "menu_toggle";

    private readonly List<Button> _slotButtons = [];
    private ItemRules? _rules;
    private CarriedItems? _carried;
    private ContentDb? _content;
    private Func<CharacterProgress>? _progress;
    private Stats? _stats;
    private ShownStats? _shownStats;
    private List<Companion> _nearby = [];
    private IReadOnlyList<GroundPile> _ground = [];
    private List<int> _corpseIds = [];
    private readonly Dictionary<int, Button> _corpseFirst = [];
    private IItemExchange? _exchange;
    private Func<ItemPile?>? _detailSource;
    private int? _selected;
    private string? _messageCode;

    /// <summary>Dopo ogni cambio riuscito: chi ha aperto la schermata salva.</summary>
    public event Action? Changed;

    /// <summary>Chi porta le richieste di lasciare, raccogliere e dare; lo mette <c>Main</c> con la partita.</summary>
    public IItemExchange? Exchange
    {
        get => _exchange;
        set
        {
            if (_exchange is not null)
            {
                _exchange.Answered -= ShowMessage;
                _exchange.InventoryChanged -= Refresh;
            }

            _exchange = value;
            if (value is not null)
            {
                value.Answered += ShowMessage;
                value.InventoryChanged += Refresh;
            }
        }
    }

    /// <summary>Chi c'è intorno, per «Dai»; lo mette <c>Main</c> con la partita.</summary>
    public ICompanionLocator Companions { get; set; } = NoCompanions.Instance;

    public GridContainer SlotGrid => GetNode<GridContainer>("Box/Columns/Items/Slots");

    public IReadOnlyList<Button> SlotButtons => _slotButtons;

    public Button WeaponButton => GetNode<Button>("Box/Columns/Items/Equipment/Weapon");

    public Button ArmorButton => GetNode<Button>("Box/Columns/Items/Equipment/Armor");

    public Button EquipButton => GetNode<Button>("Box/Columns/Items/Actions/Equip");

    public Button DropButton => GetNode<Button>("Box/Columns/Items/Actions/Drop");

    /// <summary>La voce «Dai a un compagno vicino», disattivata, quando non c'è nessuno a cui dare.</summary>
    public Button GiveButton => GetNode<Button>("Box/Columns/Items/Actions/Give");

    public HBoxContainer GiveTargets => GetNode<HBoxContainer>("Box/Columns/Items/Actions/GiveTargets");

    /// <summary>Un «Dai a …» per ogni compagno vicino, nell'ordine di <see cref="Companions"/>.</summary>
    public IReadOnlyList<Button> GiveTargetButtons => [.. GiveTargets.GetChildren().OfType<Button>()];

    public Button FillButton => GetNode<Button>("Box/Columns/Items/Actions/Fill");

    public VBoxContainer GroundList => GetNode<VBoxContainer>("Box/Columns/Items/Ground");

    public IReadOnlyList<Button> GroundButtons => [.. GroundList.GetChildren().OfType<Button>()];

    /// <summary>I corpi a portata (SNZ-43): per ognuno un titolo, una voce per pila e «Prendi tutto».</summary>
    public VBoxContainer CorpseList => GetNode<VBoxContainer>("Box/Columns/Items/Corpses");

    public IReadOnlyList<Button> CorpseButtons => [.. CorpseList.GetChildren().OfType<Button>()];

    public Label LevelLabel => GetNode<Label>("Box/Columns/Side/Level");

    public Label ExperienceLabel => GetNode<Label>("Box/Columns/Side/Experience");

    public Label MaxHealthLabel => GetNode<Label>("Box/Columns/Side/MaxHealth");

    public Label DamageLabel => GetNode<Label>("Box/Columns/Side/Damage");

    public Label DefenseLabel => GetNode<Label>("Box/Columns/Side/Defense");

    public ItemDetails Details => GetNode<ItemDetails>("Box/Columns/Side/Details");

    public Label MessageLabel => GetNode<Label>("Box/Message");

    /// <summary>Ciò che il personaggio ha addosso, come lo vedono le regole.</summary>
    public CarriedItems? Carried => _carried;

    private Button? FirstSlot => _slotButtons.FirstOrDefault();

    /// <summary>
    /// Le regole, ciò che il personaggio ha addosso, i registri (per i testi, i parametri e il comando di
    /// prova), come leggere il livello e l'esperienza del personaggio nello stato della simulazione e le
    /// statistiche del suo combattente (T-018), che la scena tiene aggiornate.
    /// </summary>
    public void Setup(ItemRules rules, CarriedItems carried, ContentDb content, Func<CharacterProgress> progress, Stats stats)
    {
        _rules = rules;
        _carried = carried;
        _content = content;
        _progress = progress;
        _stats = stats;
        if (IsNodeReady())
        {
            BuildSlots();
            Refresh();
        }
    }

    public override void _EnterTree() => Localization.LanguageChanged += Refresh;

    public override void _ExitTree()
    {
        Localization.LanguageChanged -= Refresh;
        Exchange = null;
    }

    public override void _Ready()
    {
        Visible = false;
        EquipButton.Pressed += () => OnSelected((slot, rules, carried) => Apply(rules.Equip(carried.Inventory, slot, carried.Equipment, carried.CharacterClass)));
        DropButton.Pressed += () => OnSelected((slot, _, _) => _exchange?.Drop(slot));
        WeaponButton.Pressed += () => Unequip(EquipmentSlot.Weapon);
        ArmorButton.Pressed += () => Unequip(EquipmentSlot.Armor);
        WeaponButton.FocusEntered += () => ShowDetails(() => _carried?.Equipment.Weapon);
        ArmorButton.FocusEntered += () => ShowDetails(() => _carried?.Equipment.Armor);
        GiveButton.Disabled = true;
        FillButton.Visible = OS.IsDebugBuild();
        FillButton.Pressed += FillForTest;
        BuildSlots();
        Refresh();
    }

    public override void _Process(double delta)
    {
        if (!Visible || _rules is null)
        {
            return;
        }

        // Il gioco non si ferma: intanto i compagni si muovono, il livello può salire e le statistiche
        // seguono l'equipaggiamento al passo di fisica dopo il cambio.
        RefreshCompanions();
        RefreshGround();
        RefreshCorpses();
        if (ReadStats() != _shownStats)
        {
            RefreshStats();
        }

        KeepFocus();
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event.IsActionPressed(ToggleAction) && (Visible || GetViewport().GuiGetFocusOwner()?.IsVisibleInTree() != true))
        {
            GetViewport().SetInputAsHandled();
            Toggle();
        }
        else if (Visible && (@event.IsActionPressed(CancelAction) || @event.IsActionPressed(MenuAction)))
        {
            GetViewport().SetInputAsHandled();
            Toggle();
        }
    }

    /// <summary>Apre o chiude la schermata; aperta, il focus va sul primo posto, chiusa lo lascia.</summary>
    public void Toggle()
    {
        var open = !Visible && _carried is not null;
        if (!open && GetViewport().GuiGetFocusOwner() is { } owner && IsAncestorOf(owner))
        {
            GetViewport().GuiReleaseFocus();
        }

        Visible = open;
        ShowMessage(null);
        if (Visible)
        {
            RefreshCompanions();
            Refresh();
            FirstSlot?.GrabFocus();
        }
    }

    /// <summary>
    /// Apre la schermata sulla lista del corpo <paramref name="id"/> (SNZ-43: <c>interact</c> accanto al corpo): il focus va sulla sua
    /// prima pila. Già aperta, sposta solo il focus.
    /// </summary>
    public void OpenCorpse(int id)
    {
        if (!Visible)
        {
            Toggle();
        }

        if (Visible && _corpseFirst.TryGetValue(id, out var first) && IsInstanceValid(first) && first.IsInsideTree())
        {
            first.GrabFocus();
        }
    }

    /// <summary>Il testo a schermo di un esito: la chiave <c>error.&lt;codice&gt;</c>, o niente.</summary>
    public void ShowMessage(string? errorCode)
    {
        _messageCode = errorCode;
        RefreshMessage();
    }

    private void BuildSlots()
    {
        if (_carried is null || _slotButtons.Count == _carried.Inventory.Slots.Count)
        {
            return;
        }

        var group = new ButtonGroup();
        for (var index = 0; index < _carried.Inventory.Slots.Count; index++)
        {
            var slot = index;
            var button = new Button
            {
                ToggleMode = true,
                ButtonGroup = group,
                CustomMinimumSize = new Vector2(220, 0),
                ThemeTypeVariation = SlotVariation,
                AutoTranslateMode = AutoTranslateModeEnum.Disabled,
            };
            button.Pressed += () => _selected = slot;
            button.FocusEntered += () => ShowDetails(() => _carried?.Inventory.Slots[slot]);
            SlotGrid.AddChild(button);
            _slotButtons.Add(button);
        }
    }

    private void OnSelected(Action<int, ItemRules, CarriedItems> action)
    {
        if (_rules is null || _carried is null || _selected is not { } slot || IsHeld(_carried))
        {
            return;
        }

        if (_carried.Inventory.Slots[slot] is null)
        {
            ShowMessage(InventoryErrorCodes.SlotEmpty);
            return;
        }

        action(slot, _rules, _carried);
    }

    /// <summary>Mentre l'ospite decide una richiesta, o da morti, l'inventario non si tocca, e lo si dice.</summary>
    private bool IsHeld(CarriedItems carried)
    {
        if (carried.HeldBecause is not { } why)
        {
            return false;
        }

        ShowMessage(why);
        return true;
    }

    private void Unequip(EquipmentSlot slot)
    {
        if (_rules is null || _carried is null || IsHeld(_carried))
        {
            return;
        }

        Apply(_rules.Unequip(_carried.Equipment, slot, _carried.Inventory));
    }

    private void FillForTest()
    {
        if (_rules is null || _carried is null || _content is null || IsHeld(_carried))
        {
            return;
        }

        InventoryTestFill.Fill(_rules, _content, _carried.Inventory);
        Show(null, changed: true);
    }

    /// <summary>L'esito di una regola: riuscita, cambia e si salva; non riuscita, niente cambia e se ne mostra il motivo.</summary>
    private void Apply<T>(Result<T> result) =>
        Show(result.IsSuccess ? null : result.Errors[0].Code, changed: result.IsSuccess);

    private void Show(string? errorCode, bool changed)
    {
        Refresh();
        ShowMessage(errorCode);
        if (changed)
        {
            Changed?.Invoke();
        }
    }

    private void Refresh()
    {
        if (_carried is null || _content is null || _rules is null || !IsNodeReady())
        {
            return;
        }

        for (var index = 0; index < _slotButtons.Count; index++)
        {
            _slotButtons[index].Text = PileText(_carried.Inventory.Slots[index]) ?? CoveredText(index) ?? Tr("inventory.slot_empty");
            _slotButtons[index].Icon = IconOf(_carried.Inventory.Slots[index]);
        }

        WeaponButton.Text = Fill("inventory.weapon", ("item", PileText(_carried.Equipment.Weapon) ?? Tr("inventory.nothing_worn")));
        ArmorButton.Text = Fill("inventory.armor", ("item", PileText(_carried.Equipment.Armor) ?? Tr("inventory.nothing_worn")));
        WeaponButton.Icon = IconOf(_carried.Equipment.Weapon);
        ArmorButton.Icon = IconOf(_carried.Equipment.Armor);

        RebuildGround(_exchange?.GroundInReach() ?? []);
        RebuildCorpses(_exchange?.CorpsesInReach() ?? []);
        RebuildGiveTargets();
        RefreshStats();
        RefreshDetails();
        RefreshMessage();
    }

    /// <summary>
    /// Una cella coperta da un oggetto che comincia in un'altra (SNZ-198): ne dice il nome, perché non sembri libera. La griglia vera la
    /// disegna la schermata nuova (SNZ-81); qui le celle restano una lista.
    /// </summary>
    private string? CoveredText(int cell) =>
        _carried!.Inventory.CoveredBy(cell) is { } anchor && _carried.Inventory.Slots[anchor] is { } pile
            ? Fill("inventory.slot_covered", ("item", Tr(ContentTextKeys.NameKey(ContentTextKeys.ItemType, pile.ItemId.Value))))
            : null;

    /// <summary>Le pile a terra a portata adesso: se non sono più quelle a schermo, le voci cambiano.</summary>
    private void RefreshGround()
    {
        var ground = _exchange?.GroundInReach() ?? [];
        if (!ground.SequenceEqual(_ground))
        {
            RebuildGround(ground);
        }
    }

    private void RebuildGround(IReadOnlyList<GroundPile> ground)
    {
        _ground = ground;
        var controls = new List<Control>();
        foreach (var (id, pile) in ground)
        {
            var button = new Button { Text = ItemText.Of(pile), Icon = IconOf(pile), AutoTranslateMode = AutoTranslateModeEnum.Disabled };
            button.Pressed += () => _exchange?.PickUp(id);
            button.FocusEntered += () => ShowDetails(() => pile);
            controls.Add(button);
        }

        if (controls.Count == 0)
        {
            controls.Add(new Label { Text = Tr("inventory.ground_empty"), AutoTranslateMode = AutoTranslateModeEnum.Disabled });
        }

        Replace(GroundList, controls);
    }

    /// <summary>I corpi a portata adesso: un corpo che cambia rinasce con un altro numero, e basta guardare i numeri.</summary>
    private void RefreshCorpses()
    {
        var corpses = _exchange?.CorpsesInReach() ?? [];
        if (!corpses.Select(corpse => corpse.Id).SequenceEqual(_corpseIds))
        {
            RebuildCorpses(corpses);
        }
    }

    private void RebuildCorpses(IReadOnlyList<CorpseInReach> corpses)
    {
        _corpseIds = [.. corpses.Select(corpse => corpse.Id)];
        _corpseFirst.Clear();
        var controls = new List<Control>();
        foreach (var corpse in corpses)
        {
            var id = corpse.Id;
            var first = controls.Count + 1;
            controls.Add(new Label { Text = Fill("inventory.corpse", ("name", corpse.Name)), AutoTranslateMode = AutoTranslateModeEnum.Disabled });
            for (var index = 0; index < corpse.Items.Count; index++)
            {
                var (slot, pile) = (index, corpse.Items[index]);
                var button = new Button { Text = ItemText.Of(pile), AutoTranslateMode = AutoTranslateModeEnum.Disabled };
                button.Pressed += () => _exchange?.TakeFromCorpse(id, slot);
                button.FocusEntered += () => ShowDetails(() => pile);
                controls.Add(button);
            }

            var all = new Button { Text = Tr("inventory.corpse_take_all"), AutoTranslateMode = AutoTranslateModeEnum.Disabled };
            all.Pressed += () => _exchange?.TakeFromCorpse(id, null);
            controls.Add(all);
            _corpseFirst[id] = (Button)controls[first];
        }

        Replace(CorpseList, controls);
    }

    /// <summary>I compagni vicini adesso: se non sono più quelli a schermo, le voci «Dai» cambiano.</summary>
    private void RefreshCompanions()
    {
        if (_rules is null)
        {
            return;
        }

        var around = Companions.Around();
        var nearby = around.Companions.Where(companion => _rules.CanGive(around.Giver, companion.Position)).ToList();
        if (!nearby.Select(companion => companion.CharacterId).SequenceEqual(_nearby.Select(companion => companion.CharacterId)))
        {
            _nearby = nearby;
            RebuildGiveTargets();
        }
    }

    private void RebuildGiveTargets()
    {
        if (!IsNodeReady())
        {
            return;
        }

        var buttons = new List<Control>();
        foreach (var companion in _nearby)
        {
            var characterId = companion.CharacterId;
            var button = new Button { Text = Fill("inventory.give_to", ("name", companion.Name)), AutoTranslateMode = AutoTranslateModeEnum.Disabled };
            button.Pressed += () => OnSelected((slot, _, _) => _exchange?.Give(slot, characterId));
            buttons.Add(button);
        }

        // Senza nessuno a cui dare resta la voce, disattivata.
        GiveButton.Visible = buttons.Count == 0;
        Replace(GiveTargets, buttons);
    }

    /// <summary>
    /// Sostituisce i controlli di <paramref name="list"/>. Se uno di loro aveva il focus, il focus va al nuovo
    /// pulsante nella stessa posizione (o all'ultimo), e se non ne resta nessuno al primo posto: col
    /// controller la schermata si deve poter navigare sempre, anche dopo un cambio di lingua.
    /// </summary>
    private void Replace(Container list, List<Control> controls)
    {
        var old = list.GetChildren().OfType<Control>().ToList();
        var focused = old.FindIndex(control => control.HasFocus());
        foreach (var control in old)
        {
            list.RemoveChild(control);
            control.QueueFree();
        }

        foreach (var control in controls)
        {
            list.AddChild(control);
        }

        if (focused >= 0 && IsVisibleInTree())
        {
            var buttons = controls.OfType<Button>().ToList();
            Control? target = buttons.Count > 0 ? buttons[Math.Min(focused, buttons.Count - 1)] : FirstSlot;
            target?.GrabFocus();
        }
    }

    /// <summary>Aperta, la schermata non perde mai il focus: se nessuno dei suoi controlli lo ha, va al primo posto.</summary>
    private void KeepFocus()
    {
        var owner = GetViewport().GuiGetFocusOwner();
        if (owner is null || !IsAncestorOf(owner) || !owner.IsVisibleInTree())
        {
            FirstSlot?.GrabFocus();
        }
    }

    /// <summary>Livello ed esperienza, e le statistiche finali del combattente: qui non si somma niente.</summary>
    private ShownStats? ReadStats() => _progress is null || _stats is null
        ? null
        : new ShownStats(_progress(), _stats.Rounded(StatId.MaxHealth), _stats.Rounded(StatId.Damage), _stats.Rounded(StatId.DamageReduction));

    private void RefreshStats()
    {
        if (_content is null || !IsNodeReady() || ReadStats() is not { } stats)
        {
            return;
        }

        _shownStats = stats;
        var progress = stats.Progress;
        LevelLabel.Text = Fill("inventory.level", ("level", Number(progress.Level)));
        ExperienceLabel.Text = Progression.ExperienceForNextLevel(progress.Level, _content.Parameters.Progression) is { } next
            ? Fill("inventory.experience", ("experience", Number(progress.Experience)), ("next", Number(next)))
            : Fill("inventory.experience_max", ("experience", Number(progress.Experience)));
        MaxHealthLabel.Text = Fill("inventory.max_health", ("value", Number(stats.MaxHealth)));
        DamageLabel.Text = Fill("inventory.damage", ("value", Number(stats.Damage)));
        DefenseLabel.Text = Fill("inventory.defense", ("value", Number(stats.DamageReduction)));
    }

    private void ShowDetails(Func<ItemPile?> source)
    {
        _detailSource = source;
        RefreshDetails();
    }

    private void RefreshDetails()
    {
        if (_content is null || !IsNodeReady())
        {
            return;
        }

        var pile = _detailSource?.Invoke();
        Details.ShowItem(pile is null ? null : _content.Items.Get(pile.ItemId), pile?.Quantity ?? 0);
    }

    private void RefreshMessage()
    {
        if (!IsNodeReady())
        {
            return;
        }

        MessageLabel.Text = _messageCode is null ? string.Empty : Tr(ErrorKeyPrefix + _messageCode);
    }

    private static string? PileText(ItemPile? pile) => pile is null ? null : ItemText.Of(pile);

    private static Texture2D? IconOf(ItemPile? pile) => pile is null ? null : ItemIcon.Of(pile.ItemId);

    private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);

    private string Fill(string key, params (string Name, string Value)[] values) =>
        TextTemplate.Fill(Tr(key), values.ToDictionary(value => value.Name, value => value.Value));

    /// <summary>I valori della colonna delle statistiche, per riscriverli solo quando cambiano.</summary>
    private sealed record ShownStats(CharacterProgress Progress, int MaxHealth, int Damage, int DamageReduction);
}
