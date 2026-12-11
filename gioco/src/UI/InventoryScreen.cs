using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Common;
using Sanzen.Core.Data.Localization;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Rules.Inventory;
using Sanzen.Gameplay;

namespace Sanzen.UI;

/// <summary>
/// L'inventario minimo della scena di prova (T-015), per provare a occhio le regole: si apre e si chiude con
/// l'azione <c>inventory_toggle</c> (tasto I, Back del controller), si chiude anche con Indietro. Mostra i
/// posti e le pile, l'arma e l'armatura col loro effetto, il mucchio a terra; si sceglie un posto e poi
/// un'azione (indossa, lascia a terra), si preme l'arma o l'armatura per toglierla e una pila a terra per
/// raccoglierla. Dare a un compagno resta disattivato finché nella scena non ci sono compagni (T-016). Il
/// nodo non ha regole: chiama <see cref="ItemRules"/> e mostra l'esito, col testo
/// <c>error.&lt;codice&gt;</c> («Inventario pieno», «Non adatta alla tua classe»). La schermata completa è
/// di T-016.
/// </summary>
public partial class InventoryScreen : PanelContainer
{
    private const string ErrorKeyPrefix = "error.";
    private static readonly StringName ToggleAction = "inventory_toggle";
    private static readonly StringName CancelAction = "ui_cancel";

    private readonly List<Button> _slotButtons = [];
    private ItemRules? _rules;
    private CarriedItems? _carried;
    private ContentDb? _content;
    private int? _selected;
    private string? _messageCode;

    /// <summary>Dopo ogni cambio riuscito: chi ha aperto la schermata salva.</summary>
    public event Action? Changed;

    /// <summary>Il mucchio a terra della scena di prova: non si salva (gli oggetti a terra veri arrivano col mondo).</summary>
    public LooseItems Ground { get; } = new();

    public GridContainer SlotGrid => GetNode<GridContainer>("Box/Slots");

    public IReadOnlyList<Button> SlotButtons => _slotButtons;

    public Button WeaponButton => GetNode<Button>("Box/Equipment/Weapon");

    public Button ArmorButton => GetNode<Button>("Box/Equipment/Armor");

    public Label BonusLabel => GetNode<Label>("Box/Bonus");

    public Button EquipButton => GetNode<Button>("Box/Actions/Equip");

    public Button DropButton => GetNode<Button>("Box/Actions/Drop");

    public Button GiveButton => GetNode<Button>("Box/Actions/Give");

    public Button FillButton => GetNode<Button>("Box/Actions/Fill");

    public VBoxContainer GroundList => GetNode<VBoxContainer>("Box/Ground");

    public Label MessageLabel => GetNode<Label>("Box/Message");

    public IReadOnlyList<Button> GroundButtons => [.. GroundList.GetChildren().OfType<Button>()];

    /// <summary>Ciò che il personaggio ha addosso, come lo vedono le regole.</summary>
    public CarriedItems? Carried => _carried;

    /// <summary>Le regole, ciò che il personaggio ha addosso e i registri (per i nomi e il comando di prova).</summary>
    public void Setup(ItemRules rules, CarriedItems carried, ContentDb content)
    {
        _rules = rules;
        _carried = carried;
        _content = content;
        if (IsNodeReady())
        {
            BuildSlots();
            Refresh();
        }
    }

    public override void _EnterTree() => Localization.LanguageChanged += Refresh;

    public override void _ExitTree() => Localization.LanguageChanged -= Refresh;

    public override void _Ready()
    {
        Visible = false;
        EquipButton.Pressed += () => OnSelected((slot, rules, carried) => Apply(rules.Equip(carried.Inventory, slot, carried.Equipment, carried.CharacterClass)));
        DropButton.Pressed += () => OnSelected((slot, rules, carried) => Apply(rules.Drop(carried.Inventory, slot, carried.Inventory.Slots[slot]!.Quantity, Ground)));
        WeaponButton.Pressed += () => Unequip(EquipmentSlot.Weapon);
        ArmorButton.Pressed += () => Unequip(EquipmentSlot.Armor);
        GiveButton.Disabled = true;
        FillButton.Visible = OS.IsDebugBuild();
        FillButton.Pressed += FillForTest;
        BuildSlots();
        Refresh();
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event.IsActionPressed(ToggleAction))
        {
            GetViewport().SetInputAsHandled();
            Toggle();
        }
        else if (Visible && @event.IsActionPressed(CancelAction))
        {
            GetViewport().SetInputAsHandled();
            Toggle();
        }
    }

    /// <summary>Apre o chiude la schermata; aperta, il focus va sul primo posto.</summary>
    public void Toggle()
    {
        Visible = !Visible && _carried is not null;
        ShowMessage(null);
        if (Visible)
        {
            Refresh();
            _slotButtons.FirstOrDefault()?.GrabFocus();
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
                CustomMinimumSize = new Vector2(150, 0),
                AutoTranslateMode = AutoTranslateModeEnum.Disabled,
            };
            button.Pressed += () => _selected = slot;
            SlotGrid.AddChild(button);
            _slotButtons.Add(button);
        }
    }

    private void OnSelected(Action<int, ItemRules, CarriedItems> action)
    {
        if (_rules is null || _carried is null || _selected is not { } slot)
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

    private void Unequip(EquipmentSlot slot)
    {
        if (_rules is null || _carried is null)
        {
            return;
        }

        Apply(_rules.Unequip(_carried.Equipment, slot, _carried.Inventory));
    }

    private void PickUp(int groundSlot)
    {
        if (_rules is null || _carried is null || Ground.Slots[groundSlot] is not { } pile)
        {
            return;
        }

        // La posizione del pulsante premuto fra quelli a terra: Refresh li ricrea, e il focus va rimesso.
        var position = Ground.Slots.Take(groundSlot).Count(slot => slot is not null);

        // Ciò che non entra resta a terra, e lo si dice: «Inventario pieno».
        var picked = _rules.PickUp(Ground, groundSlot, pile.Quantity, _carried.Inventory);
        if (picked.IsSuccess && picked.Value < pile.Quantity)
        {
            Show(InventoryErrorCodes.InventoryFull, changed: true);
        }
        else
        {
            Apply(picked);
        }

        FocusGroundOrFirstSlot(position);
    }

    /// <summary>
    /// Dopo una raccolta il focus va sul pulsante a terra nella stessa posizione (o sull'ultimo), e se a terra
    /// non resta niente sul primo posto: col controller la schermata si deve poter navigare ancora.
    /// </summary>
    private void FocusGroundOrFirstSlot(int position)
    {
        if (!IsVisibleInTree())
        {
            return;
        }

        var buttons = GroundButtons;
        Control? target = buttons.Count > 0 ? buttons[Math.Min(position, buttons.Count - 1)] : _slotButtons.FirstOrDefault();
        target?.GrabFocus();
    }

    private void FillForTest()
    {
        if (_rules is null || _carried is null || _content is null)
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
            _slotButtons[index].Text = PileText(_carried.Inventory.Slots[index]) ?? Tr("inventory.slot_empty");
        }

        WeaponButton.Text = Fill("inventory.weapon", ("item", PileText(_carried.Equipment.Weapon) ?? Tr("inventory.nothing_worn")));
        ArmorButton.Text = Fill("inventory.armor", ("item", PileText(_carried.Equipment.Armor) ?? Tr("inventory.nothing_worn")));
        var bonus = _rules.BonusOf(_carried.Equipment);
        BonusLabel.Text = Fill(
            "inventory.bonus",
            ("damage", bonus.Damage.ToString(CultureInfo.InvariantCulture)),
            ("reduction", bonus.DamageReduction.ToString(CultureInfo.InvariantCulture)));

        foreach (var child in GroundList.GetChildren())
        {
            GroundList.RemoveChild(child);
            child.QueueFree();
        }

        var slots = Ground.Slots;
        for (var index = 0; index < slots.Count; index++)
        {
            if (slots[index] is { } pile)
            {
                var groundSlot = index;
                var button = new Button { Text = PileText(pile), AutoTranslateMode = AutoTranslateModeEnum.Disabled };
                button.Pressed += () => PickUp(groundSlot);
                GroundList.AddChild(button);
            }
        }

        if (GroundList.GetChildCount() == 0)
        {
            GroundList.AddChild(new Label { Text = Tr("inventory.ground_empty"), AutoTranslateMode = AutoTranslateModeEnum.Disabled });
        }

        RefreshMessage();
    }

    private void RefreshMessage()
    {
        if (!IsNodeReady())
        {
            return;
        }

        MessageLabel.Text = _messageCode is null ? string.Empty : Tr(ErrorKeyPrefix + _messageCode);
    }

    private string? PileText(ItemPile? pile) => pile is null
        ? null
        : Fill("inventory.pile", ("item", Tr(ContentTextKeys.NameKey(ContentTextKeys.ItemType, pile.ItemId.Value))), ("quantity", pile.Quantity.ToString(CultureInfo.InvariantCulture)));

    private string Fill(string key, params (string Name, string Value)[] values) =>
        TextTemplate.Fill(Tr(key), values.ToDictionary(value => value.Name, value => value.Value));
}
