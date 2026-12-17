using System;
using System.Collections.Generic;
using System.Globalization;
using Godot;
using Sanzen.Core.Common;
using Sanzen.Core.Rules.Inventory;

namespace Sanzen.UI;

/// <summary>
/// La griglia dell'inventario a schermo (SNZ-81, sulle regole di SNZ-198): una cella per posto, e ogni pila col riquadro della sua
/// misura, la sua icona e il numero quando sono più d'uno. Si prende una pila e la si posa: col mouse (un clic sceglie, tenendo premuto e trascinando la si sposta e si posa al rilascio),
/// col controller e con la tastiera (A o Invio prende e posa, il cursore va di cella in cella col focus). Finché la pila è presa si
/// vede dove andrebbe, verde se lì entra e rosso se no, con <see cref="GridAim"/>: la regola di <see cref="ItemRules.Arrange"/> su una
/// copia. Posare non cambia niente qui: lo chiede (<see cref="PlaceRequested"/>) e decide l'ospite.
/// <para>Tre strati: il fondo delle celle, i riquadri delle pile e sopra le celle vere, tasti trasparenti che tengono il focus; il mouse
/// lo legge la griglia stessa dalla posizione, così trascinare funziona anche fuori dal tasto premuto. Le misure (la cella, il
/// margine del riquadro) e i colori vengono dal tema, tipo <c>InventoryGrid</c>.</para>
/// <para>Dalla SNZ-240 la griglia mostra anche un contenitore da cui si prende (<see cref="Arranges"/> falso): lì non si riordina niente,
/// A, Invio e il doppio clic prendono la pila (<see cref="Activated"/>), e una pila trascinata fuori va a <see cref="DroppedOutside"/>.</para>
/// <para>Dalla SNZ-251, nello zaino Maiusc + clic chiede di usare subito la pila (<see cref="QuickEquipRequested"/>), e la pila trascinata
/// col mouse ha la sua icona sotto il puntatore (<see cref="DragIcon"/>), anche fuori dalla griglia. Dalla SNZ-262, in un contenitore
/// Maiusc + clic chiede la pila (<see cref="Activated"/>), come il doppio clic.</para>
/// </summary>
public partial class InventoryGrid : Control
{
    private static readonly StringName GridType = "InventoryGrid";
    private static readonly StringName CellSizeName = "cell_size";
    private static readonly StringName TileInsetName = "tile_inset";
    private static readonly StringName HeldAlphaName = "held_icon_alpha";
    private static readonly StringName IconMarginName = "icon_margin";

    private readonly List<Button> _cells = [];
    private readonly Dictionary<int, GridTile> _tiles = [];
    private readonly Control _slots = new() { Name = "Slots", MouseFilter = MouseFilterEnum.Ignore };
    private readonly Control _items = new() { Name = "Items", MouseFilter = MouseFilterEnum.Ignore };
    private readonly Control _buttons = new() { Name = "Cells", MouseFilter = MouseFilterEnum.Ignore };
    private readonly Panel _aim = new() { Name = "Aim", MouseFilter = MouseFilterEnum.Ignore, Visible = false };
    private readonly Panel _cursor = new() { Name = "Cursor", ThemeTypeVariation = "GridCursor", MouseFilter = MouseFilterEnum.Ignore, Visible = false };
    private readonly TextureRect _aimIcon = Icon();
    private readonly TextureRect _ghost = Icon();
    private ItemRules? _rules;
    private CharacterInventory? _inventory;
    private int? _pressedCell;
    private bool _pressTook;

    /// <summary>Una pila è stata scelta: il suo posto (o la cella vuota premuta). Le azioni della schermata lavorano su questo.</summary>
    public event Action<int>? Selected;

    /// <summary>La pila del primo posto va chiesta all'ospite nel secondo.</summary>
    public event Action<int, int>? PlaceRequested;

    /// <summary>Qualcosa non si fa, col codice da tradurre con <c>error.&lt;codice&gt;</c>.</summary>
    public event Action<string>? Refused;

    /// <summary>Una pila è stata presa, o lasciata.</summary>
    public event Action? HeldChanged;

    /// <summary>
    /// Nello zaino, Maiusc + clic su una pila: la si vuole usare subito, indossarla o, con una cassa aperta, metterla dentro (SNZ-262); o lo
    /// si sente dire perché no. Il posto della pila.
    /// </summary>
    public event Action<int>? QuickEquipRequested;

    /// <summary>In un contenitore (<see cref="Arranges"/> falso) si chiede la pila di questo posto: con A, Invio, il doppio clic o Maiusc + clic.</summary>
    public event Action<int>? Activated;

    /// <summary>
    /// Vero (com'è di base) se le pile si riordinano nella griglia, come nello zaino; falso in un contenitore da cui si prende soltanto
    /// (SNZ-240): una pila presa e posata sulla griglia torna dov'era, e niente si chiede all'ospite.
    /// </summary>
    public bool Arranges { get; set; } = true;

    /// <summary>Il cursore è su una cella (focus o mouse): i dettagli la seguono.</summary>
    public event Action<int>? Pointed;

    /// <summary>
    /// Una pila trascinata col mouse e lasciata fuori dalla griglia, col punto sullo schermo: vero se chi ascolta ne fa qualcosa (uno slot
    /// dell'avatar la indossa); se no torna dov'era.
    /// </summary>
    public Func<int, Vector2, bool> DroppedOutside { get; set; } = (_, _) => false;

    /// <summary>Perché adesso l'inventario non si tocca (l'ospite decide, o da morti), o <c>null</c>.</summary>
    public Func<string?> HeldBecause { get; set; } = () => null;

    /// <summary>Le celle, in ordine di lettura: hanno il focus col controller e la tastiera.</summary>
    public IReadOnlyList<Button> Cells => _cells;

    /// <summary>I riquadri delle pile, per il posto della loro cella in alto a sinistra.</summary>
    public IReadOnlyDictionary<int, GridTile> Tiles => _tiles;

    /// <summary>Dove andrebbe la pila presa, verde o rosso; nascosto se non se ne tiene nessuna.</summary>
    public Panel Aim => _aim;

    /// <summary>L'icona della pila trascinata col mouse, sotto il puntatore anche fuori dalla griglia; nascosta se non se ne trascina nessuna.</summary>
    public TextureRect DragIcon => _ghost;

    /// <summary>Vero mentre una pila si trascina col mouse.</summary>
    public bool Dragging => _pressTook && Held is not null;

    /// <summary>Il posto della pila presa, o <c>null</c>.</summary>
    public int? Held { get; private set; }

    /// <summary>La cella per cui la pila è stata presa.</summary>
    public int Grabbed { get; private set; }

    /// <summary>La cella del cursore, o <c>null</c> prima del primo focus o passaggio del mouse.</summary>
    public int? Cursor { get; private set; }

    private int CellPixels => GetThemeConstant(CellSizeName, GridType);

    private int TileInset => GetThemeConstant(TileInsetName, GridType);

    /// <summary>Quanto l'icona sta dentro il bordo del suo riquadro: il margine del tema dalla cella, meno il riquadro già rientrato.</summary>
    private int IconInset => GetThemeConstant(IconMarginName, GridType) - TileInset;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Stop;
        ClipContents = true;
        AddChild(_slots);
        AddChild(_items);
        AddChild(_buttons);
        AddChild(_cursor);
        AddChild(_aim);
        _aim.AddChild(_aimIcon);
        Inset(_aimIcon);
        // Fuori dalla griglia, che taglia ciò che sborda: l'icona trascinata la segue ovunque, sopra il resto.
        _ghost.SetAnchorsPreset(LayoutPreset.TopLeft);
        _ghost.TopLevel = true;
        _ghost.ZIndex = (int)RenderingServer.CanvasItemZMax;
        _ghost.Visible = false;
        _ghost.Name = "DragIcon";
        AddChild(_ghost);
    }

    /// <summary>Le regole e l'inventario da mostrare: la griglia prende la sua misura e costruisce le celle una volta sola.</summary>
    public void Setup(ItemRules rules, CharacterInventory inventory)
    {
        ArgumentNullException.ThrowIfNull(inventory);
        _rules = rules;
        var same = _inventory is { } before && before.Width == inventory.Width && before.Height == inventory.Height;
        _inventory = inventory;
        if (same && _cells.Count == inventory.Width * inventory.Height)
        {
            return;
        }

        // Un'altra misura (il contenitore di SNZ-240 ha le righe che gli servono): le celle si rifanno.
        Held = null;
        Cursor = null;
        foreach (var old in new Node[] { _slots, _buttons })
        {
            foreach (var child in old.GetChildren())
            {
                old.RemoveChild(child);
                child.QueueFree();
            }
        }

        _cells.Clear();
        var cell = CellPixels;
        CustomMinimumSize = new Vector2(inventory.Width * cell, inventory.Height * cell);
        for (var index = 0; index < inventory.Width * inventory.Height; index++)
        {
            var at = CellRect(inventory.PositionOf(index), new CellSize(1, 1));
            _slots.AddChild(new Panel { ThemeTypeVariation = "GridSlot", Position = at.Position, Size = at.Size, MouseFilter = MouseFilterEnum.Ignore });
            var number = index;
            var button = new Button
            {
                Name = $"Cell{index.ToString(CultureInfo.InvariantCulture)}",
                ThemeTypeVariation = "GridCell",
                Position = at.Position,
                Size = at.Size,
                FocusMode = FocusModeEnum.All,
                MouseFilter = MouseFilterEnum.Ignore,
                AutoTranslateMode = AutoTranslateModeEnum.Disabled,
            };
            button.Pressed += () => Press(number);
            button.FocusEntered += () => Point(number);
            button.FocusExited += ShowAim;
            _buttons.AddChild(button);
            _cells.Add(button);
        }

        // Col controller il cursore va di cella in cella; dai bordi la ricerca del motore porta fuori, alle voci accanto.
        for (var index = 0; index < _cells.Count; index++)
        {
            var (x, y) = inventory.PositionOf(index);
            var button = _cells[index];
            button.FocusNeighborLeft = x > 0 ? button.GetPathTo(_cells[index - 1]) : new NodePath();
            button.FocusNeighborRight = x < inventory.Width - 1 ? button.GetPathTo(_cells[index + 1]) : new NodePath();
            button.FocusNeighborTop = y > 0 ? button.GetPathTo(_cells[index - inventory.Width]) : new NodePath();
            button.FocusNeighborBottom = y < inventory.Height - 1 ? button.GetPathTo(_cells[index + inventory.Width]) : new NodePath();
        }
    }

    /// <summary>Ridisegna le pile com'è l'inventario adesso; una pila presa che non c'è più si lascia.</summary>
    public void Refresh()
    {
        if (_inventory is null)
        {
            return;
        }

        foreach (var tile in _tiles.Values)
        {
            _items.RemoveChild(tile.Frame);
            tile.Frame.QueueFree();
        }

        _tiles.Clear();
        if (Held is { } held && _inventory.Slots[held] is null)
        {
            Held = null;
            _ghost.Visible = false;
            HeldChanged?.Invoke();
        }

        foreach (var placed in _inventory.Placed)
        {
            var slot = _inventory.SlotAt(placed.X, placed.Y);
            var rect = CellRect((placed.X, placed.Y), _inventory.SizeOf(placed.Pile.ItemId)).Grow(-TileInset);
            var frame = new Panel { ThemeTypeVariation = slot == Held ? "ItemTileHeld" : "ItemTile", Position = rect.Position, Size = rect.Size, MouseFilter = MouseFilterEnum.Ignore };
            var icon = Icon();
            icon.Texture = ItemIcon.Of(placed.Pile.ItemId);
            if (slot == Held)
            {
                // Presa, al suo posto resta l'ombra: l'icona piena va col cursore.
                icon.SelfModulate = new Color(1f, 1f, 1f, GetThemeConstant(HeldAlphaName, GridType) / 100f);
            }
            var count = new Label
            {
                ThemeTypeVariation = "StackLabel",
                Text = placed.Pile.Quantity > 1 ? placed.Pile.Quantity.ToString(CultureInfo.InvariantCulture) : string.Empty,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Bottom,
                AutoTranslateMode = AutoTranslateModeEnum.Disabled,
                MouseFilter = MouseFilterEnum.Ignore,
            };
            count.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            count.OffsetRight = -TileInset * 2;
            Inset(icon);
            frame.AddChild(icon);
            frame.AddChild(ItemGradeFrame.New(placed.Pile.Grade));
            frame.AddChild(count);
            _items.AddChild(frame);
            _tiles[slot] = new GridTile(frame, icon, count);
        }

        ShowAim();
    }

    /// <summary>
    /// A, Invio o il clic su <paramref name="cell"/>: senza niente in mano prende la pila che la copre; con una pila presa la posa lì,
    /// se entra (la chiede all'ospite), la rimette giù se è il suo posto, e se non entra lo dice e la tiene.
    /// </summary>
    public void Choose(int cell)
    {
        if (_inventory is null || _rules is null || cell < 0 || cell >= _cells.Count)
        {
            return;
        }

        if (Held is not null && !Arranges)
        {
            // In un contenitore la pila posata sulla griglia torna dov'era.
            Release();
            return;
        }

        if (Held is { } held)
        {
            var aim = GridAim.Of(_inventory, held, Grabbed, cell);
            if (aim.Stays)
            {
                Release();
            }
            else if (!GridAim.Fits(_rules, _inventory, held, aim))
            {
                Refused?.Invoke(InventoryErrorCodes.DoesNotFit);
            }
            else
            {
                Release();
                Selected?.Invoke(aim.To!.Value);
                PlaceRequested?.Invoke(held, aim.To!.Value);
            }

            return;
        }

        var anchor = _inventory.CoveredBy(cell);
        Selected?.Invoke(anchor ?? cell);
        if (anchor is not { } taken)
        {
            return;
        }

        if (HeldBecause() is { } why)
        {
            Refused?.Invoke(why);
            return;
        }

        Held = taken;
        Grabbed = cell;
        Refresh();
        HeldChanged?.Invoke();
    }

    /// <summary>Lascia la pila presa dov'era; vero se ce n'era una.</summary>
    public bool Release()
    {
        if (Held is null)
        {
            return false;
        }

        Held = null;
        _ghost.Visible = false;
        Refresh();
        HeldChanged?.Invoke();
        return true;
    }

    /// <summary>A o Invio sulla cella <paramref name="cell"/>: nello zaino prende e posa (<see cref="Choose"/>), in un contenitore prende.</summary>
    private void Press(int cell)
    {
        if (Arranges)
        {
            Choose(cell);
        }
        else
        {
            Activate(cell);
        }
    }

    /// <summary>In un contenitore, chiede la pila che copre <paramref name="cell"/>, se ce n'è una.</summary>
    private void Activate(int cell)
    {
        Release();
        if (_inventory?.CoveredBy(cell) is { } anchor)
        {
            Activated?.Invoke(anchor);
        }
    }

    public override void _GuiInput(InputEvent @event)
    {
        switch (@event)
        {
            case InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true, ShiftPressed: true } quick when CellAt(quick.Position) is { } cell:
                // Maiusc + clic, senza prendere la pila: nello zaino la si usa subito (chi ascolta decide come), in un contenitore la si
                // chiede (SNZ-262).
                AcceptEvent();
                (_pressedCell, _pressTook) = (null, false);
                Release();
                _cells[cell].GrabFocus();
                if (!Arranges)
                {
                    Activate(cell);
                    break;
                }

                Select(cell);
                if (_inventory?.CoveredBy(cell) is { } anchor)
                {
                    QuickEquipRequested?.Invoke(anchor);
                }

                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true, DoubleClick: true } twice when !Arranges && CellAt(twice.Position) is { } cell:
                AcceptEvent();
                (_pressedCell, _pressTook) = (null, false);
                _cells[cell].GrabFocus();
                Activate(cell);
                break;
            case InputEventMouseMotion motion:
                if (_pressedCell is { } origin && Held is null && _inventory?.CoveredBy(origin) is not null && CellAt(motion.Position) != origin)
                {
                    // Tenendo premuto e uscendo dalla cella la pila si stacca e segue il cursore: un clic da solo non la sposta.
                    // Già trascinata quando chi ascolta sente che è presa (il suggerimento non compare).
                    _pressTook = true;
                    Choose(origin);
                    _pressTook = Held is not null;
                }

                Follow(motion.Position);
                if (CellAt(motion.Position) is { } over && over != Cursor)
                {
                    Point(over);
                }

                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } press when CellAt(press.Position) is { } cell:
                AcceptEvent();
                var before = Held;
                _cells[cell].GrabFocus();
                if (before is null)
                {
                    Select(cell);
                }
                else
                {
                    Choose(cell);
                }

                (_pressedCell, _pressTook) = (before is null ? cell : null, false);
                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: false } release:
                // Il tasto lasciato posa la pila trascinata: sulla griglia dove si è, fuori dalla griglia da chi ascolta, se no torna dov'era.
                if (_pressedCell is { } pressed && Held is null && !_pressTook && CellAt(release.Position) != pressed)
                {
                    _pressTook = true;
                    Choose(pressed);
                    _pressTook = Held is not null;
                }

                if (_pressTook && Held is not null)
                {
                    AcceptEvent();
                    if (CellAt(release.Position) is { } target)
                    {
                        _cells[target].GrabFocus();
                        Choose(target);
                    }
                    else if (Held is { } dragged && !DroppedOutside(dragged, GetGlobalTransform() * release.Position))
                    {
                        Release();
                    }
                }

                (_pressedCell, _pressTook) = (null, false);
                _ghost.Visible = false;
                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.Right, Pressed: true }:
                AcceptEvent();
                (_pressedCell, _pressTook) = (null, false);
                _ghost.Visible = false;
                Release();
                break;
        }
    }

    /// <summary>Un clic su <paramref name="cell"/>: sceglie la pila che la copre (o la cella vuota) e ne mostra i dettagli, senza prenderla.</summary>
    private void Select(int cell)
    {
        if (_inventory is null)
        {
            return;
        }

        Selected?.Invoke(_inventory.CoveredBy(cell) ?? cell);
        Point(cell);
    }

    /// <summary>La pila trascinata col mouse: la sua icona, alla sua misura, col centro sul puntatore (<paramref name="local"/>, nella griglia).</summary>
    private void Follow(Vector2 local)
    {
        if (!Dragging || _inventory?.Slots[Held!.Value] is not { } pile)
        {
            _ghost.Visible = false;
            return;
        }

        var size = _inventory.SizeOf(pile.ItemId);
        _ghost.Texture = ItemIcon.Of(pile.ItemId);
        _ghost.Size = new Vector2(size.Width * CellPixels, size.Height * CellPixels) - (2 * new Vector2(TileInset, TileInset));
        _ghost.GlobalPosition = (GetGlobalTransform() * local) - (_ghost.Size / 2f);
        _ghost.Visible = true;
    }

    /// <summary>La cella sotto il punto <paramref name="global"/> dello schermo, o <c>null</c> (fuori dalla griglia o nascosta).</summary>
    public int? CellUnder(Vector2 global) =>
        IsVisibleInTree() && GetGlobalRect().HasPoint(global) ? CellAt(GetGlobalTransform().AffineInverse() * global) : null;

    private void Point(int cell)
    {
        Cursor = cell;
        ShowAim();
        Pointed?.Invoke(cell);
    }

    /// <summary>Il riquadro di selezione del cursore, alla misura della pila sotto (SNZ-81).</summary>
    public Panel CursorFrame => _cursor;

    /// <summary>
    /// Il riquadro di dove andrebbe la pila presa, alla sua misura, verde se entra e rosso se no. Senza niente in mano, il riquadro del
    /// cursore copre tutta la pila sotto, o la cella vuota: la cella col focus da sola non si accende mai (il suo focus è vuoto nel tema).
    /// </summary>
    private void ShowAim()
    {
        _cursor.Visible = false;
        if (_inventory is null || _rules is null || Cursor is not { } cursor)
        {
            _aim.Visible = false;
            return;
        }

        if (!Arranges || Held is not { } held || _inventory.Slots[held] is not { } pile)
        {
            _aim.Visible = false;
            if (_cells.Exists(cell => cell.HasFocus()))
            {
                var covered = _inventory.CoveredBy(cursor);
                var frame = covered is { } anchor && _inventory.Slots[anchor] is { } under
                    ? CellRect(_inventory.PositionOf(anchor), _inventory.SizeOf(under.ItemId))
                    : CellRect(_inventory.PositionOf(cursor), new CellSize(1, 1));
                _cursor.Position = frame.Position;
                _cursor.Size = frame.Size;
                _cursor.Visible = true;
            }

            return;
        }

        var aim = GridAim.Of(_inventory, held, Grabbed, cursor);
        var rect = CellRect((aim.X, aim.Y), _inventory.SizeOf(pile.ItemId)).Grow(-TileInset);
        _aim.ThemeTypeVariation = GridAim.Fits(_rules, _inventory, held, aim) ? "DropFits" : "DropBlocked";
        _aim.Position = rect.Position;
        _aim.Size = rect.Size;
        _aimIcon.Texture = ItemIcon.Of(pile.ItemId);
        _aim.Visible = true;
    }

    private int? CellAt(Vector2 position)
    {
        if (_inventory is null || CellPixels <= 0)
        {
            return null;
        }

        var (x, y) = ((int)MathF.Floor(position.X / CellPixels), (int)MathF.Floor(position.Y / CellPixels));
        return x >= 0 && y >= 0 && x < _inventory.Width && y < _inventory.Height ? _inventory.SlotAt(x, y) : null;
    }

    private Rect2 CellRect((int X, int Y) at, CellSize size) =>
        new(at.X * CellPixels, at.Y * CellPixels, size.Width * CellPixels, size.Height * CellPixels);

    // L'icona riempie il riquadro tenendo le proporzioni, coi voxel netti.
    private void Inset(TextureRect icon)
    {
        icon.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect, LayoutPresetMode.Minsize, IconInset);
    }

    private static TextureRect Icon()
    {
        var icon = new TextureRect
        {
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            TextureFilter = TextureFilterEnum.Nearest,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        icon.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        return icon;
    }
}
