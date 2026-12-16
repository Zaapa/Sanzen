using System;
using System.Collections.Generic;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Localization;
using Sanzen.World;

namespace Sanzen.UI.Directions;

/// <summary>
/// La prova delle direzioni dell'interfaccia (SNZ-194), solo coi comandi di prova: <see cref="CycleKey"/> passa da
/// quella di oggi («spenta») ad A, B, C e di nuovo a quella di oggi, senza riavviare. Main le fa seguire le schermate
/// campione quando nascono (il menu principale, l'HUD in partita coi segni e il mirino, l'inventario), e ognuna si veste
/// col <see cref="UiDirection"/> scelto; ciò che cambia lo ricorda un <see cref="LookStash"/>, così spenta ogni schermata
/// torna quella di oggi. Non tocca dati né regole del gioco.
/// </summary>
public partial class UiDirectionLooks : Node
{
    public const string NodeName = "UiDirectionLooks";

    /// <summary>Il tasto della prova (T: tema), libero fra quelli del gioco e dei comandi di prova.</summary>
    public const Key CycleKey = Key.T;

    private const string ToastScene = "res://scenes/ui/direzioni/avviso_direzione.tscn";
    private const string CorpseScene = "res://scenes/ui/direzioni/corpo_finto.tscn";
    private const string OffKey = "ui.direction.off";
    private const string TitleKey = "ui.direction.title";

    private static readonly string[] Paths =
    [
        "res://scenes/ui/direzioni/forgia/forgia.tres",
        "res://scenes/ui/direzioni/runa/runa.tres",
        "res://scenes/ui/direzioni/blocco/blocco.tres",
    ];

    // Come GameScenes: le risorse restano tenute dal C#, caricate una volta.
    private static readonly List<UiDirection> Loaded = [];

    private static readonly StringName ThemeVariation = "theme_type_variation";
    private static readonly StringName VisibleName = "visible";
    private static readonly StringName ThemeName = "theme";

    // La misura di oggi di ogni inventario, presa la prima volta che si veste: dopo, una direzione l'ha già allargato.
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Control, object> OriginalSizes = [];

    private readonly List<Followed> _followed = [];
    private DirectionToast? _toast;

    /// <summary>Le tre direzioni, nell'ordine della prova.</summary>
    public static IReadOnlyList<UiDirection> Directions
    {
        get
        {
            if (Loaded.Count == 0)
            {
                foreach (var path in Paths)
                {
                    Loaded.Add(GD.Load<UiDirection>(path));
                }
            }

            return Loaded;
        }
    }

    /// <summary>Quella mostrata, da 0; -1 se è spenta (l'interfaccia di oggi).</summary>
    public int Index { get; private set; } = -1;

    public UiDirection? Current => Index < 0 ? null : Directions[Index];

    /// <summary>L'avviso del cambio.</summary>
    public DirectionToast Toast => _toast!;

    public event Action? Changed;

    public override void _Ready()
    {
        _toast = GameScenes.Instantiate<DirectionToast>(ToastScene);
        AddChild(_toast);
        GetViewport().GuiFocusChanged += OnFocusChanged;
    }

    public override void _ExitTree()
    {
        GetViewport().GuiFocusChanged -= OnFocusChanged;
        foreach (var followed in _followed)
        {
            followed.Stash.Undo();
        }

        _followed.Clear();
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is InputEventKey { Pressed: true, Echo: false, PhysicalKeycode: CycleKey })
        {
            GetViewport().SetInputAsHandled();
            Cycle();
        }
    }

    /// <summary>La direzione dopo; dopo l'ultima, quella di oggi.</summary>
    public void Cycle() => Show(Index + 1 >= Directions.Count ? -1 : Index + 1);

    /// <summary>Mostra la direzione <paramref name="index"/> (-1: quella di oggi) su ogni schermata seguita.</summary>
    public void Show(int index)
    {
        Index = Math.Clamp(index, -1, Directions.Count - 1);
        _followed.RemoveAll(followed => !IsInstanceValid(followed.Root) || !followed.Root.IsInsideTree());
        foreach (var followed in _followed)
        {
            Apply(followed);
        }

        if (Current is { } direction)
        {
            var title = TextTemplate.Fill(Tr(TitleKey), new Dictionary<string, string> { ["letter"] = direction.Letter, ["name"] = Tr(direction.NameKey) });
            Toast.Show(direction.Theme, title, Tr(direction.IntentKey));
        }
        else
        {
            Toast.Show(null, Tr(OffKey), null);
        }

        GD.Print($"[Sanzen] interfaccia: {(Current is { } shown ? shown.Letter : "di oggi")}");
        Changed?.Invoke();
    }

    /// <summary>Il menu principale.</summary>
    public void FollowMenu(MainMenu menu) => Follow(menu, DressMenu);

    /// <summary>L'HUD, i segni dei compagni e il mirino della scena in cui si gioca.</summary>
    public void FollowPlay(TestPlay play)
    {
        Follow(play.Hud, DressHud);
        Follow(play.Marks, DressMarks);
        Follow(play.Camera.Crosshair, DressCrosshair);
    }

    /// <summary>L'inventario del personaggio di questo PC.</summary>
    public void FollowInventory(InventoryScreen screen) => Follow(screen, DressInventory);

    private void Follow(Node root, Action<Node, UiDirection, LookStash> dress)
    {
        var followed = new Followed(root, dress, new LookStash());
        _followed.Add(followed);
        if (root.IsNodeReady())
        {
            Apply(followed);
        }
        else
        {
            root.Ready += () => Apply(followed);
        }
    }

    private void Apply(Followed followed)
    {
        followed.Stash.Undo();
        if (Current is { } direction && IsInstanceValid(followed.Root))
        {
            followed.Dress(followed.Root, direction, followed.Stash);
        }
    }

    private static void DressMenu(Node root, UiDirection direction, LookStash stash)
    {
        var menu = (MainMenu)root;
        var center = menu.GetNode<Control>("Center");
        foreach (var offset in new[] { Control.PropertyName.OffsetLeft, Control.PropertyName.OffsetTop, Control.PropertyName.OffsetRight, Control.PropertyName.OffsetBottom })
        {
            stash.Remember(center, offset);
        }

        stash.Set(center, ThemeName, direction.Theme!);
        stash.Set(center, Control.PropertyName.AnchorLeft, direction.MenuArea.X);
        stash.Set(center, Control.PropertyName.AnchorTop, direction.MenuArea.Y);
        stash.Set(center, Control.PropertyName.AnchorRight, direction.MenuArea.Z);
        stash.Set(center, Control.PropertyName.AnchorBottom, direction.MenuArea.W);
        if (direction.MenuBackdrop?.Instantiate<Control>() is { } backdrop)
        {
            backdrop.Theme = direction.Theme;
            stash.Add(menu, backdrop, menu.GetNode("Background").GetIndex() + 1);
        }

        stash.Add(center, new DirectionBacking { ThemeTypeVariation = "MenuBacking", MouseFilter = Control.MouseFilterEnum.Ignore }, 0);
        Restyle(stash, menu.Home.GetNode<Control>("Title"), "TitleLabel");
        Enter(center, direction, stash);
    }

    private static void DressHud(Node root, UiDirection direction, LookStash stash)
    {
        var hud = (CombatHud)root;
        stash.Set(hud.GetNode("Box"), VisibleName, false);
        if (direction.Hud?.Instantiate<DirectionHud>() is { } view)
        {
            view.Theme = direction.Theme;
            view.Source = hud;
            stash.Add(hud, view);
            Enter(view, direction, stash);
        }
    }

    private static void DressMarks(Node root, UiDirection direction, LookStash stash)
    {
        var painter = root.GetNode<MarkPainter>("Painter");
        var theme = direction.Theme!;
        stash.Set(painter, ThemeName, theme);
        foreach (var (property, name) in new[] { ("Light", "light"), ("Dark", "dark"), ("Danger", "danger"), ("Warning", "warning") })
        {
            if (theme.HasColor(name, nameof(MarkPainter)))
            {
                stash.Set(painter, property, theme.GetColor(name, nameof(MarkPainter)));
            }
        }

        foreach (var (property, name) in new[] { ("FontSize", "font_size"), ("OutlineSize", "outline_size") })
        {
            if (theme.HasConstant(name, nameof(MarkPainter)))
            {
                stash.Set(painter, property, theme.GetConstant(name, nameof(MarkPainter)));
            }
        }
    }

    private static void DressCrosshair(Node root, UiDirection direction, LookStash stash)
    {
        for (var i = 0; i < root.GetChildCount(); i++)
        {
            stash.Set(root.GetChild(i), VisibleName, false);
        }

        if (direction.Crosshair?.Instantiate<Control>() is { } crosshair)
        {
            stash.Add(root, crosshair);
        }
    }

    private static void DressInventory(Node root, UiDirection direction, LookStash stash)
    {
        var screen = (InventoryScreen)root;

        // La misura di prima: il pannello non si stringe da sé quando il tema di oggi torna, la si rimette a impaginazione fatta.
        var size = (Vector2)OriginalSizes.GetValue(screen, open => open.Size);
        // Chiusa, la sua misura minima non si ricalcola: si rimette anche alla prossima apertura.
        stash.OnUndone(() =>
        {
            if (!IsInstanceValid(screen))
            {
                return;
            }

            screen.SetDeferred(Control.PropertyName.Size, size);
            screen.Connect(CanvasItem.SignalName.VisibilityChanged, Callable.From(() => RestoreSize(screen, size)), (uint)ConnectFlags.OneShot);
        });
        stash.Set(screen, ThemeName, direction.Theme!);
        stash.Set(screen, ThemeVariation, "InventoryPanel");
        Restyle(stash, screen.GetNode<Control>("Box/Title"), "HeaderLabel");
        Restyle(stash, screen.GetNode<Control>("Box/Columns/Side/StatsTitle"), "SubheaderLabel");
        Restyle(stash, screen.GetNode<Control>("Box/Columns/Side/DetailsTitle"), "SubheaderLabel");
        Restyle(stash, screen.GetNode<Control>("Box/Columns/Side/Details/Values"), "ValueLabel");
        Restyle(stash, screen.GetNode<Control>("Box/Message"), "ErrorLabel");
        foreach (var button in screen.SlotButtons)
        {
            stash.Set(button, ThemeVariation, "SlotButton");
        }

        foreach (var button in new[] { screen.WeaponButton, screen.ArmorButton, screen.EquipButton, screen.DropButton, screen.GiveButton, screen.FillButton })
        {
            stash.Set(button, ThemeVariation, "SlotButton");
        }

        stash.Add(screen.GetNode("Box"), GameScenes.Instantiate<Control>(CorpseScene), screen.GetNode("Box/Columns").GetIndex() + 1);
        var opened = Callable.From(() =>
        {
            if (screen.Visible)
            {
                Enter(screen, direction, stash);
            }
        });
        screen.Connect(CanvasItem.SignalName.VisibilityChanged, opened);
        stash.OnUndo(() =>
        {
            if (IsInstanceValid(screen))
            {
                screen.Disconnect(CanvasItem.SignalName.VisibilityChanged, opened);
            }
        });
    }

    // Due fotogrammi dopo l'apertura la misura minima del contenuto è di nuovo quella vera, e la misura di prima si può rimettere.
    private static async void RestoreSize(Control screen, Vector2 size)
    {
        for (var i = 0; i < 2 && IsInstanceValid(screen) && screen.IsInsideTree(); i++)
        {
            await screen.ToSignal(screen.GetTree(), SceneTree.SignalName.ProcessFrame);
        }

        if (IsInstanceValid(screen))
        {
            screen.Size = size;
        }
    }

    private static void Restyle(LookStash stash, Control control, string variation)
    {
        stash.ClearOverrides(control);
        stash.Set(control, ThemeVariation, variation);
    }

    // L'entrata: la schermata arriva da EnterOffset e si accende, coi tempi e la curva della direzione.
    private static void Enter(Control control, UiDirection direction, LookStash stash)
    {
        if (direction.EnterSeconds <= 0f)
        {
            return;
        }

        stash.Remember(control, Control.PropertyName.Position);
        stash.Remember(control, CanvasItem.PropertyName.Modulate);
        var (position, modulate) = (control.Position, control.Modulate);
        control.Position = position + direction.EnterOffset;
        control.Modulate = modulate with { A = 0f };
        var tween = stash.Track(control.CreateTween().SetParallel().SetTrans(direction.EnterTransition).SetEase(Tween.EaseType.Out));
        tween.TweenProperty(control, Control.PropertyName.Position.ToString(), position, direction.EnterSeconds);
        tween.TweenProperty(control, CanvasItem.PropertyName.Modulate.ToString(), modulate, direction.EnterSeconds);
    }

    // Il focus: la voce che lo prende fa il suo piccolo movimento, se è di una schermata seguita.
    private void OnFocusChanged(Control control)
    {
        if (Current is not { } direction || direction.FocusSeconds <= 0f)
        {
            return;
        }

        foreach (var followed in _followed)
        {
            if (IsInstanceValid(followed.Root) && followed.Root.IsAncestorOf(control))
            {
                followed.Stash.Remember(control, Control.PropertyName.Scale);
                followed.Stash.Remember(control, Control.PropertyName.PivotOffset);
                control.PivotOffset = control.Size / 2f;
                control.Scale = Vector2.One * direction.FocusScale;
                var tween = followed.Stash.Track(control.CreateTween().SetTrans(direction.FocusTransition).SetEase(Tween.EaseType.Out));
                tween.TweenProperty(control, Control.PropertyName.Scale.ToString(), Vector2.One, direction.FocusSeconds);
                return;
            }
        }
    }

    private sealed record Followed(Node Root, Action<Node, UiDirection, LookStash> Dress, LookStash Stash);
}
