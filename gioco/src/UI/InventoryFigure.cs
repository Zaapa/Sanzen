using System;
using System.Collections.Generic;
using System.Globalization;
using Godot;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Rules.Combat;
using Sanzen.Core.Rules.Inventory;
using Sanzen.Gameplay;

namespace Sanzen.UI;

/// <summary>
/// La parte alta dell'inventario (SNZ-81): l'avatar 3D del personaggio, vestito come lui e girevole col mouse, con intorno gli slot
/// dell'equipaggiamento (a sinistra testa, collana, busto, gambe; a destra guanti, stivali, arma, mano secondaria) e sotto i quattro
/// posti del rombo delle scorciatoie (SNZ-220, al posto della cintura delle pozioni), su, destra, giù e sinistra, col tasto e il numero:
/// ci si lascia un consumabile preso dalla griglia. Gli otto slot sono gli otto posti delle regole (<see cref="EquipmentSlot"/>, SNZ-209), tutti vivi.
/// Col mouse (SNZ-251) un clic su uno slot sceglie e basta, Maiusc + clic chiede di togliere ciò che c'è (<see cref="SlotQuickPressed"/>);
/// A e Invio lo premono come prima. Il nome di ciò che è indossato lo dice il suggerimento della schermata, non quello del motore.
/// Nessuna regola: mostra e dice che cosa si preme.
/// </summary>
public partial class InventoryFigure : VBoxContainer
{
    private const string CaptionKeyPrefix = "inventory.slot.";
    private const string SlotVariation = "EquipSlot";

    // Gli slot ai fianchi dell'avatar, dall'alto: il testo è inventory.slot.<nome del posto>.
    private static readonly EquipmentSlot[] LeftSlots = [EquipmentSlot.Head, EquipmentSlot.Neck, EquipmentSlot.Chest, EquipmentSlot.Legs];
    private static readonly EquipmentSlot[] RightSlots = [EquipmentSlot.Hands, EquipmentSlot.Feet, EquipmentSlot.Weapon, EquipmentSlot.Offhand];

    private readonly Dictionary<EquipmentSlot, Button> _worn = [];
    private readonly Dictionary<EquipmentSlot, string> _wornText = [];
    private readonly List<Button> _quick = [];
    private readonly List<Label> _quickCounts = [];
    private bool _turning;

    /// <summary>Uno slot vivo premuto (A o Invio; col mouse no, SNZ-251).</summary>
    public event Action<EquipmentSlot>? SlotPressed;

    /// <summary>Maiusc + clic su uno slot vivo: ciò che c'è va tolto subito (SNZ-251).</summary>
    public event Action<EquipmentSlot>? SlotQuickPressed;

    /// <summary>Un posto del rombo premuto (A, Invio, clic).</summary>
    public event Action<QuickSlot>? QuickPressed;

    /// <summary>Il cursore è su uno slot vivo (focus o mouse).</summary>
    public event Action<EquipmentSlot, Control>? SlotPointed;

    /// <summary>Quanti gradi gira l'avatar per pixel di trascinamento.</summary>
    [Export]
    public float DegreesPerPixel { get; set; } = 0.6f;

    /// <summary>Lo slot di un posto dell'equipaggiamento.</summary>
    public Button SlotButton(EquipmentSlot slot) => _worn[slot];

    /// <summary>Il nome di ciò che è indossato in <paramref name="slot"/>, come lo scrive <see cref="ItemText"/>; vuoto se non c'è niente.</summary>
    public string WornText(EquipmentSlot slot) => _wornText.GetValueOrDefault(slot, string.Empty);

    /// <summary>Lo slot vivo di <paramref name="control"/>, se è uno dei suoi tasti, o <c>null</c>.</summary>
    public EquipmentSlot? SlotOf(Control? control)
    {
        foreach (var (slot, button) in _worn)
        {
            if (button == control)
            {
                return slot;
            }
        }

        return null;
    }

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

    /// <summary>Le icone di ciò che è indossato, con la cornice del suo grado (SNZ-272).</summary>
    public void ShowWorn(CharacterEquipment equipment)
    {
        ArgumentNullException.ThrowIfNull(equipment);
        foreach (var (slot, button) in _worn)
        {
            button.Icon = equipment[slot] is { } pile ? ItemIcon.Of(pile.ItemId) : null;
            ItemGradeFrame.Of(button)!.ThemeTypeVariation = ItemGradeFrame.VariationOf(equipment[slot]?.Grade ?? ItemGrade.Common);
            _wornText[slot] = equipment[slot] is { } worn ? ItemText.Of(worn) : string.Empty;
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

    private void AddSlots(VBoxContainer column, EquipmentSlot[] slots)
    {
        foreach (var slot in slots)
        {
            var name = EquipmentSlots.Name(slot);
            var cell = new VBoxContainer { Alignment = AlignmentMode.Center };
            cell.AddThemeConstantOverride("separation", 0);
            var button = Slot();
            button.Name = name;
            button.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
            button.Pressed += () => SlotPressed?.Invoke(slot);
            button.GuiInput += input => MouseOnSlot(slot, button, input);
            button.FocusEntered += () => SlotPointed?.Invoke(slot, button);
            button.MouseEntered += () => SlotPointed?.Invoke(slot, button);
            button.AddChild(ItemGradeFrame.New(ItemGrade.Common));
            _worn[slot] = button;
            cell.AddChild(button);
            cell.AddChild(new Label { Text = CaptionKeyPrefix + name, ThemeTypeVariation = "SmallLabel", HorizontalAlignment = HorizontalAlignment.Center });
            column.AddChild(cell);
        }
    }

    // Il tasto sinistro su uno slot non lo preme: lo sceglie (i dettagli lo seguono), e con Maiusc chiede di togliere ciò che c'è.
    private void MouseOnSlot(EquipmentSlot slot, Button button, InputEvent input)
    {
        if (input is not InputEventMouseButton { ButtonIndex: MouseButton.Left } click)
        {
            return;
        }

        button.AcceptEvent();
        if (!click.Pressed)
        {
            return;
        }

        button.GrabFocus();
        if (click.ShiftPressed)
        {
            SlotQuickPressed?.Invoke(slot);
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
