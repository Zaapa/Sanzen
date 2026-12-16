using System.Collections.Generic;
using System.Globalization;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Localization;

namespace Sanzen.UI.Directions;

/// <summary>
/// L'HUD di una direzione dell'interfaccia (SNZ-194): la stessa vita e la stessa pozione dell'HUD di oggi
/// (<see cref="CombatHud"/>, che resta sotto, nascosto, e beve quando si preme qui), più la resistenza dello scudo e le
/// abilità del personaggio con la loro attesa. Solo presentazione: legge il combattente, non decide niente.
/// La scena della direzione mette i pezzi dove vuole; qui si trovano per nome unico (<c>%HealthBar</c>…), e le caselle
/// delle abilità nascono da <c>%SlotTemplate</c>, che ha i figli <c>Name</c> e <c>Cooldown</c>.
/// </summary>
public partial class DirectionHud : Control
{
    private const string AbilityNameFormat = "ability.{0}.name";

    private readonly List<(Control Slot, Label Name, ProgressBar Cooldown)> _slots = [];
    private double[] _longest = [];
    private string?[] _shownAbilities = [];
    private (int Current, int Max, int Potions, bool CanDrink, string Language)? _shown;
    private ProgressBar? _healthBar;
    private Label? _healthText;
    private ProgressBar? _staminaBar;
    private Button? _potion;

    /// <summary>Quante caselle d'abilità mostra: quelle del personaggio e poi le vuote.</summary>
    [Export]
    public int SlotCount { get; set; } = 4;

    /// <summary>L'HUD di oggi, da cui legge.</summary>
    public CombatHud? Source { get; set; }

    public override void _Ready()
    {
        _healthBar = GetNode<ProgressBar>("%HealthBar");
        _healthText = GetNode<Label>("%HealthText");
        _staminaBar = GetNode<ProgressBar>("%StaminaBar");
        _potion = GetNode<Button>("%PotionSlot");
        _potion.Pressed += () => Source?.PotionButton.EmitSignal(BaseButton.SignalName.Pressed);
        var template = GetNode<Control>("%SlotTemplate");
        template.Visible = false;
        for (var i = 0; i < SlotCount; i++)
        {
            var slot = (Control)template.Duplicate();
            slot.Visible = true;
            template.GetParent().AddChild(slot);
            template.GetParent().MoveChild(slot, template.GetIndex());
            _slots.Add((slot, slot.GetNode<Label>("Name"), slot.GetNode<ProgressBar>("Cooldown")));
        }

        _longest = new double[SlotCount];
        _shownAbilities = new string?[SlotCount];
    }

    public override void _Process(double delta)
    {
        if (Source?.Combatant is not { } combatant)
        {
            return;
        }

        var now = (combatant.Health.Current, combatant.Health.Max, Source.Potions, Source.CanDrink, Localization.Language);
        if (_shown != now)
        {
            ShowHealthAndPotion(now);
        }

        if (combatant.Guard is { } guard)
        {
            _staminaBar!.MaxValue = guard.Definition.Stamina;
            _staminaBar.Value = guard.Stamina;
        }
        else
        {
            _staminaBar!.MaxValue = 1;
            _staminaBar.Value = 1;
        }

        var abilities = combatant.Abilities.Abilities;
        for (var i = 0; i < _slots.Count; i++)
        {
            var (_, name, cooldown) = _slots[i];
            var id = i < abilities.Count ? abilities[i].Value : null;
            if (!ReferenceEquals(id, _shownAbilities[i]) || _shown?.Language != now.Language)
            {
                _shownAbilities[i] = id;
                name.Text = id is null ? string.Empty : Tr(string.Format(CultureInfo.InvariantCulture, AbilityNameFormat, id));
            }

            var remaining = id is null ? 0 : combatant.Abilities.RemainingCooldown(abilities[i]);
            _longest[i] = remaining <= 0 ? 0 : System.Math.Max(_longest[i], remaining);
            cooldown.Value = _longest[i] > 0 ? remaining / _longest[i] : 0;
        }

        _shown = now;
    }

    private void ShowHealthAndPotion((int Current, int Max, int Potions, bool CanDrink, string Language) now)
    {
        _healthBar!.MaxValue = now.Max;
        _healthBar.Value = now.Current;
        _healthText!.Text = TextTemplate.Fill(Tr(CombatHud.HealthKey), new Dictionary<string, string>
        {
            ["current"] = now.Current.ToString(CultureInfo.InvariantCulture),
            ["max"] = now.Max.ToString(CultureInfo.InvariantCulture),
        });
        _potion!.Text = TextTemplate.Fill(Tr(CombatHud.PotionKey), new Dictionary<string, string>
        {
            ["count"] = now.Potions.ToString(CultureInfo.InvariantCulture),
        });
        _potion.Disabled = !now.CanDrink;
    }
}
