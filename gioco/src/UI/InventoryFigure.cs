using System;
using System.Collections.Generic;
using System.Globalization;
using Godot;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Rules.Inventory;
using Sanzen.Gameplay;

namespace Sanzen.UI;

/// <summary>
/// La parte alta dell'inventario (SNZ-81): l'avatar 3D del personaggio, vestito come lui e girevole col mouse, con intorno gli slot
/// dell'equipaggiamento (a sinistra testa, collana, busto, gambe; a destra guanti, stivali, arma, mano secondaria) e sotto la cintura
/// delle pozioni. Le regole di oggi hanno due posti, l'arma e l'armatura (<see cref="EquipmentSlot"/>): sono vivi l'arma e il busto,
/// gli altri slot ci sono ma spenti, finché i dati non avranno oggetti per loro. Nessuna regola: mostra e dice che cosa si preme.
/// </summary>
public partial class InventoryFigure : VBoxContainer
{
    private const string CaptionKeyPrefix = "inventory.slot.";
    private const string SlotVariation = "EquipSlot";
    private const int BeltSize = 4;
    private static readonly StringName PotionAction = "use_potion";

    // Gli slot ai fianchi dell'avatar, dall'alto: il testo è inventory.slot.<nome>, il posto delle regole se c'è.
    private static readonly (string Name, EquipmentSlot? Slot)[] LeftSlots = [("head", null), ("neck", null), ("chest", EquipmentSlot.Armor), ("legs", null)];
    private static readonly (string Name, EquipmentSlot? Slot)[] RightSlots = [("hands", null), ("feet", null), ("weapon", EquipmentSlot.Weapon), ("offhand", null)];

    private readonly Dictionary<EquipmentSlot, Button> _worn = [];
    private readonly List<Button> _belt = [];
    private readonly List<Label> _beltCounts = [];
    private bool _turning;

    /// <summary>Uno slot vivo premuto (A, Invio, clic).</summary>
    public event Action<EquipmentSlot>? SlotPressed;

    /// <summary>Il cursore è su uno slot vivo (focus o mouse).</summary>
    public event Action<EquipmentSlot, Control>? SlotPointed;

    /// <summary>Quanti gradi gira l'avatar per pixel di trascinamento.</summary>
    [Export]
    public float DegreesPerPixel { get; set; } = 0.6f;

    public Button WeaponSlot => _worn[EquipmentSlot.Weapon];

    public Button ArmorSlot => _worn[EquipmentSlot.Armor];

    /// <summary>La cintura: il primo posto è la pozione che si beve per prima, col numero e il tasto; gli altri restano vuoti.</summary>
    public IReadOnlyList<Button> BeltSlots => _belt;

    public SubViewportContainer Avatar => GetNode<SubViewportContainer>("Row/Avatar");

    public ModularRig Body => GetNode<ModularRig>("Row/Avatar/Viewport/Body");

    public override void _Ready()
    {
        AddSlots(GetNode<VBoxContainer>("Row/Left"), LeftSlots);
        AddSlots(GetNode<VBoxContainer>("Row/Right"), RightSlots);
        var belt = GetNode<HBoxContainer>("Belt");
        for (var i = 0; i < BeltSize; i++)
        {
            var slot = Slot();
            slot.Disabled = i > 0;
            slot.FocusMode = FocusModeEnum.None;
            var count = Corner(HorizontalAlignment.Right, VerticalAlignment.Bottom);
            slot.AddChild(count);
            if (i == 0)
            {
                var key = Corner(HorizontalAlignment.Left, VerticalAlignment.Top);
                key.Text = KeyOf(PotionAction);
                slot.AddChild(key);
            }

            belt.AddChild(slot);
            _belt.Add(slot);
            _beltCounts.Add(count);
        }

        Avatar.GuiInput += Turn;
    }

    /// <summary>Le icone di ciò che è indossato.</summary>
    public void ShowWorn(CharacterEquipment equipment)
    {
        ArgumentNullException.ThrowIfNull(equipment);
        foreach (var (slot, button) in _worn)
        {
            button.Icon = equipment[slot] is { } pile ? ItemIcon.Of(pile.ItemId) : null;
            button.TooltipText = equipment[slot] is { } worn ? ItemText.Of(worn) : string.Empty;
        }
    }

    /// <summary>La cintura: la pozione che si beve per prima e quante se ne hanno addosso.</summary>
    public void ShowBelt(ItemId? potion, int count)
    {
        _belt[0].Icon = potion is { } shown ? ItemIcon.Of(shown) : null;
        _beltCounts[0].Text = potion is null ? string.Empty : count.ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>Lo slot vivo sotto il punto <paramref name="global"/> dello schermo, o <c>null</c>.</summary>
    public EquipmentSlot? SlotAt(Vector2 global)
    {
        foreach (var (slot, button) in _worn)
        {
            if (button.GetGlobalRect().HasPoint(global))
            {
                return slot;
            }
        }

        return null;
    }

    private void AddSlots(VBoxContainer column, (string Name, EquipmentSlot? Slot)[] slots)
    {
        foreach (var (name, live) in slots)
        {
            var cell = new VBoxContainer { Alignment = AlignmentMode.Center };
            cell.AddThemeConstantOverride("separation", 0);
            var button = Slot();
            button.Name = name;
            button.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
            if (live is { } slot)
            {
                button.Pressed += () => SlotPressed?.Invoke(slot);
                button.FocusEntered += () => SlotPointed?.Invoke(slot, button);
                button.MouseEntered += () => SlotPointed?.Invoke(slot, button);
                _worn[slot] = button;
            }
            else
            {
                button.Disabled = true;
                button.FocusMode = FocusModeEnum.None;
            }

            cell.AddChild(button);
            cell.AddChild(new Label { Text = CaptionKeyPrefix + name, ThemeTypeVariation = "SmallLabel", HorizontalAlignment = HorizontalAlignment.Center });
            column.AddChild(cell);
        }
    }

    private static Button Slot() => new()
    {
        ThemeTypeVariation = SlotVariation,
        CustomMinimumSize = new Vector2(64, 64),
        ExpandIcon = true,
        IconAlignment = HorizontalAlignment.Center,
        TextureFilter = TextureFilterEnum.Nearest,
        AutoTranslateMode = AutoTranslateModeEnum.Disabled,
    };

    private static Label Corner(HorizontalAlignment horizontal, VerticalAlignment vertical)
    {
        var label = new Label
        {
            ThemeTypeVariation = "StackLabel",
            HorizontalAlignment = horizontal,
            VerticalAlignment = vertical,
            AutoTranslateMode = AutoTranslateModeEnum.Disabled,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        label.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        label.OffsetLeft = 4;
        label.OffsetRight = -4;
        return label;
    }

    // Il tasto della tastiera di un'azione, come lo scrive il sistema («R»); vuoto se non ne ha.
    private static string KeyOf(StringName action)
    {
        foreach (var input in InputMap.ActionGetEvents(action))
        {
            if (input is InputEventKey key)
            {
                // Il tasto fisico col suo nome sulla tastiera di riferimento: senza finestra il motore non sa la disposizione.
                return OS.GetKeycodeString(key.PhysicalKeycode != Key.None ? key.PhysicalKeycode : key.Keycode);
            }
        }

        return string.Empty;
    }

    // Trascinando col tasto sinistro sull'avatar, il personaggio gira.
    private void Turn(InputEvent @event)
    {
        switch (@event)
        {
            case InputEventMouseButton { ButtonIndex: MouseButton.Left } button:
                _turning = button.Pressed;
                Avatar.AcceptEvent();
                break;
            case InputEventMouseMotion motion when _turning:
                Body.RotateY(Mathf.DegToRad(motion.Relative.X * DegreesPerPixel));
                Avatar.AcceptEvent();
                break;
        }
    }
}
