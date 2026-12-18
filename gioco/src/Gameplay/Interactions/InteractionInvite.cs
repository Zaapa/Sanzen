using System;
using System.Collections.Generic;
using Godot;
using Sanzen.Core.Rules.Characters;
using Sanzen.Core.Rules.World;
using Sanzen.UI;
using CoreVector3 = System.Numerics.Vector3;

namespace Sanzen.Gameplay.Interactions;

/// <summary>
/// L'invito a interagire (SNZ-30, ARCHITETTURA §7.3): il personaggio di questo PC, e solo lui, vede l'invito dell'interazione a
/// portata (<c>interaction.reach</c>) più vicina al centro dello schermo; la sceglie Sanzen.Core (<see cref="InteractionChoice"/>).
/// Con <c>interact</c> la usa. In gruppo ogni PC ha il suo: chi è lontano non vede niente. Non c'è con una schermata aperta né
/// quando il personaggio non può fare niente (da morto). Un posto da tenere premuto (<see cref="InteractionSpot.Holding"/>, SNZ-203) riceve il
/// tasto a ogni fotogramma finché è premuto, e una volta il rilascio.
/// <para>Oltre ai posti del luogo ci sono quelli che vanno e vengono, che dice <see cref="Nearby"/>: le pile a terra e i corpi a portata
/// (SNZ-43, <see cref="ItemsInReach"/>). Gli inviti che possono agire scelgono insieme: fra tutti i loro posti, uno solo invita, con la
/// stessa regola, ognuno alla portata del suo invito, e <c>interact</c> usa solo quello.</para>
/// <para>L'invito è piccolo, a destra del mirino, col simbolo del tasto (SNZ-217): quello di <c>interact</c> nella mappa dei comandi, per
/// il dispositivo usato per ultimo. Con più cose a portata è un elenco (<see cref="InteractionMenu{T}"/>, uno per PC, comune a tutti gli
/// inviti): la rotellina o la croce su e giù (<c>interact_previous</c>, <c>interact_next</c>) spostano la scelta e, finché l'elenco è
/// aperto, non arrivano ad altri (né alle scorciatoie del rombo né, domani, allo zoom o alle armi); <c>interact</c> usa la scelta. Lo mostra
/// l'invito a cui appartiene la scelta. Le misure sono del tema (<c>InviteList</c>, <c>InviteRow</c>, <c>InviteKey</c>…).</para>
/// </summary>
public partial class InteractionInvite : CanvasLayer
{
    /// <summary>La scena dell'invito.</summary>
    public const string Scene = "res://scenes/gameplay/interactions/interaction_invite.tscn";

    /// <summary>L'azione che usa l'interazione dell'invito.</summary>
    public const string Action = "interact";

    /// <summary>L'azione che sposta la scelta alla riga prima: la rotellina in su, la croce in su.</summary>
    public const string PreviousAction = "interact_previous";

    /// <summary>L'azione che sposta la scelta alla riga dopo: la rotellina in giù, la croce in giù.</summary>
    public const string NextAction = "interact_next";

    private const string ListType = "InviteList";

    // Gli inviti nell'albero, che scelgono insieme: una lista e non un gruppo del motore, che a ogni fotogramma allocherebbe.
    private static readonly List<InteractionInvite> Present = [];

    // I nomi una volta sola: un testo al loro posto diventerebbe uno StringName a ogni fotogramma (ARCHITETTURA §9.2).
    private static readonly StringName ActionName = Action;
    private static readonly StringName PreviousName = PreviousAction;
    private static readonly StringName NextName = NextAction;
    private static readonly StringName RowType = "InviteRow";
    private static readonly StringName RowChosenType = "InviteRowChosen";
    private static readonly StringName TextType = "InviteText";
    private static readonly StringName TextChosenType = "InviteTextChosen";
    private static readonly StringName KeyType = "InviteKey";

    // L'elenco del PC, comune agli inviti: la scelta fatta con la rotellina vale per tutti.
    private static InteractionMenu<InteractionSpot>? _menu;

    private readonly List<InteractionSpot> _offered = [];
    private readonly List<CoreVector3> _centers = [];
    private readonly List<float> _reaches = [];
    private readonly List<Row> _rows = [];
    private IReadOnlyList<InteractionSpot> _spots = [];
    private VBoxContainer? _list;
    private InteractionSpot? _held;
    private int _labelRow;

    // Il simbolo del tasto, rifatto solo quando cambiano il dispositivo o la lingua.
    private ControlDevice? _glyphDevice;
    private string _glyph = string.Empty;

    /// <summary>Il personaggio di questo PC, coi piedi nella sua origine.</summary>
    public Node3D? Player { get; set; }

    /// <summary>La camera del luogo.</summary>
    public Camera3D? Camera { get; set; }

    /// <summary>La portata, in metri.</summary>
    public float Reach { get; set; }

    /// <summary>Se adesso il personaggio può interagire: no con una schermata aperta o da morto. Senza, sempre.</summary>
    public Func<bool>? CanAct { get; set; }

    /// <summary>I posti fra cui scegliere.</summary>
    public IReadOnlyList<InteractionSpot> Spots
    {
        get => _spots;
        set => _spots = value ?? [];
    }

    /// <summary>I posti che vanno e vengono, chiesti a ogni scelta (SNZ-43); senza, nessuno.</summary>
    public Func<IReadOnlyList<InteractionSpot>>? Nearby { get; set; }

    /// <summary>Il posto di questo invito che è scelto adesso, o <c>null</c>.</summary>
    public InteractionSpot? Chosen { get; private set; }

    /// <summary>L'elenco: visibile solo mentre questo invito ha la scelta.</summary>
    public VBoxContainer List => _list ??= GetNode<VBoxContainer>("List");

    /// <summary>L'etichetta della riga scelta: visibile solo mentre c'è; senza scelta, quella della prima riga, nascosta.</summary>
    public Label Label => Rows[_labelRow].Text;

    /// <summary>Quante righe si vedono adesso.</summary>
    public int ShownRows { get; private set; }

    private List<Row> Rows
    {
        get
        {
            if (_rows.Count == 0)
            {
                BuildRows();
            }

            return _rows;
        }
    }

    public override void _EnterTree() => Present.Add(this);

    public override void _ExitTree() => Present.Remove(this);

    public override void _Ready()
    {
        Layout();
        Display(null);
    }

    public override void _Notification(int what)
    {
        if (what == NotificationTranslationChanged)
        {
            _glyphDevice = null;
        }
    }

    public override void _Process(double delta)
    {
        Refresh();
        if (_held is null && Chosen is null)
        {
            return;
        }

        // Col dorsale tenuto X è un'abilità (SNZ-297), e resta sua finché non si rilascia: non interagisce.
        var chorded = Player is PlayerController { Combat.Chord: var chord } && chord.Claims(0);
        var isPressed = !chorded && Input.IsActionPressed(ActionName);
        if (_held is { } held && (held != Chosen || !isPressed))
        {
            _held = null;
            if (IsInstanceValid(held))
            {
                held.Holding?.Invoke(false, 0);
            }
        }

        if (Chosen is { Holding: { } holding } heldNow)
        {
            if (isPressed)
            {
                _held = heldNow;
                holding(true, delta);
            }
        }
        else if (Chosen is { } chosen && !chorded && Input.IsActionJustPressed(ActionName))
        {
            chosen.Use();
        }
    }

    // Prima di tutti gli altri: con l'elenco aperto la rotellina e la croce su e giù spostano la scelta e non vanno oltre. Lo fa solo
    // l'invito che mostra l'elenco.
    public override void _Input(InputEvent @event)
    {
        if (Chosen is null || _menu is not { Count: > 1 } menu)
        {
            return;
        }

        var steps = @event.IsActionPressed(NextName) ? 1 : @event.IsActionPressed(PreviousName) ? -1 : 0;
        if (steps == 0 || !menu.Scroll(steps))
        {
            return;
        }

        // Il personaggio non vede più il comando: il dispositivo usato per ultimo glielo dice l'invito.
        if (Player is PlayerController { Devices: var devices })
        {
            if (@event is InputEventJoypadButton)
            {
                devices.GamepadUsed();
            }
            else
            {
                devices.KeyboardMouseUsed();
            }
        }

        GetViewport().SetInputAsHandled();
        Refresh();
    }

    /// <summary>Sceglie di nuovo l'invito, da dove sono adesso il personaggio e la camera.</summary>
    public void Refresh()
    {
        Chosen = Pick();
        Display(Chosen is null ? null : _menu);
    }

    /// <summary>L'invito d'esempio delle catture (SNZ-217): le righe <paramref name="texts"/>, con la scelta <paramref name="chosen"/>.</summary>
    public void ShowSample(IReadOnlyList<string> texts, int chosen)
    {
        ArgumentNullException.ThrowIfNull(texts);
        UpdateGlyph();
        var rows = Rows;
        var shown = Math.Min(texts.Count, rows.Count);
        for (var row = 0; row < rows.Count; row++)
        {
            ShowRow(rows[row], row < shown ? texts[row] : null, row == chosen);
        }

        (ShownRows, _labelRow) = (shown, Math.Clamp(chosen, 0, rows.Count - 1));
        List.Visible = shown > 0;
    }

    private InteractionSpot? Pick()
    {
        if (!CanPick)
        {
            return null;
        }

        _offered.Clear();
        _reaches.Clear();
        Offer(_offered, _reaches);
        var mine = _offered.Count;
        if (mine == 0)
        {
            return null;
        }

        foreach (var other in Present)
        {
            if (other != this && other.CanPick)
            {
                other.Offer(_offered, _reaches);
            }
        }

        _centers.Clear();
        foreach (var spot in _offered)
        {
            _centers.Add(ToCore(spot.Center));
        }

        var menu = _menu ??= new InteractionMenu<InteractionSpot>(Rows.Count);
        var body = Player!.GlobalPosition + (Vector3.Up * InteractionSpot.CenterHeight);
        menu.Update(ToCore(body), ToCore(Camera!.GlobalPosition), ToCore(-Camera.GlobalBasis.Z), _centers, _reaches, _offered);
        return menu.SelectedIndex is { } chosen && chosen < mine ? _offered[chosen] : null;
    }

    private bool CanPick => Player is { } player && Camera is { } camera && player.IsInsideTree() && camera.IsInsideTree() && CanAct?.Invoke() != false;

    // I posti che offre adesso, con la sua portata: quelli del luogo, se ci sono ancora tutti, e quelli che vanno e vengono.
    private void Offer(List<InteractionSpot> into, List<float> reaches)
    {
        for (var index = 0; index < _spots.Count; index++)
        {
            if (!IsInstanceValid(_spots[index]) || !_spots[index].IsInsideTree())
            {
                return;
            }
        }

        for (var index = 0; index < _spots.Count; index++)
        {
            // Un posto che adesso non invita (SNZ-34: un nodo consumato, un distruttibile rotto) non entra nella scelta.
            if (_spots[index].Offered?.Invoke() != false)
            {
                into.Add(_spots[index]);
                reaches.Add(Reach);
            }
        }

        if (Nearby?.Invoke() is not { } nearby)
        {
            return;
        }

        for (var index = 0; index < nearby.Count; index++)
        {
            if (IsInstanceValid(nearby[index]) && nearby[index].IsInsideTree() && nearby[index].Offered?.Invoke() != false)
            {
                into.Add(nearby[index]);
                reaches.Add(Reach);
            }
        }
    }

    // Le righe dell'elenco, da quella in cima che si vede; senza elenco, nessuna.
    private void Display(InteractionMenu<InteractionSpot>? menu)
    {
        var rows = Rows;
        var shown = menu?.Shown ?? 0;
        if (shown > 0)
        {
            UpdateGlyph();
        }

        _labelRow = 0;
        for (var row = 0; row < rows.Count; row++)
        {
            if (row < shown)
            {
                var index = menu!.Top + row;
                var chosen = index == menu.Selected;
                ShowRow(rows[row], menu.ItemAt(index).Invitation(), chosen);
                _labelRow = chosen ? row : _labelRow;
            }
            else
            {
                ShowRow(rows[row], null, false);
            }
        }

        ShownRows = shown;
        List.Visible = shown > 0;
    }

    // Il testo e l'aspetto di una riga cambiano solo quando cambiano: niente da ridire al motore a ogni fotogramma.
    private void ShowRow(Row row, string? text, bool chosen)
    {
        var used = text is not null;
        if (row.Used != used)
        {
            (row.Used, row.Panel.Visible, row.Text.Visible) = (used, used, used);
        }

        if (used && !string.Equals(row.Shown, text, StringComparison.Ordinal))
        {
            (row.Shown, row.Text.Text) = (text, text);
        }

        if (row.Chosen != chosen)
        {
            row.Chosen = chosen;
            row.Panel.ThemeTypeVariation = chosen ? RowChosenType : RowType;
            row.Text.ThemeTypeVariation = chosen ? TextChosenType : TextType;
        }

        if (!string.Equals(row.Glyph, _glyph, StringComparison.Ordinal))
        {
            (row.Glyph, row.Key.Text) = (_glyph, _glyph);
        }

        var keyShown = chosen && _glyph.Length > 0;
        if (row.KeyShown != keyShown)
        {
            (row.KeyShown, row.Key.Visible) = (keyShown, keyShown);
        }
    }

    // Il simbolo di «interact» per il dispositivo usato per ultimo, dalla mappa dei comandi; rifatto solo se cambia il dispositivo o la lingua.
    private void UpdateGlyph()
    {
        var device = Player is PlayerController { Devices: var devices } ? devices.Active : ControlDevice.KeyboardMouse;
        if (_glyphDevice == device)
        {
            return;
        }

        _glyphDevice = device;
        _glyph = ControlScheme.Glyph(InputMapBindings.Of(ActionName), device) switch
        {
            { IsTextKey: true } key => Tr(key.Value),
            { } literal => literal.Value,
            null => string.Empty,
        };
    }

    // Le righe, quante ne dice il tema, fatte una volta sola: il simbolo del tasto e il testo, in un riquadro.
    private void BuildRows()
    {
        var list = List;
        var count = Math.Max(1, list.GetThemeConstant("rows", ListType));
        var gap = list.GetThemeConstant("key_gap", ListType);
        for (var index = 0; index < count; index++)
        {
            var panel = new PanelContainer { Name = $"Row{index}", ThemeTypeVariation = RowType, MouseFilter = Control.MouseFilterEnum.Ignore, Visible = false };
            var line = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
            line.AddThemeConstantOverride("separation", gap);
            var key = new Label
            {
                Name = "Key",
                ThemeTypeVariation = KeyType,
                AutoTranslateMode = Node.AutoTranslateModeEnum.Disabled,
                VerticalAlignment = VerticalAlignment.Center,
                Visible = false,
            };
            var text = new Label
            {
                Name = "Text",
                ThemeTypeVariation = TextType,
                AutoTranslateMode = Node.AutoTranslateModeEnum.Disabled,
                VerticalAlignment = VerticalAlignment.Center,
                Visible = false,
            };
            line.AddChild(key);
            line.AddChild(text);
            panel.AddChild(line);
            list.AddChild(panel);
            _rows.Add(new Row(panel, key, text));
        }
    }

    // Le misure del tema: l'elenco a destra del mirino, dal centro dello schermo.
    private void Layout()
    {
        var list = List;
        var x = list.GetThemeConstant("offset_x", ListType);
        var y = list.GetThemeConstant("offset_y", ListType);
        (list.OffsetLeft, list.OffsetRight, list.OffsetTop, list.OffsetBottom) = (x, x, y, y);
    }

    private static CoreVector3 ToCore(Vector3 vector) => new(vector.X, vector.Y, vector.Z);

    // Una riga dell'elenco e ciò che mostra adesso.
    private sealed class Row(PanelContainer panel, Label key, Label text)
    {
        public PanelContainer Panel { get; } = panel;

        public Label Key { get; } = key;

        public Label Text { get; } = text;

        public bool Used { get; set; }

        public bool Chosen { get; set; }

        public bool KeyShown { get; set; }

        public string? Shown { get; set; }

        public string? Glyph { get; set; }
    }
}
