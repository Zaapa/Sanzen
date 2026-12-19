using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Godot;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Definitions.Effects;
using Sanzen.Core.Data.Localization;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Rules.Combat;
using Sanzen.Core.Rules.Inventory;
using Sanzen.Gameplay;
using Sanzen.UI;

namespace Sanzen.Tests;

/// <summary>
/// Livello 2 di SNZ-282, dentro la prova della schermata dell'inventario (da soli: decide questo PC con le regole dell'ospite). Una pozione
/// che cura, Comune e Fine, e una pozione con un effetto a tempo, Capolavoro: i dettagli della Fine dicono il grado nel nome e la cura del
/// grado, quelli del Capolavoro l'effetto con la forza e la durata del grado; ferito, il rombo delle scorciatoie beve la Fine, la più
/// forte, e la Comune resta. I numeri li danno <c>inventory.grades</c> e i dati delle pozioni. Dalla SNZ-383 la pozione si beve in un tempo e cura
/// un po' per volta: la vita si guarda passati il bere e la cura.
/// </summary>
public static class PotionGradeCheck
{
    public static async Task<List<string>> Run(Node host, InventoryScreen screen, CarriedItems carried, ContentDb content, PlayerCombat combat)
    {
        var failures = new List<string>();
        var grades = content.Parameters.Inventory.Grades;
        var healer = content.Items.All.FirstOrDefault(item => item.Kind == ItemKind.Potion && item.Heal > 0);
        var tonic = content.Items.All.FirstOrDefault(item => item.Kind == ItemKind.Potion && item.Effects.OfType<ModifierEffectDef>().Any(effect => effect.Value > 0));
        if (healer is null || tonic is null || combat.Combatant is not { } drinker || combat.Quick is not { } quick)
        {
            failures.Add("gradi delle pozioni: i dati non hanno una pozione che cura e una con un modificatore a tempo, o il personaggio non combatte");
            return failures;
        }

        var inventory = carried.Inventory;
        foreach (var placed in inventory.Placed.ToList())
        {
            inventory.Set(inventory.SlotAt(placed.X, placed.Y), null);
        }

        inventory.Set(0, new ItemPile(Guid.NewGuid(), healer.Id, 1));
        var fine = Enumerable.Range(1, inventory.Slots.Count - 1).First(slot => inventory.Fits(slot, healer.Id));
        inventory.Set(fine, new ItemPile(Guid.NewGuid(), healer.Id, 1, ItemGrade.Fine));
        var masterwork = Enumerable.Range(fine + 1, inventory.Slots.Count - fine - 1).First(slot => inventory.Fits(slot, tonic.Id));
        inventory.Set(masterwork, new ItemPile(Guid.NewGuid(), tonic.Id, 1, ItemGrade.Masterwork));
        screen.Toggle();
        screen.Toggle();
        await Frames(host, 1);

        // I dettagli della Fine: il nome col grado, la cura del grado.
        screen.Grid.Cells[fine].GrabFocus();
        await Frames(host, 1);
        var name = Translate(ContentTextKeys.NameKey(ContentTextKeys.ItemType, healer.Id.Value)) + " · Fine";
        var heal = Fill("inventory.value.heal", ("value", grades.PotionHeal(healer.Heal, ItemGrade.Fine).ToString(CultureInfo.InvariantCulture)));
        if (grades.PotionHeal(healer.Heal, ItemGrade.Fine) <= healer.Heal || screen.Details.NameLabel.Text != name
            || !screen.Details.ValuesLabel.Text.Split('\n').Contains(heal))
        {
            failures.Add($"gradi delle pozioni: i dettagli della Fine sono «{screen.Details.NameLabel.Text}» · «{screen.Details.ValuesLabel.Text.Replace('\n', '/')}», attesi «{name}» e «{heal}»");
        }

        // I dettagli del Capolavoro: l'effetto a tempo con la forza e la durata del grado.
        screen.Grid.Cells[masterwork].GrabFocus();
        await Frames(host, 1);
        var plain = tonic.Effects.OfType<ModifierEffectDef>().First(effect => effect.Value > 0);
        var strong = (ModifierEffectDef)grades.PotionEffect(plain, ItemGrade.Masterwork);
        var effect = Effect(strong);
        if (strong.Value <= plain.Value || strong.DurationSeconds <= plain.DurationSeconds || !screen.Details.ValuesLabel.Text.Split('\n').Contains(effect)
            || screen.Details.ValuesLabel.Text.Contains(Effect(plain), StringComparison.Ordinal) || screen.Details.ValuesLabel.Text.Contains("inventory.", StringComparison.Ordinal))
        {
            failures.Add($"gradi delle pozioni: i dettagli del Capolavoro dicono «{screen.Details.ValuesLabel.Text.Replace('\n', '/')}», atteso «{effect}» (Comune «{Effect(plain)}»)");
        }

        // Ferito, il posto del rombo della pozione che cura beve la Fine.
        var slot = Enum.GetValues<QuickSlot>().Cast<QuickSlot?>().FirstOrDefault(candidate => quick.ItemAt(candidate!.Value) == healer.Id);
        drinker.Health.Lose(drinker.Health.Current - 1);
        var drunk = slot is { } chosen ? combat.UseQuick(chosen) : null;
        await Frames(host, 1);

        // SNZ-383: la pozione si beve in un tempo e la cura arriva poi un po' per volta: passano il bere e la cura, e nient'altro.
        var timing = content.Parameters.Combat;
        drinker.Statuses.Tick(timing.DrinkSeconds + timing.PotionHealSeconds);
        drinker.Mending.Tick(timing.DrinkSeconds + timing.PotionHealSeconds, drinker);
        await Frames(host, 1);
        var expected = Math.Min(drinker.Health.Max, 1 + grades.PotionHeal(healer.Heal, ItemGrade.Fine));
        var left = inventory.Slots.OfType<ItemPile>().Where(pile => pile.ItemId == healer.Id).Select(pile => $"{ItemGrades.Name(pile.Grade)}×{pile.Quantity}").ToList();
        if (drunk is not { IsSuccess: true } || drinker.Health.Current != expected || left.Count != 1 || left[0] != "common×1" || inventory.Slots[fine] is not null)
        {
            failures.Add($"gradi delle pozioni: dal rombo (posto {slot}) la vita è {drinker.Health.Current}, attesa {expected}; restano {string.Join(", ", left)}, atteso solo common×1");
        }

        return failures;
    }

    // Il testo atteso di un modificatore, dalla sua chiave: «Danno +7 per 120 s».
    private static string Effect(ModifierEffectDef modifier) => Fill(
        $"inventory.effect.{JsonNamingPolicy.SnakeCaseLower.ConvertName(modifier.Stat.ToString())}.{modifier.Kind.ToString().ToLowerInvariant()}",
        ("value", (modifier.Kind == ModifierKind.Multiply ? modifier.Value * 100 : modifier.Value).ToString("+0.##;-0.##;0", CultureInfo.InvariantCulture)),
        ("seconds", modifier.DurationSeconds.ToString("0.##", CultureInfo.InvariantCulture)));

    private static string Translate(string key) => TranslationServer.Translate(key).ToString();

    private static string Fill(string key, params (string Name, string Value)[] values) =>
        TextTemplate.Fill(Translate(key), values.ToDictionary(value => value.Name, value => value.Value));

    private static async Task Frames(Node host, int count)
    {
        for (var i = 0; i < count; i++)
        {
            await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
        }
    }
}
