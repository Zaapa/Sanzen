using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Localization;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Rules.Inventory;
using Sanzen.Core.Rules.Stats;
using Sanzen.Gameplay;
using Sanzen.UI;

namespace Sanzen.Tests;

/// <summary>
/// Livello 2 di SNZ-272, dentro la prova della schermata dell'inventario (stessa partita, da soli: decide questo PC con le regole
/// dell'ospite). Due armi uguali, una Comune e una Capolavoro: nella griglia ognuna ha la cornice del suo grado, quella del Comune che non
/// disegna niente; i dettagli del Capolavoro dicono il grado nel nome e il danno col suo bonus; indossate col controller, il posto dell'arma
/// prende la cornice del grado e il danno del combattente cresce del bonus del Capolavoro sul Comune, coi numeri di <c>inventory.grades</c>.
/// </summary>
public static class ItemGradeCheck
{
    public static async Task<List<string>> Run(Node host, InventoryScreen screen, CarriedItems carried, ContentDb content, ItemDef weapon, Stats stats)
    {
        var failures = new List<string>();
        var grades = content.Parameters.Inventory.Grades;
        var inventory = carried.Inventory;
        foreach (var placed in inventory.Placed.ToList())
        {
            inventory.Set(inventory.SlotAt(placed.X, placed.Y), null);
        }

        inventory.Set(0, new ItemPile(Guid.NewGuid(), weapon.Id, 1));
        var best = Enumerable.Range(1, inventory.Slots.Count - 1).First(slot => inventory.Fits(slot, weapon.Id));
        inventory.Set(best, new ItemPile(Guid.NewGuid(), weapon.Id, 1, ItemGrade.Masterwork));
        screen.Toggle();
        screen.Toggle();
        await Frames(host, 1);
        var grid = screen.Grid;

        var shown = (Variation(grid.Tiles[0].Frame), Variation(grid.Tiles[best].Frame));
        if (shown != ("ItemGradeCommon", "ItemGradeMasterwork"))
        {
            failures.Add($"gradi: le cornici della spada Comune e del Capolavoro sono {shown}, attese ItemGradeCommon e ItemGradeMasterwork");
        }

        if (screen.Grid.GetThemeStylebox("panel", "ItemGradeMasterwork") is not StyleBoxFlat { DrawCenter: false } gold || gold.BorderWidthTop <= 0
            || screen.Grid.GetThemeStylebox("panel", "ItemGradeCommon") is not StyleBoxEmpty)
        {
            failures.Add("gradi: nel tema «Forgia» la cornice del Capolavoro non è un bordo, o quella del Comune disegna qualcosa");
        }

        // I dettagli del Capolavoro: il nome col grado, il danno col bonus.
        grid.Cells[best].GrabFocus();
        await Frames(host, 1);
        var name = Translate(ContentTextKeys.NameKey(ContentTextKeys.ItemType, weapon.Id.Value)) + " · Capolavoro";
        var damage = Fill("inventory.value.damage", grades.Damage(weapon, ItemGrade.Masterwork));
        if (screen.Details.NameLabel.Text != name || !screen.Details.ValuesLabel.Text.Contains(damage, StringComparison.Ordinal) || ItemText.Name(weapon.Id) != Translate(ContentTextKeys.NameKey(ContentTextKeys.ItemType, weapon.Id.Value)))
        {
            failures.Add($"gradi: i dettagli del Capolavoro sono «{screen.Details.NameLabel.Text}» · «{screen.Details.ValuesLabel.Text.Replace('\n', '/')}», attesi «{name}» e «{damage}»; il Comune è «{ItemText.Name(weapon.Id)}»");
        }

        // Indossate col controller, prima la Comune e poi il Capolavoro.
        var common = await Wear(host, screen, 0, stats);
        var masterwork = await Wear(host, screen, inventory.Slots.ToList().FindIndex(pile => pile?.Grade == ItemGrade.Masterwork), stats);
        var bonus = grades.Damage(weapon, ItemGrade.Masterwork) - grades.Damage(weapon, ItemGrade.Common);
        if (carried.Equipment.Weapon?.Grade != ItemGrade.Masterwork || masterwork - common != bonus || Variation(screen.WeaponButton) != "ItemGradeMasterwork"
            || !screen.Figure.WornText(EquipmentSlot.Weapon).StartsWith(name, StringComparison.Ordinal))
        {
            failures.Add($"gradi: indossato il Capolavoro il danno passa da {common} a {masterwork} (atteso +{bonus}), il posto dell'arma ha la cornice {Variation(screen.WeaponButton)} e dice «{screen.Figure.WornText(EquipmentSlot.Weapon)}»");
        }

        failures.AddRange(InventoryScreenCheck.ShownStatsAreTheCombatants(screen, stats, "col Capolavoro indossato"));
        return failures;
    }

    private static async Task<int> Wear(Node host, InventoryScreen screen, int slot, Stats stats)
    {
        screen.SlotButtons[slot].GrabFocus();
        await Send(host, new InputEventJoypadButton { Device = 0, ButtonIndex = JoyButton.A, Pressed = true });
        screen.EquipButton.GrabFocus();
        await Send(host, new InputEventJoypadButton { Device = 0, ButtonIndex = JoyButton.A, Pressed = true });
        await InventoryScreenCheck.StatsSettle(host);
        return stats.Rounded(StatId.Damage);
    }

    private static string? Variation(Control owner) => ItemGradeFrame.Of(owner)?.ThemeTypeVariation.ToString();

    private static string Translate(string key) => TranslationServer.Translate(key).ToString();

    private static string Fill(string key, int value) =>
        TextTemplate.Fill(Translate(key), new Dictionary<string, string> { ["value"] = value.ToString(CultureInfo.InvariantCulture) });

    private static async Task Send(Node host, InputEventJoypadButton pressed)
    {
        Input.ParseInputEvent(pressed);
        await Frames(host, 1);
        Input.ParseInputEvent(new InputEventJoypadButton { Device = pressed.Device, ButtonIndex = pressed.ButtonIndex, Pressed = false });
        await Frames(host, 1);
    }

    private static async Task Frames(Node host, int count)
    {
        for (var i = 0; i < count; i++)
        {
            await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
        }
    }
}
