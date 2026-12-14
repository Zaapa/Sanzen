using System;
using System.Collections.Generic;
using Godot;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Registries;
using Sanzen.Gameplay;

namespace Sanzen.UI;

/// <summary>
/// La scelta dell'aspetto nella creazione del personaggio (SNZ-121): una riga per scelta, con «prima» e «dopo», il
/// personaggio vestito che cambia subito, e «A caso». Il personaggio si gira tenendo premuti i due pulsanti, trascinando
/// col mouse o con la levetta destra. Nodo sottile: le voci e il loro ordine sono di <see cref="AppearanceSlots"/>, e chi
/// veste è lo stesso <see cref="Wardrobe"/> della partita.
/// </summary>
public partial class AppearancePicker : HBoxContainer
{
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

    /// <summary>L'aspetto scelto; <c>null</c> se la schermata non ha chi veste.</summary>
    public CharacterAppearance? Chosen { get; private set; }

    public ModularRig Body => GetNode<ModularRig>("Preview/View/Viewport/Body");

    public SubViewportContainer View => GetNode<SubViewportContainer>("Preview/View");

    public Button TurnLeftButton => GetNode<Button>("Preview/Turn/Left");

    public Button TurnRightButton => GetNode<Button>("Preview/Turn/Right");

    public Button RandomButton => GetNode<Button>("Preview/Random");

    private GridContainer Rows => GetNode<GridContainer>("Rows");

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

    /// <summary>Le righe e il personaggio, dai dati di <paramref name="wardrobe"/>; senza, la scelta non si vede.</summary>
    public void Setup(Wardrobe? wardrobe)
    {
        _wardrobe = wardrobe;
        Visible = wardrobe is not null;
        if (_rows.Count == 0)
        {
            foreach (var slot in AppearanceSlots.All)
            {
                _rows.Add(slot, AddRow(slot));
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

    /// <summary>I pulsanti di una scelta: quello della voce prima e quello della voce dopo.</summary>
    public (Button Previous, Button Next) ButtonsOf(AppearanceSlot slot) => (_rows[slot].Previous, _rows[slot].Next);

    /// <summary>Il nome che si legge nella riga di una scelta.</summary>
    public Label NameOf(AppearanceSlot slot) => _rows[slot].Name;

    private void Turn(float degrees) => Body.RotateY(Mathf.DegToRad(degrees));

    private void Step(AppearanceSlot slot, int by) =>
        Choose(_wardrobe is null || Chosen is null ? null : AppearanceSlots.Step(_wardrobe.Content, Chosen, slot, by));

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
            row.Swatch.Color = AppearanceSlots.IsDye(slot) && _wardrobe.Content.Dyes.TryGet(new DyeId(id), out var dye)
                ? new Color(dye.MainTone)
                : Colors.Transparent;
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
        var (previous, next) = ButtonsOf(slot);
        previous.Disabled = next.Disabled = !enabled;
        previous.FocusMode = next.FocusMode = enabled ? FocusModeEnum.All : FocusModeEnum.None;
    }

    // Le righe sono tutte uguali: le fa il codice, coi testi come chiavi, che si traducono da sole.
    private Row AddRow(AppearanceSlot slot)
    {
        var previous = Arrow("<", slot, -1);
        var swatch = new ColorRect { CustomMinimumSize = new Vector2(16f, 16f), SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore };
        var name = new Label { SizeFlagsHorizontal = SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(130f, 0f) };
        var value = new HBoxContainer();
        value.AddChild(swatch);
        value.AddChild(name);
        var next = Arrow(">", slot, 1);
        Rows.AddChild(new Label { Text = TitleKey(slot) });
        Rows.AddChild(previous);
        Rows.AddChild(value);
        Rows.AddChild(next);
        return new Row(previous, swatch, name, next);
    }

    private Button Arrow(string text, AppearanceSlot slot, int by)
    {
        var arrow = new Button { Text = text, AutoTranslateMode = AutoTranslateModeEnum.Disabled, CustomMinimumSize = new Vector2(32f, 0f) };
        arrow.Pressed += () => Step(slot, by);
        return arrow;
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

    private sealed record Row(Button Previous, ColorRect Swatch, Label Name, Button Next);
}
