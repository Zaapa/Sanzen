using System;
using System.Collections.Generic;
using System.Globalization;
using Godot;
using Sanzen.Core.Rules.Combat;
using Sanzen.Core.Rules.Inventory;
using Sanzen.Gameplay;

namespace Sanzen.UI;

/// <summary>
/// La parte alta dell'inventario (SNZ-81): l'avatar 3D del personaggio, vestito come lui e girevole col mouse, con intorno gli slot
/// dell'equipaggiamento (a sinistra testa, collana, busto, gambe; a destra guanti, stivali, arma, mano secondaria) e sotto i quattro
/// posti del rombo delle scorciatoie (SNZ-220, al posto della cintura delle pozioni), su, destra, giù e sinistra, col tasto e il numero:
/// ci si lascia un consumabile preso dalla griglia. Le regole di oggi hanno due posti, l'arma e l'armatura (<see cref="EquipmentSlot"/>): sono vivi l'arma e il busto,
/// gli altri slot ci sono ma spenti, finché i dati non avranno oggetti per loro. Nessuna regola: mostra e dice che cosa si preme.
/// </summary>
public partial class InventoryFigure : VBoxContainer
{
    private const string CaptionKeyPrefix = "inventory.slot.";
    private const string SlotVariation = "EquipSlot";

    // Gli slot ai fianchi dell'avatar, dall'alto: il testo è inventory.slot.<nome>, il posto delle regole se c'è.
    private static readonly (string Name, EquipmentSlot? Slot)[] LeftSlots = [("head", null), ("neck", null), ("chest", EquipmentSlot.Armor), ("legs", null)];
    private static readonly (string Name, EquipmentSlot? Slot)[] RightSlots = [("hands", null), ("feet", null), ("weapon", EquipmentSlot.Weapon), ("offhand", null)];

    private readonly Dictionary<EquipmentSlot, Button> _worn = [];
    private readonly List<Button> _quick = [];
    private readonly List<Label> _quickCounts = [];
    private bool _turning;

    /// <summary>Uno slot vivo premuto (A, Invio, clic).</summary>
    public event Action<EquipmentSlot>? SlotPressed;

    /// <summary>Un posto del rombo premuto (A, Invio, clic).</summary>
    public event Action<QuickSlot>? QuickPressed;

    /// <summary>Il cursore è su uno slot vivo (focus o mouse).</summary>
    public event Action<EquipmentSlot, Control>? SlotPointed;

    /// <summary>Quanti gradi gira l'avatar per pixel di trascinamento.</summary>
    [Export]
    public float DegreesPerPixel { get; set; } = 0.6f;

    public Button WeaponSlot => _worn[EquipmentSlot.Weapon];

    public Button ArmorSlot => _worn[EquipmentSlot.Armor];

    /// <summary>I posti del rombo, nell'ordine di <see cref="QuickSlot"/>, col tasto e il numero.</summary>
    public IReadOnlyList<Button> QuickSlots => _quick;

    public SubViewportContainer Avatar => GetNode<SubViewportContainer>("Row/Avatar");

    public ModularRig Body => GetNode<ModularRig>("Row/Avatar/Viewport/Body");

    public override void _Ready()
    {
        AddSlots(GetNode<VBoxContainer>("Row/Left"), LeftSlots);
        AddSlots(GetNode<VBoxContainer>("Row/Right"), RightSlots);
        var row = GetNode<HBoxContainer>("Quick");
        for (var i = 0; i < QuickBar.Size; i++)
        {
            var place = (QuickSlot)i;
            var slot = Slot();
            slot.Name = place.ToString();
            var key = Corner(HorizontalAlignment.Left, VerticalAlignment.Top);
            key.Text = KeyOf(PlayerCombat.QuickActions[i]);
            slot.AddChild(key);
            var count = Corner(HorizontalAlignment.Right, VerticalAlignment.Bottom);
            slot.AddChild(count);
            slot.Pressed += () => QuickPressed?.Invoke(place);
            row.AddChild(slot);
            _quick.Add(slot);
            _quickCounts.Add(count);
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

    /// <summary>Il rombo: l'oggetto di ogni posto e quanti se ne hanno addosso.</summary>
    public void ShowQuick(QuickBarKeeper quick)
    {
        ArgumentNullException.ThrowIfNull(quick);
        var shown = quick.Shown;
        for (var i = 0; i < QuickBar.Size; i++)
        {
            var item = shown[(QuickSlot)i];
            _quick[i].Icon = item is { } held ? ItemIcon.Of(held) : null;
            _quick[i].TooltipText = item is { } named ? ItemText.Name(named) : string.Empty;
            _quickCounts[i].Text = item is null ? string.Empty : quick.CountAt((QuickSlot)i).ToString(CultureInfo.InvariantCulture);
        }
    }

    /// <summary>Il posto del rombo sotto il punto <paramref name="global"/> dello schermo, o <c>null</c>.</summary>
    public QuickSlot? QuickAt(Vector2 global)
    {
        for (var i = 0; i < _quick.Count; i++)
        {
            if (_quick[i].GetGlobalRect().HasPoint(global))
            {
                return (QuickSlot)i;
            }
        }

        return null;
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

    /// <summary>Un'etichetta nell'angolo di uno slot: il tasto in alto a sinistra, il numero in basso a destra (anche nel rombo dell'HUD).</summary>
    internal static Label Corner(HorizontalAlignment horizontal, VerticalAlignment vertical)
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

    /// <summary>Il tasto della tastiera di un'azione, come lo scrive il sistema («1»); vuoto se non ne ha.</summary>
    internal static string KeyOf(StringName action)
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
