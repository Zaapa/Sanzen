using System;
using System.Collections.Generic;
using System.Globalization;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Localization;
using Sanzen.Core.Rules.Characters;
using Sanzen.Core.Rules.Combat;
using Sanzen.Gameplay;

namespace Sanzen.UI;

/// <summary>
/// Le abilità e gli stati nell'HUD (SNZ-302, docs/ABILITA_CLASSE.md §7), nel tema «Forgia» (<c>HudAbilities</c>, <c>HudAbility</c>, <c>StatusPainter</c>):
/// in una riga subito sopra la vita e la stamina, allineata a sinistra con loro (SNZ-379), le icone delle due abilità dei posti della classe, col tasto sotto (R e F, o LB+X e LB+Y col controller, dal dispositivo usato
/// per ultimo); in ricarica l'icona si scurisce dal basso e mostra i secondi che mancano, grigia se adesso non partirebbe, col bordo del suo colore se è
/// la freccia incoccata; tenendo il dorsale col controller le icone si ingrandiscono. La riga si nasconde con la colonna delle barre (in fucina e in
/// laboratorio, SNZ-253) ed è un riquadro dell'HUD per i segni (<see cref="OffscreenMarks.HudGroup"/>, nella scena). Sotto la vita, piccole, le icone degli stati di chi gioca: «protetto»
/// col suo tempo che si svuota. Solo presentazione: come si vedono lo dicono <see cref="AbilityDial"/> e <see cref="StatusDial"/>. Ogni nodo si fa una
/// volta sola, e si tocca solo quando ciò che mostra cambia: niente si crea per fotogramma.
/// </summary>
public partial class CombatHud
{
    /// <summary>Il simbolo dell'abilità col controller: il dorsale tenuto e il pulsante, con <c>{shoulder}</c> e <c>{button}</c>.</summary>
    public const string ChordKey = "hud.ability.chord";

    // Quanti secondi di ricarica hanno il loro testo pronto: oltre, il numero si scrive quando cambia.
    private const int ReadySeconds = 100;

    private static readonly StringName AbilitiesType = "HudAbilities";
    private static readonly StringName FrameType = "HudAbility";
    private static readonly StringName[] LitTypes = ["HudAbilityLit", "HudAbilityFire", "HudAbilityFrost"];
    private static readonly StringName[] HueNames = ["plain", "fire", "frost"];
    private static readonly StringName ShadeType = "HudAbilityShade";
    private static readonly StringName BlockedName = "blocked";
    private static readonly string[] SecondsTexts = new string[ReadySeconds];

    private readonly AbilityIcon[] _abilities = new AbilityIcon[ClassDef.AbilitySlotCount];
    private readonly AbilityDial _abilityDial = new();
    private readonly StatusDial _statusDial = new();
    private readonly StatusBadge[] _badges = new StatusBadge[StatusDial.Most];
    private readonly List<StatusMark> _ownStatuses = [];
    private Control? _abilitiesBox;
    private StatusPainter? _statusPainter;
    private (ControlDevice Device, string Language)? _glyphsFor;
    private bool? _enlarged;

    /// <summary>Le abilità dei posti, dal registro (<see cref="AbilityCaster.AbilityOf"/>): la mette <see cref="Bind"/>.</summary>
    public Func<AbilityId, AbilityDef?>? AbilityOf { get; set; }

    /// <summary>La riga delle icone delle abilità, coi tasti, subito sopra la vita.</summary>
    public Control Abilities => _abilitiesBox ??= GetNode<Control>("Abilities");

    /// <summary>Le icone delle abilità, nell'ordine dei posti.</summary>
    public IReadOnlyList<AbilityIcon> AbilityIcons => _abilities;

    /// <summary>Chi disegna le icone degli stati di chi gioca, sotto la vita.</summary>
    public StatusPainter Statuses => _statusPainter ??= GetNode<StatusPainter>("Statuses");

    /// <summary>Le icone degli stati di chi gioca come si vedono adesso.</summary>
    public IReadOnlyList<StatusMark> OwnStatuses => _ownStatuses;

    // Le icone delle abilità e il pittore degli stati, fatti una volta sola.
    private void BuildAbilities()
    {
        for (var seconds = 0; seconds < ReadySeconds; seconds++)
        {
            SecondsTexts[seconds] ??= seconds.ToString(CultureInfo.InvariantCulture);
        }

        var box = Abilities;
        for (var slot = 0; slot < _abilities.Length; slot++)
        {
            _abilities[slot] = new AbilityIcon(box, slot);
        }

        // La riga sta sopra la colonna delle barre, che cresce verso l'alto quando compare la stamina: si risistema quando la colonna cambia misura.
        Bars.Resized += () => PlaceAbilities(_enlarged ?? false);

        var painter = new StatusPainter { Name = "Statuses", MouseFilter = Control.MouseFilterEnum.Ignore, TextureFilter = CanvasItem.TextureFilterEnum.Nearest };
        painter.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        painter.Marks = _ownStatuses;
        AddChild(painter);
        _statusPainter = painter;
    }

    /// <summary>Le icone delle abilità: il posto, la ricarica, l'essere grigie o accese, il tasto e la misura, toccati solo quando cambiano.</summary>
    internal void RefreshAbilities()
    {
        var combatant = _combatant!;
        var enlarged = _player?.Chord.IsHeld ?? false;
        if (_enlarged != enlarged)
        {
            _enlarged = enlarged;
            PlaceAbilities(enlarged);
        }

        RefreshGlyphs();
        var nocked = _player?.Nocked;
        var any = false;
        for (var slot = 0; slot < _abilities.Length; slot++)
        {
            var icon = _abilities[slot];
            var id = combatant.Abilities.InSlot(slot);
            if (icon.Ability != id)
            {
                icon.Show(id, id is { } ability ? AbilityOf?.Invoke(ability) : null, Abilities);
            }

            if (icon.Definition is { } definition)
            {
                icon.Look(_abilityDial.Read(combatant, slot, definition, nocked), Abilities);
                any = true;
            }
        }

        // Con la colonna delle barre (nascosta in fucina e in laboratorio) si nasconde anche la riga.
        var visible = any && Bars.Visible;
        if (Abilities.Visible != visible)
        {
            Abilities.Visible = visible;
        }
    }

    // Il tasto sotto le icone, dal dispositivo usato per ultimo: rifatto solo se cambia il dispositivo o la lingua.
    private void RefreshGlyphs()
    {
        var now = (Device: _devices?.Active ?? ControlDevice.KeyboardMouse, Language: Localization.Language);
        if (_glyphsFor == now)
        {
            return;
        }

        _glyphsFor = now;
        for (var slot = 0; slot < _abilities.Length; slot++)
        {
            _abilities[slot].Key.Text = GlyphOf(PlayerCombat.AbilityActions[slot], now.Device);
        }
    }

    private string GlyphOf(StringName action, ControlDevice device)
    {
        var button = Glyph(action, device);
        if (device == ControlDevice.KeyboardMouse || button.Length == 0)
        {
            return button;
        }

        return TextTemplate.Fill(Tr(ChordKey), new Dictionary<string, string>
        {
            ["shoulder"] = Glyph(PlayerCombat.ShoulderAction, device),
            ["button"] = button,
        });
    }

    private string Glyph(StringName action, ControlDevice device) => ControlScheme.Glyph(InputMapBindings.Of(action), device) switch
    {
        { IsTextKey: true } key => Tr(key.Value),
        { } literal => literal.Value,
        null => string.Empty,
    };

    /// <summary>Gli stati di chi gioca, in fila e centrati sotto la vita.</summary>
    internal void RefreshOwnStatuses()
    {
        var combatant = _combatant!;
        var had = _ownStatuses.Count;
        _ownStatuses.Clear();
        var count = _statusDial.Read(combatant.Statuses, combatant.Id, _badges);
        if (count > 0)
        {
            var painter = Statuses;
            var step = painter.MarkSize + painter.Gap;
            var bars = Bars.GetGlobalRect();
            var at = new Vector2(bars.GetCenter().X - ((count - 1) * step / 2f), bars.End.Y + painter.Gap + (painter.MarkSize / 2f));
            for (var index = 0; index < count; index++)
            {
                _ownStatuses.Add(new StatusMark(at + new Vector2(index * step, 0f), _badges[index]));
            }
        }

        if (had > 0 || count > 0)
        {
            Statuses.QueueRedraw();
        }
    }

    // Le misure del tema: una riga subito sopra la colonna delle barre (bars_gap più in su della sua cima), allineata a sinistra con lei, le icone
    // in alto e i tasti sotto, dentro la riga; più grandi col dorsale tenuto, e la riga cresce verso l'alto.
    private void PlaceAbilities(bool enlarged)
    {
        var box = Abilities;
        var bars = Bars;
        var size = box.GetThemeConstant(enlarged ? "big_size" : "size", AbilitiesType);
        var separation = box.GetThemeConstant("separation", AbilitiesType);
        var keyGap = box.GetThemeConstant("key_gap", AbilitiesType);
        var key = _abilities[0].Key;
        var keyHeight = Mathf.Ceil(key.GetThemeFont("font").GetHeight(key.GetThemeFontSize("font_size")));
        var width = (_abilities.Length * size) + ((_abilities.Length - 1) * separation);
        var barsTop = bars.OffsetBottom - bars.Size.Y;
        box.OffsetLeft = -bars.GetThemeConstant("width", BarsType) / 2f;
        box.OffsetRight = box.OffsetLeft + width;
        box.OffsetBottom = barsTop - box.GetThemeConstant("bars_gap", AbilitiesType);
        box.OffsetTop = box.OffsetBottom - size - keyGap - keyHeight;
        for (var slot = 0; slot < _abilities.Length; slot++)
        {
            _abilities[slot].Place(new Vector2(slot * (size + separation), 0f), size, keyHeight);
        }
    }

    /// <summary>
    /// L'icona di un posto abilità (SNZ-302): il riquadro di ferro (<c>HudAbility</c>, acceso se incoccata), l'immagine dell'abilità o il suo ripiego
    /// (un quadrato del suo colore), l'ombra della ricarica, i secondi e, sotto, il tasto.
    /// </summary>
    public sealed class AbilityIcon
    {
        private AbilityLook? _shown;

        internal AbilityIcon(Control box, int slot)
        {
            Frame = new Panel { Name = $"Ability{slot}", ThemeTypeVariation = FrameType, MouseFilter = Control.MouseFilterEnum.Ignore, ClipContents = true };
            Picture = new TextureRect
            {
                Name = "Picture",
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            Fallback = new ColorRect { Name = "Fallback", MouseFilter = Control.MouseFilterEnum.Ignore, Visible = false };
            // L'ombra è una barra che cala dall'alto: cambiarle il valore la ridisegna soltanto, senza spostare né ridimensionare un nodo (che costa).
            Shade = new ProgressBar
            {
                Name = "Shade",
                ThemeTypeVariation = ShadeType,
                FillMode = (int)ProgressBar.FillModeEnum.BottomToTop,
                ShowPercentage = false,
                MaxValue = 1,
                Step = 0,
                MouseFilter = Control.MouseFilterEnum.Ignore,
                Visible = false,
            };
            Seconds = new Label
            {
                Name = "Seconds",
                ThemeTypeVariation = "HudLabel",
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                AutoTranslateMode = Node.AutoTranslateModeEnum.Disabled,
                MouseFilter = Control.MouseFilterEnum.Ignore,
                Visible = false,
            };
            Key = new Label
            {
                Name = $"Key{slot}",
                ThemeTypeVariation = "StackLabel",
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Top,
                AutoTranslateMode = Node.AutoTranslateModeEnum.Disabled,
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            Frame.AddChild(Picture);
            Frame.AddChild(Fallback);
            Frame.AddChild(Shade);
            Frame.AddChild(Seconds);
            box.AddChild(Frame);
            box.AddChild(Key);
        }

        /// <summary>L'abilità del posto; <c>null</c> se il posto è vuoto.</summary>
        public AbilityId? Ability { get; private set; }

        /// <summary>La sua definizione; <c>null</c> se il posto è vuoto o il registro non c'è ancora.</summary>
        public AbilityDef? Definition { get; private set; }

        /// <summary>Il suo colore, dal suo effetto.</summary>
        public AbilityHue Hue { get; private set; }

        /// <summary>Come si vede adesso.</summary>
        public AbilityLook? Shown => _shown;

        /// <summary>Il riquadro.</summary>
        public Panel Frame { get; }

        /// <summary>L'immagine dell'abilità, se c'è.</summary>
        public TextureRect Picture { get; }

        /// <summary>Il ripiego, finché l'immagine non c'è.</summary>
        public ColorRect Fallback { get; }

        /// <summary>L'ombra della ricarica, dal basso: piena quanto la ricarica che resta.</summary>
        public ProgressBar Shade { get; }

        /// <summary>I secondi che mancano alla fine della ricarica.</summary>
        public Label Seconds { get; }

        /// <summary>Il simbolo del tasto, sotto l'icona.</summary>
        public Label Key { get; }

        internal void Show(AbilityId? ability, AbilityDef? definition, Control theme)
        {
            (Ability, Definition, _shown) = (ability, definition, null);
            Hue = definition is null ? AbilityHue.Plain : AbilityDial.HueOf(definition);
            Picture.Texture = ability is { } id ? HudIcons.Of(id) : null;
            Fallback.Color = theme.GetThemeColor(HueNames[(int)Hue], AbilitiesType);
            Fallback.Visible = definition is not null && Picture.Texture is null;
            Frame.Visible = Key.Visible = definition is not null;
        }

        internal void Look(AbilityLook look, Control theme)
        {
            if (_shown == look)
            {
                return;
            }

            var was = _shown;
            _shown = look;
            if (was?.Shade != look.Shade)
            {
                Shade.Visible = look.Shade > 0;
                Shade.Value = look.Shade;
            }

            if (was?.SecondsLeft != look.SecondsLeft)
            {
                Seconds.Visible = look.SecondsLeft > 0;
                Seconds.Text = look.SecondsLeft <= 0 ? string.Empty
                    : look.SecondsLeft < ReadySeconds ? SecondsTexts[look.SecondsLeft] : look.SecondsLeft.ToString(CultureInfo.InvariantCulture);
            }

            if (was?.IsBlocked != look.IsBlocked)
            {
                var tint = look.IsBlocked ? theme.GetThemeColor(BlockedName, AbilitiesType) : Colors.White;
                (Picture.Modulate, Fallback.Modulate) = (tint, tint);
            }

            if (was?.IsNocked != look.IsNocked)
            {
                Frame.ThemeTypeVariation = look.IsNocked ? LitTypes[(int)Hue] : FrameType;
            }
        }

        internal void Place(Vector2 at, int size, float keyHeight)
        {
            Frame.Position = at;
            Frame.Size = new Vector2(size, size);
            var margin = Frame.GetThemeConstant("icon_margin", AbilitiesType);
            Picture.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            (Picture.OffsetLeft, Picture.OffsetTop, Picture.OffsetRight, Picture.OffsetBottom) = (margin, margin, -margin, -margin);
            var inset = size * 0.28f;
            Fallback.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            (Fallback.OffsetLeft, Fallback.OffsetTop, Fallback.OffsetRight, Fallback.OffsetBottom) = (inset, inset, -inset, -inset);
            Shade.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            Seconds.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            Key.Position = at + new Vector2(-size, size + Frame.GetThemeConstant("key_gap", AbilitiesType));
            Key.Size = new Vector2(size * 3, keyHeight);
        }
    }
}
