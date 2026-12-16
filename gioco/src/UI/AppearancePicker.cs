using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Registries;
using Sanzen.Gameplay;

namespace Sanzen.UI;

/// <summary>
/// L'aspetto nella schermata del personaggio (SNZ-121, SNZ-195): il personaggio grande, vestito, che cambia subito, e «A caso»;
/// il personaggio si gira tenendo premuti i due pulsanti, trascinando col mouse o con la levetta destra. Le scelte stanno nelle
/// schede della schermata (<see cref="CreationTabs"/>): per ogni scelta il titolo con la voce scelta, poi le voci. Una tinta è un
/// campione della tavolozza (<see cref="ColorSwatch"/>, i colori di <c>tinte.json</c>); un vestito, una capigliatura, una barba o
/// una faccia è un riquadro con la sua anteprima 3D (<see cref="PieceCard"/>, SNZ-195), coi colori scelti; la voce scelta resta
/// premuta. Le anteprime si fanno una volta e si ridisegnano solo quando cambia un colore (<see cref="AppearanceSlots.Preview"/>).
/// Nodo sottile: le voci e il loro ordine sono di <see cref="AppearanceSlots"/>, e chi veste è lo stesso <see cref="Wardrobe"/>
/// della partita.
/// </summary>
public partial class AppearancePicker : VBoxContainer
{
    private const string SwatchScene = "res://scenes/ui/color_swatch.tscn";
    private const string PieceScene = "res://scenes/ui/piece_card.tscn";
    private static readonly StringName AimLeft = "aim_left";
    private static readonly StringName AimRight = "aim_right";

    private readonly Dictionary<AppearanceSlot, Row> _rows = [];
    private readonly List<(AppearanceSlot Slot, PieceCard Card)> _pieces = [];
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

    /// <summary>Di quanto è girato il corpo nelle anteprime dei pezzi, per vederli un po' di lato.</summary>
    [Export]
    public float PreviewDegrees { get; set; }

    /// <summary>Quanto spazio c'è nell'anteprima attorno ai pezzi di una scelta, in proporzione.</summary>
    [Export]
    public float PreviewMargin { get; set; }

    /// <summary>Quanti metri vede almeno l'anteprima, anche di un pezzo piccolo come una barba.</summary>
    [Export]
    public float PreviewMinExtent { get; set; }

    /// <summary>L'aspetto scelto; <c>null</c> se la schermata non ha chi veste.</summary>
    public CharacterAppearance? Chosen { get; private set; }

    public ModularRig Body => GetNode<ModularRig>("Frame/View/Viewport/Body");

    public SubViewportContainer View => GetNode<SubViewportContainer>("Frame/View");

    public Button TurnLeftButton => GetNode<Button>("Turn/Left");

    public Button TurnRightButton => GetNode<Button>("Turn/Right");

    public Button RandomButton => GetNode<Button>("Random");

    /// <summary>I riquadri con l'anteprima, di tutte le scelte che non sono tinte; ci sono solo mentre la schermata si vede.</summary>
    public IReadOnlyList<PieceCard> Pieces => [.. _pieces.Select(piece => piece.Card)];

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

        DropPieces();
        Restart();
        if (IsVisibleInTree())
        {
            BuildPieces();
        }
    }

    public override void _Notification(int what)
    {
        if (what != NotificationVisibilityChanged || _rows.Count == 0)
        {
            return;
        }

        if (IsVisibleInTree())
        {
            BuildPieces();
        }
        else
        {
            DropPieces();
        }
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
        foreach (var (slot, card) in _pieces)
        {
            card.Wear(_wardrobe, AppearanceSlots.Preview(_wardrobe.Content, look, slot, card.PieceId));
        }
    }

    // Le anteprime di una scelta hanno tutte la stessa inquadratura: lo spazio che occupano tutti i suoi pezzi, visti da davanti.
    private void FramePieces()
    {
        foreach (var group in _pieces.GroupBy(piece => piece.Slot))
        {
            Aabb? box = null;
            foreach (var (slot, card) in group)
            {
                if (Shown(card.Body, slot) is { } mesh)
                {
                    var placed = Relative(mesh, card.Body) * mesh.GetAabb();
                    box = box is { } before ? before.Merge(placed) : placed;
                }
            }

            if (box is not { } found)
            {
                continue;
            }

            // Girato, il pezzo è largo quanto le sue due facce viste di sbieco.
            var turn = Mathf.DegToRad(PreviewDegrees);
            var width = (found.Size.X * Mathf.Abs(Mathf.Cos(turn))) + (found.Size.Z * Mathf.Abs(Mathf.Sin(turn)));
            var extent = Mathf.Max(PreviewMinExtent, Mathf.Max(found.Size.Y, width) * PreviewMargin);
            foreach (var (_, card) in group)
            {
                card.Frame(found.GetCenter(), extent, PreviewDegrees);
            }
        }
    }

    // La mesh che il pezzo della scelta mette addosso, o nessuna (senza barba, senza capelli).
    private static MeshInstance3D? Shown(ModularRig body, AppearanceSlot slot) => slot switch
    {
        AppearanceSlot.Eyes => body.Mounted(Wardrobe.FaceSocket)?.GetNodeOrNull<MeshInstance3D>("Skeleton3D/Mesh"),
        AppearanceSlot.Hair => Wardrobe.Worn(body, WearablePart.Hair),
        AppearanceSlot.Beard => Wardrobe.Worn(body, WearablePart.Beard),
        AppearanceSlot.Top => Wardrobe.Worn(body, WearablePart.Top),
        AppearanceSlot.Bottom => Wardrobe.Worn(body, WearablePart.Bottom),
        _ => Wardrobe.Worn(body, WearablePart.Shoes),
    };

    // Dove sta un nodo rispetto al corpo, anche fuori dall'albero.
    private static Transform3D Relative(Node3D node, Node3D root)
    {
        var transform = Transform3D.Identity;
        for (Node? at = node; at is not null && at != root; at = at.GetParent())
        {
            if (at is Node3D spatial)
            {
                transform = spatial.Transform * transform;
            }
        }

        return transform;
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
        var name = new Label { ThemeTypeVariation = "ValueLabel" };
        heading.AddChild(name);
        row.AddChild(heading);
        var flow = new HFlowContainer();
        flow.AddThemeConstantOverride("h_separation", OptionSeparation);
        flow.AddThemeConstantOverride("v_separation", OptionSeparation);
        row.AddChild(flow);
        var built = new Row(name, flow, []);
        if (AppearanceSlots.IsDye(slot))
        {
            foreach (var id in AppearanceSlots.Choices(wardrobe.Content, slot))
            {
                AddOption(built, slot, id, Swatch(wardrobe, slot, id));
            }
        }

        list.AddChild(row);
        return built;
    }

    private void AddOption(Row row, AppearanceSlot slot, string id, Button button)
    {
        button.Pressed += () => Pick(slot, id);
        row.Flow.AddChild(button);
        row.Options.Add((id, button));
    }

    // Le anteprime pesano (un mondo e un corpo per voce): si fanno quando la schermata si vede e si liberano quando non si vede più,
    // così il menu, «Continua» e la partita non le portano.
    private void BuildPieces()
    {
        if (_wardrobe is null || _pieces.Count > 0 || _rows.Count == 0)
        {
            return;
        }

        foreach (var (slot, row) in _rows.Where(row => !AppearanceSlots.IsDye(row.Key)))
        {
            foreach (var id in AppearanceSlots.Choices(_wardrobe.Content, slot))
            {
                AddOption(row, slot, id, Piece(slot, id));
            }
        }

        Choose(Chosen);
        FramePieces();
    }

    private void DropPieces()
    {
        foreach (var row in _rows.Where(row => !AppearanceSlots.IsDye(row.Key)).Select(row => row.Value))
        {
            foreach (var (_, button) in row.Options)
            {
                row.Flow.RemoveChild(button);
                button.QueueFree();
            }

            row.Options.Clear();
        }

        _pieces.Clear();
    }

    private PieceCard Piece(AppearanceSlot slot, string id)
    {
        var card = GameScenes.Instantiate<PieceCard>(PieceScene);
        card.SetPiece(id, AppearanceSlots.NameKey(slot, id));
        _pieces.Add((slot, card));
        return card;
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

    private sealed record Row(Label Name, HFlowContainer Flow, List<(string Id, Button Button)> Options);
}
