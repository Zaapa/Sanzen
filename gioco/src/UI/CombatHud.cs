using System;
using System.Collections.Generic;
using System.Globalization;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Localization;
using Sanzen.Core.Rules.Combat;

namespace Sanzen.UI;

/// <summary>
/// L'HUD minimo del combattimento (T-018): la vita del personaggio di questo PC, in numeri e in una barra (nel tema «Forgia»,
/// SNZ-75), e il tasto della pozione con
/// quante ne ha; il tasto è disattivato quando la pozione non si può bere (senza pozioni, a vita piena o con una schermata aperta). Premerlo è come il tasto rapido. Solo presentazione:
/// la vita e le pozioni le dice Sanzen.Core.
/// </summary>
public partial class CombatHud : CanvasLayer
{
    /// <summary>Il testo della vita, con <c>{current}</c> e <c>{max}</c>.</summary>
    public const string HealthKey = "hud.health";

    /// <summary>Il testo del tasto della pozione, con <c>{count}</c>.</summary>
    public const string PotionKey = "hud.potion";

    private Combatant? _combatant;
    private Func<int>? _potionCount;
    private Func<bool>? _canDrink;
    private Action? _drink;
    private (int Current, int Max, int Potions, bool CanDrink, string Language)? _shown;

    public Label HealthLabel => GetNode<Label>("Box/Row/HealthBar/Health");

    /// <summary>La barra della vita, piena quanto la vita.</summary>
    public ProgressBar HealthBar => GetNode<ProgressBar>("Box/Row/HealthBar");

    public Button PotionButton => GetNode<Button>("Box/Row/Potion");

    public override void _Ready()
    {
        Visible = false;
        PotionButton.Pressed += () => _drink?.Invoke();
    }

    /// <summary>Da ora l'HUD mostra <paramref name="combatant"/> e le sue pozioni.</summary>
    public void Bind(Combatant combatant, Func<int> potionCount, Func<bool> canDrink, Action drink)
    {
        _combatant = combatant;
        _potionCount = potionCount;
        _canDrink = canDrink;
        _drink = drink;
        _shown = null;
        Visible = true;
        Refresh();
    }

    public override void _Process(double delta) => Refresh();

    /// <summary>Riscrive i testi se vita, pozioni o lingua sono cambiate.</summary>
    public void Refresh()
    {
        if (_combatant is null || _potionCount is null || _canDrink is null)
        {
            return;
        }

        var now = (Current: _combatant.Health.Current, Max: _combatant.Health.Max, Potions: _potionCount(), CanDrink: _canDrink(), Language: Localization.Language);
        if (_shown == now)
        {
            return;
        }

        _shown = now;
        HealthBar.MaxValue = Math.Max(1, now.Max);
        HealthBar.Value = now.Current;
        HealthLabel.Text = TextTemplate.Fill(Tr(HealthKey), new Dictionary<string, string>
        {
            ["current"] = now.Current.ToString(CultureInfo.InvariantCulture),
            ["max"] = now.Max.ToString(CultureInfo.InvariantCulture),
        });
        PotionButton.Text = TextTemplate.Fill(Tr(PotionKey), new Dictionary<string, string>
        {
            ["count"] = now.Potions.ToString(CultureInfo.InvariantCulture),
        });
        PotionButton.Disabled = !now.CanDrink;
    }
}
