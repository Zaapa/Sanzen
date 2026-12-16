using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Registries;
using Sanzen.Gameplay;

namespace Sanzen.UI;

/// <summary>
/// L'aspetto nella schermata del personaggio (SNZ-121, SNZ-195): il personaggio grande, vestito, che cambia subito, e «A caso»;
/// il personaggio si gira tenendo premuti i due pulsanti, trascinando col mouse o con la levetta destra. Le scelte stanno nelle
/// schede della schermata (<see cref="CreationTabs"/>): per ogni scelta il titolo con la voce scelta, poi le voci. Una tinta è un
/// campione della tavolozza (<see cref="ColorSwatch"/>, i colori di <c>tinte.json</c>), un vestito o una forma un pulsante col
/// nome; la voce scelta resta premuta. Nodo sottile: le voci e il loro ordine sono di <see cref="AppearanceSlots"/>, e chi veste è
/// lo stesso <see cref="Wardrobe"/> della partita.
/// </summary>
public partial class AppearancePicker : VBoxContainer
{
    private const string SwatchScene = "res://scenes/ui/color_swatch.tscn";
    private static readonly StringName AimLeft = "aim_left";
    private static readonly StringName AimRight = "aim_right";

    private readonly Dictionary<AppearanceSlot, Row> _rows = [];
    private Wardrobe? _wardrobe;

    // Presi una volta: cercarli a ogni fotogramma lascerebbe un percorso al GC.
    private Button? _turnLeft;
    private Button? _turnRight;

    /// <summary>Di quanto si gira il personaggio a ogni secondo, coi pulsanti o con la levetta.</summary>
    [Export]
    public float TurnDegreesPerSecond { get; set; }

    /// <summary>Di quanto si gira subito a ogni pressione di un pulsante.</summary>
    [Export]
    public float TurnStepDegrees { get; set; }

    /// <summary>Di quanto si gira per ogni pixel trascinato.</summary>
    [Export]
    public float TurnDegreesPerPixel { get; set; }

    /// <summary>Come è girato all'apertura: un po' di lato, si vede anche il fianco.</summary>
    [Export]
    public float StartDegrees { get; set; }

    /// <summary>Lo spazio fra una scelta e l'altra nella scheda.</summary>
    [Export]
    public int RowSeparation { get; set; }

    /// <summary>Lo spazio fra le voci di una scelta.</summary>
    [Export]
    public int OptionSeparation { get; set; }

    /// <summary>L'aspetto scelto; <c>null</c> se la schermata non ha chi veste.</summary>
    public CharacterAppearance? Chosen { get; private set; }

    public ModularRig Body => GetNode<ModularRig>("View/Viewport/Body");

    public SubViewportContainer View => GetNode<SubViewportContainer>("View");

    public Button TurnLeftButton => GetNode<Button>("Turn/Left");

    public Button TurnRightButton => GetNode<Button>("Turn/Right");

    public Button RandomButton => GetNode<Button>("Random");

    public override void _Ready()
    {
        _turnLeft = TurnLeftButton;
        _turnRight = TurnRightButton;
        _turnLeft.ButtonDown += () => Turn(-TurnStepDegrees);
        _turnRight.ButtonDown += () => Turn(TurnStepDegrees);
        RandomButton.Pressed += () => Choose(_wardrobe is null ? null : Appearances.Random(_wardrobe.Content, Random.Shared.Next));
        View.GuiInput += @event =>
        {
            if (@event is InputEventMouseMotion motion && motion.ButtonMask.HasFlag(MouseButtonMask.Left))
            {
                Turn(motion.Relative.X * TurnDegreesPerPixel);
            }
        };
    }

    public override void _Process(double delta)
    {
        if (!IsVisibleInTree())
        {
            return;
        }

        var turn = Input.GetAxis(AimLeft, AimRight) + (_turnRight!.IsPressed() ? 1f : 0f) - (_turnLeft!.IsPressed() ? 1f : 0f);
        if (!Mathf.IsZeroApprox(turn))
        {
            Turn(turn * TurnDegreesPerSecond * (float)delta);
        }
    }

    /// <summary>
    /// Le scelte e il personaggio, dai dati di <paramref name="wardrobe"/>: le scelte di ogni scheda vanno nel contenitore che dà
    /// <paramref name="listOf"/>. Senza chi veste, l'aspetto non si vede e non si sceglie.
    /// </summary>
    public void Setup(Wardrobe? wardrobe, Func<CreationTab, Container> listOf)
    {
        ArgumentNullException.ThrowIfNull(listOf);
        _wardrobe = wardrobe;
        Visible = wardrobe is not null;
        if (_rows.Count == 0 && wardrobe is not null)
        {
            foreach (var tab in CreationTabs.All)
            {
                var list = listOf(tab);
                foreach (var slot in CreationTabs.SlotsOf(tab))
                {
                    _rows.Add(slot, AddRow(list, wardrobe, slot));
                }
            }
        }

        Restart();
    }

    /// <summary>Si ricomincia dall'aspetto di partenza, visto da dove si apre la schermata.</summary>
    public void Restart()
    {
        Body.Rotation = new Vector3(0f, Mathf.DegToRad(StartDegrees), 0f);
        Choose(_wardrobe is null ? null : Appearances.Starting(_wardrobe.Content));
    }

    /// <summary>Il personaggio ha addosso i pezzi di questa classe (SNZ-5).</summary>
    public void ShowClass(string characterClass) => _wardrobe?.Outfits.Wear(Body, characterClass);

    /// <summary>Le voci di una scelta, nell'ordine dei dati: campioni per le tinte, pulsanti col nome per il resto.</summary>
    public IReadOnlyList<Button> OptionsOf(AppearanceSlot slot) => _rows.TryGetValue(slot, out var row) ? [.. row.Options.Select(option => option.Button)] : [];

    /// <summary>Il nome della voce scelta, che si legge nel titolo della scelta.</summary>
    public Label NameOf(AppearanceSlot slot) => _rows[slot].Name;

    private void Turn(float degrees) => Body.RotateY(Mathf.DegToRad(degrees));

    private void Pick(AppearanceSlot slot, string id) => Choose(Chosen is null ? null : AppearanceSlots.With(Chosen, slot, id));

    private void Choose(CharacterAppearance? look)
    {
        Chosen = look;
        if (look is null || _wardrobe is null)
        {
            return;
        }

        foreach (var (slot, row) in _rows)
        {
            var id = AppearanceSlots.Chosen(look, slot);
            row.Name.Text = AppearanceSlots.NameKey(slot, id);
            foreach (var (optionId, button) in row.Options)
            {
                button.SetPressedNoSignal(optionId == id);
            }
        }

        // Il colore di ciò che non si porta non si vede: non si sceglie.
        Enable(AppearanceSlot.HairDye, IsWorn(look.Hair) || IsWorn(look.Beard));
        Enable(AppearanceSlot.TopDye, IsWorn(look.Top));
        Enable(AppearanceSlot.BottomDye, IsWorn(look.Bottom));
        Enable(AppearanceSlot.ShoesDye, IsWorn(look.Shoes));
        _wardrobe.Dress(Body, look);
    }

    private bool IsWorn(WearableId id) => _wardrobe!.Content.Wearables.TryGet(id, out var wearable) && wearable.Model is not null;

    private void Enable(AppearanceSlot slot, bool enabled)
    {
        foreach (var button in OptionsOf(slot))
        {
            button.Disabled = !enabled;
            button.FocusMode = enabled ? FocusModeEnum.All : FocusModeEnum.None;
        }
    }

    // Le scelte sono tutte uguali: le fa il codice, coi testi come chiavi, che si traducono da sole.
    private Row AddRow(Container list, Wardrobe wardrobe, AppearanceSlot slot)
    {
        var row = new VBoxContainer();
        row.AddThemeConstantOverride("separation", RowSeparation);
        var heading = new HBoxContainer();
        heading.AddChild(new Label { Text = TitleKey(slot) });
        var name = new Label { ThemeTypeVariation = "HeaderSmall" };
        heading.AddChild(name);
        row.AddChild(heading);
        var flow = new HFlowContainer();
        flow.AddThemeConstantOverride("h_separation", OptionSeparation);
        flow.AddThemeConstantOverride("v_separation", OptionSeparation);
        row.AddChild(flow);
        var options = new List<(string Id, Button Button)>();
        foreach (var id in AppearanceSlots.Choices(wardrobe.Content, slot))
        {
            var button = AppearanceSlots.IsDye(slot) ? Swatch(wardrobe, slot, id) : new Button { Text = AppearanceSlots.NameKey(slot, id), ToggleMode = true };
            button.Pressed += () => Pick(slot, id);
            flow.AddChild(button);
            options.Add((id, button));
        }

        list.AddChild(row);
        return new Row(name, options);
    }

    private static ColorSwatch Swatch(Wardrobe wardrobe, AppearanceSlot slot, string id)
    {
        var swatch = GameScenes.Instantiate<ColorSwatch>(SwatchScene);
        swatch.TooltipText = AppearanceSlots.NameKey(slot, id);
        swatch.Paint(id, new Color(wardrobe.Content.Dyes.Get(new DyeId(id)).MainTone));
        return swatch;
    }

    private static string TitleKey(AppearanceSlot slot) => slot switch
    {
        AppearanceSlot.Skin => "menu.create.skin",
        AppearanceSlot.Hair => "menu.create.hair",
        AppearanceSlot.HairDye => "menu.create.hair_dye",
        AppearanceSlot.Beard => "menu.create.beard",
        AppearanceSlot.Eyes => "menu.create.eyes",
        AppearanceSlot.EyesDye => "menu.create.eyes_dye",
        AppearanceSlot.Top => "menu.create.top",
        AppearanceSlot.TopDye => "menu.create.top_dye",
        AppearanceSlot.Bottom => "menu.create.bottom",
        AppearanceSlot.BottomDye => "menu.create.bottom_dye",
        AppearanceSlot.Shoes => "menu.create.shoes",
        _ => "menu.create.shoes_dye",
    };

    private sealed record Row(Label Name, IReadOnlyList<(string Id, Button Button)> Options);
}
