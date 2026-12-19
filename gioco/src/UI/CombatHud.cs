using System;
using System.Collections.Generic;
using System.Globalization;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Localization;
using Sanzen.Core.Rules.Characters;
using Sanzen.Core.Rules.Combat;
using Sanzen.Gameplay;

namespace Sanzen.UI;

/// <summary>
/// L'HUD del combattimento (T-018, rifatto in SNZ-220, nel tema «Forgia» di SNZ-75): in basso al centro la vita del personaggio di
/// questo PC in una barra sottile, coi numeri «x/y» a destra sulla stessa riga, senza scritta, e sotto la stamina per chi ce l'ha (SNZ-246), spenta mentre è finita; nell'angolo in basso a destra
/// il rombo delle quattro scorciatoie (<see cref="QuickBarKeeper"/>: su, destra, giù, sinistra), ognuna con l'icona del suo oggetto,
/// quante se ne hanno e il tasto. Un posto che adesso non si può usare è spento. Le misure stanno nel tema (<c>HudBars</c>,
/// <c>QuickRombo</c>). Fuori dal dungeon (in città, negli edifici, al campo base) il rombo e le abilità non ci sono (SNZ-384, <see cref="PlayerCombat.HasClassKit"/>). Subito sopra la vita, in una riga allineata a sinistra con lei (SNZ-379), le due abilità della classe; sotto la vita gli stati di chi gioca (SNZ-302, <c>CombatHud.Abilities.cs</c>).
/// Solo presentazione: vita, resistenza, scorciatoie, abilità e stati le dice Sanzen.Core.
/// </summary>
public partial class CombatHud : CanvasLayer
{
    /// <summary>Il testo della vita, con <c>{current}</c> e <c>{max}</c>.</summary>
    public const string HealthKey = "hud.health";

    private const string BarsType = "HudBars";
    private const string RomboType = "QuickRombo";
    private static readonly StringName StaminaType = "HudStaminaBar";
    private static readonly StringName SpentStaminaType = "HudStaminaBarSpent";

    private readonly Button[] _slots = new Button[QuickBar.Size];
    private readonly Label[] _counts = new Label[QuickBar.Size];
    private readonly (ItemId? Item, int Count, bool Usable)[] _shownQuick = new (ItemId?, int, bool)[QuickBar.Size];
    private Combatant? _combatant;
    private PlayerCombat? _player;
    private (int Current, int Max, string Language)? _shown;
    private (int Stamina, bool Spent)? _shownStamina;
    private ProgressBar? _staminaBar;
    private VBoxContainer? _bars;
    private bool _quickShown;
    private Control? _rombo;
    private ControlDeviceTracker? _devices;

    public Label HealthLabel => GetNode<Label>("Bars/HealthBar/Health");

    /// <summary>La barra della vita, piena quanto la vita.</summary>
    public ProgressBar HealthBar => GetNode<ProgressBar>("Bars/HealthBar");

    /// <summary>La barra della stamina (SNZ-246): c'è solo per chi ne ha; mentre è finita ha l'aspetto <c>HudStaminaBarSpent</c>.</summary>
    public ProgressBar StaminaBar => _staminaBar ??= GetNode<ProgressBar>("Bars/StaminaBar");

    /// <summary>La colonna delle barre, in basso al centro.</summary>
    public VBoxContainer Bars => _bars ??= GetNode<VBoxContainer>("Bars");

    /// <summary>Il rombo delle scorciatoie, nell'angolo in basso a destra.</summary>
    public Control Rombo => _rombo ??= GetNode<Control>("Quick");

    /// <summary>
    /// Vero mentre una schermata copre l'angolo del rombo (l'inventario, che ha i suoi posti del rombo): allora il rombo dell'HUD non
    /// si vede. Lo mette chi apre la schermata.
    /// </summary>
    public Func<bool>? RomboCovered { get; set; }

    /// <summary>I quattro posti del rombo, nell'ordine di <see cref="QuickSlot"/>.</summary>
    public IReadOnlyList<Button> QuickSlots => _slots;

    /// <summary>Il numero di ogni posto: quanti oggetti del posto si hanno addosso, vuoto per un posto vuoto.</summary>
    public IReadOnlyList<Label> QuickCounts => _counts;

    public override void _Ready()
    {
        Visible = false;
        BuildRombo();
        BuildAbilities();
        Layout();
    }

    /// <summary>Da ora l'HUD mostra <paramref name="combatant"/> e il rombo di <paramref name="player"/>.</summary>
    public void Bind(Combatant combatant, PlayerCombat player)
    {
        _combatant = combatant;
        _player = player;
        _shown = null;
        _shownStamina = null;
        _quickShown = false;
        _devices = player.GetParentOrNull<PlayerController>()?.Devices;
        AbilityOf = player.Caster.AbilityOf;
        (_glyphsFor, _enlarged) = (null, null);
        foreach (var icon in _abilities)
        {
            icon.Show(null, null, Abilities);
        }

        Visible = true;
        Refresh();
    }

    public override void _Process(double delta) => Refresh();

    /// <summary>Riscrive barre, testi, rombo, abilità e stati se vita, stamina, scorciatoie, abilità, stati o lingua sono cambiati.</summary>
    public void Refresh()
    {
        if (_combatant is null)
        {
            return;
        }

        var now = (Current: _combatant.Health.Current, Max: _combatant.Health.Max, Language: Localization.Language);
        if (_shown != now)
        {
            _shown = now;
            HealthBar.MaxValue = Math.Max(1, now.Max);
            HealthBar.Value = now.Current;
            HealthLabel.Text = TextTemplate.Fill(Tr(HealthKey), new Dictionary<string, string>
            {
                ["current"] = now.Current.ToString(CultureInfo.InvariantCulture),
                ["max"] = now.Max.ToString(CultureInfo.InvariantCulture),
            });
        }

        RefreshStamina();
        RefreshQuick();
        RefreshAbilities();
        RefreshOwnStatuses();
    }

    // La stamina: la barra si riscrive solo se il suo numero intero o l'essere finita sono cambiati, senza allocare (il nodo e i nomi dell'aspetto
    // stanno da parte).
    private void RefreshStamina()
    {
        var pool = _combatant!.Stamina;
        (int Stamina, bool Spent)? now = pool is null ? null : ((int)Math.Round(pool.Current), pool.IsSpent);
        var bar = StaminaBar;
        if (_shownStamina == now && bar.Visible == pool is not null)
        {
            return;
        }

        var wasSpent = _shownStamina?.Spent;
        _shownStamina = now;
        bar.Visible = pool is not null;
        if (pool is not null)
        {
            bar.MaxValue = Math.Max(1, pool.Definition.Max);
            bar.Value = pool.Current;
            if (wasSpent != pool.IsSpent)
            {
                bar.ThemeTypeVariation = pool.IsSpent ? SpentStaminaType : StaminaType;
            }
        }
    }

    // Il rombo: un posto si riscrive solo se il suo oggetto, il suo numero o il poterlo usare sono cambiati.
    private void RefreshQuick()
    {
        // Fuori dal dungeon il rombo non c'è (SNZ-384): la classe vale dal piano 1 in poi.
        var rombo = Rombo;
        var shown = !(RomboCovered?.Invoke() ?? false) && (_player?.HasClassKit ?? true);
        if (rombo.Visible != shown)
        {
            rombo.Visible = shown;
        }

        if (_player?.Quick is not { } quick)
        {
            return;
        }

        for (var i = 0; i < QuickBar.Size; i++)
        {
            var slot = (QuickSlot)i;
            var now = (Item: quick.ItemAt(slot), Count: quick.CountAt(slot), Usable: _player.CanUseQuick(slot));
            if (_quickShown && _shownQuick[i] == now)
            {
                continue;
            }

            _shownQuick[i] = now;
            _slots[i].Icon = now.Item is { } item ? ItemIcon.Of(item) : null;
            _counts[i].Text = now.Item is null ? string.Empty : now.Count.ToString(CultureInfo.InvariantCulture);
            _slots[i].Disabled = !now.Usable;
        }

        _quickShown = true;
    }

    private void BuildRombo()
    {
        var rombo = Rombo;
        for (var i = 0; i < QuickBar.Size; i++)
        {
            var slot = new Button
            {
                Name = ((QuickSlot)i).ToString(),
                ThemeTypeVariation = "QuickSlot",
                FocusMode = Control.FocusModeEnum.None,
                MouseFilter = Control.MouseFilterEnum.Ignore,
                ExpandIcon = true,
                IconAlignment = HorizontalAlignment.Center,
                TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
                AutoTranslateMode = Node.AutoTranslateModeEnum.Disabled,
                Disabled = true,
            };
            var key = InventoryFigure.Corner(HorizontalAlignment.Left, VerticalAlignment.Top);
            key.Text = InventoryFigure.KeyOf(PlayerCombat.QuickActions[i]);
            _counts[i] = InventoryFigure.Corner(HorizontalAlignment.Right, VerticalAlignment.Bottom);
            slot.AddChild(key);
            slot.AddChild(_counts[i]);
            rombo.AddChild(slot);
            _slots[i] = slot;
        }
    }

    // Le misure del tema: la colonna delle barre in basso al centro, il rombo nell'angolo in basso a destra.
    private void Layout()
    {
        var bars = Bars;
        var width = bars.GetThemeConstant("width", BarsType);
        bars.AddThemeConstantOverride("separation", bars.GetThemeConstant("separation", BarsType));
        bars.OffsetLeft = -width / 2f;
        bars.OffsetRight = width / 2f;
        bars.OffsetBottom = -bars.GetThemeConstant("margin_bottom", BarsType);
        bars.OffsetTop = bars.OffsetBottom;
        HealthBar.CustomMinimumSize = new Vector2(width, 0);
        HealthLabel.OffsetLeft = bars.GetThemeConstant("label_gap", BarsType);
        StaminaBar.CustomMinimumSize = new Vector2(width, 0);

        var rombo = Rombo;
        var size = rombo.GetThemeConstant("slot_size", RomboType);
        var step = size + rombo.GetThemeConstant("gap", RomboType);
        var margin = rombo.GetThemeConstant("margin", RomboType);
        var side = (2 * step) + size;
        rombo.OffsetLeft = -margin - side;
        rombo.OffsetTop = -margin - side;
        rombo.OffsetRight = -margin;
        rombo.OffsetBottom = -margin;

        // Su, destra, giù, sinistra: i quattro vertici del rombo.
        Vector2[] places = [new(step, 0), new(2 * step, step), new(step, 2 * step), new(0, step)];
        for (var i = 0; i < QuickBar.Size; i++)
        {
            _slots[i].CustomMinimumSize = new Vector2(size, size);
            _slots[i].Position = places[i];
            _slots[i].Size = new Vector2(size, size);
        }

        PlaceAbilities(false);
    }
}
