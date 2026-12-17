using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Localization;
using Sanzen.Core.Rules.Inventory;
using Sanzen.Core.Rules.Stats;
using Sanzen.Core.Save;
using Sanzen.Gameplay;
using Sanzen.UI;
using Sanzen.World;

namespace Sanzen.Tests;

/// <summary>
/// Livello 2 di T-015, dalla scena principale coi dati veri e la cartella di prova (<c>--saves-dir</c>): una
/// partita col personaggio di questo PC, «Continua», e nella scena di prova l'inventario che si apre e si
/// chiude col tasto e col controller, i posti del parametro, il comando di prova (build di debug), «Non adatta
/// alla tua classe», indossare arma e armatura, lasciare a terra, «Lo zaino è pieno» raccogliendo, i testi in
/// due lingue; poi il salvataggio a ogni cambio e il ricaricamento della partita con lo stesso inventario.
/// Le armi si scelgono dai registri, coi tags della classe: nessun ID scritto qui.
/// </summary>
public static class InventoryCheck
{
    private const string CampaignName = "Prova T-015";

    public static async Task<List<string>> Run(Node host, PackedScene mainScene)
    {
        var failures = new List<string>();
        var probe = await Start(host, mainScene);
        var content = probe.Simulation!.Content;
        var memberId = probe.Session.MemberId;
        Stop(host, probe);

        var characterClass = content.Classes.All.FirstOrDefault(definition => definition.Tags.Count > 0);
        var fitting = content.Items.All.FirstOrDefault(item => item.Kind == ItemKind.Weapon && item.ClassTags.Any(characterClass!.Tags.Contains));
        var unfit = content.Items.All.FirstOrDefault(item => item.Kind == ItemKind.Weapon && item.ClassTags.Count > 0 && !item.ClassTags.Any(characterClass!.Tags.Contains));
        var armor = content.Items.All.FirstOrDefault(item => item.Kind == ItemKind.Armor && item.ClassTags.Count == 0);
        if (characterClass is null || fitting is null || unfit is null || armor is null)
        {
            failures.Add("inventario: i dati non hanno una classe coi tags, un'arma adatta, una non adatta e un'armatura per tutti");
            return failures;
        }

        var store = new CampaignStore(SaveLocation.OpenStorage(), content);
        var campaignId = Guid.NewGuid();
        var characterId = Guid.NewGuid();
        var campaign = CharacterCreation.Add(
            store.Create(campaignId, CampaignName, "test", DateTimeOffset.Now).Value,
            content,
            new NewCharacter(characterId, new CampaignMember(memberId, "Prova"), "Prova", content.Races.All[0].Id, characterClass.Id, content.Jobs.All[0].Id, new CharacterLocation("test_play", 0f, 0f, 0f))).Value;
        store.Save(campaign, DateTimeOffset.Now);

        var main = await Start(host, mainScene);
        Localization.SetLanguage("it", persist: false);
        main.ContinueCampaign(campaignId);
        await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
        if (main.Inventory is not { Carried: { } carried } screen)
        {
            failures.Add("inventario: con «Continua» la scena di prova non ha l'inventario del personaggio");
            Stop(host, main);
            return failures;
        }

        failures.AddRange(await OpensAndClosesWithKeyAndController(host, screen));
        var cells = content.Parameters.Inventory.Width * content.Parameters.Inventory.Height;
        if (screen.SlotButtons.Count != cells)
        {
            failures.Add($"inventario: {screen.SlotButtons.Count} celle a schermo, la griglia inventory.width × inventory.height ne ha {cells}");
        }

        screen.FillButton.EmitSignal(BaseButton.SignalName.Pressed);
        // SNZ-81: ogni pila ha il suo riquadro nella griglia, con l'icona e il numero quando sono più d'una.
        var tiles = screen.Grid.Tiles;
        if (!screen.FillButton.Visible || Enumerable.Range(0, cells).Any(cell => carried.Inventory.CoveredBy(cell) is null)
            || tiles.Count != carried.Inventory.Placed.Count
            || carried.Inventory.Placed.Any(placed => !tiles.TryGetValue(carried.Inventory.SlotAt(placed.X, placed.Y), out var tile) || tile.Icon.Texture is null
                || tile.Count.Text != (placed.Pile.Quantity > 1 ? placed.Pile.Quantity.ToString(System.Globalization.CultureInfo.InvariantCulture) : string.Empty)))
        {
            failures.Add($"inventario: il comando di prova non riempie la griglia coi riquadri delle pile ({tiles.Count} riquadri, {carried.Inventory.Placed.Count} pile)");
        }

        if (carried.Inventory.Slots.OfType<ItemPile>().Any(pile => pile.Quantity > content.Items.Get(pile.ItemId).MaxStack))
        {
            failures.Add("inventario: una pila supera il maxStack del suo oggetto");
        }

        failures.AddRange(WearingFollowsTheClassTags(screen, carried, fitting, unfit, armor));
        failures.AddRange(await WornItemsCountInTheStats(host, main, screen, fitting, armor));
        failures.AddRange(DroppingAndPickingUpWhenFull(screen, carried));

        var reloaded = store.Load(campaignId);
        var expected = carried.WriteTo(campaign.Characters[0]);
        if (!reloaded.IsSuccess || reloaded.Value.Characters[0].Equipment != expected.Equipment
            || !reloaded.Value.Characters[0].Inventory.SequenceEqual(expected.Inventory))
        {
            failures.Add("inventario: il salvataggio dopo i cambi non ha l'inventario e l'equipaggiamento a schermo");
        }

        Stop(host, main);
        main = await Start(host, mainScene);
        main.ContinueCampaign(campaignId);
        await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
        if (main.Inventory?.Carried is not { } again
            || again.WriteTo(expected).Equipment != expected.Equipment
            || !again.WriteTo(expected).Inventory.SequenceEqual(expected.Inventory))
        {
            failures.Add("inventario: ricaricando la partita inventario o equipaggiamento sono diversi");
        }

        Stop(host, main);
        return failures;
    }

    private static async Task<List<string>> OpensAndClosesWithKeyAndController(Node host, InventoryScreen screen)
    {
        var failures = new List<string>();
        if (screen.Visible)
        {
            failures.Add("inventario: è aperto prima del comando");
        }

        var key = new InputEventKey { PhysicalKeycode = Key.I, Pressed = true };
        var back = new InputEventJoypadButton { ButtonIndex = JoyButton.Back, Pressed = true };
        var steps = new (string Name, InputEvent Event, bool Open)[]
        {
            ("tasto I", key, true),
            ("Back del controller", back, false),
            ("Back del controller", back, true),
            ("Indietro", new InputEventAction { Action = "ui_cancel", Pressed = true }, false),
        };
        foreach (var (name, inputEvent, open) in steps)
        {
            screen.GetViewport().PushInput(inputEvent);
            await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
            if (screen.Visible != open)
            {
                failures.Add($"inventario: con {name} è {(screen.Visible ? "aperto" : "chiuso")}, atteso {(open ? "aperto" : "chiuso")}");
            }
            else if (open && screen.GetViewport().GuiGetFocusOwner() != screen.SlotButtons.FirstOrDefault())
            {
                failures.Add($"inventario: aperto con {name}, il focus non è sul primo posto (serve al controller)");
            }
        }

        return failures;
    }

    private static IEnumerable<string> WearingFollowsTheClassTags(InventoryScreen screen, CarriedItems carried, ItemDef fitting, ItemDef unfit, ItemDef armor)
    {
        Select(screen, carried, unfit);
        screen.EquipButton.EmitSignal(BaseButton.SignalName.Pressed);
        if (screen.MessageLabel.Text != "Non adatta alla tua classe" || carried.Equipment.Weapon is not null)
        {
            yield return $"inventario: indossando {unfit.Id} il messaggio è «{screen.MessageLabel.Text}», atteso «Non adatta alla tua classe», e l'arma non si indossa";
        }

        Localization.SetLanguage("en", persist: false);
        if (screen.MessageLabel.Text != "Not suited to your class")
        {
            yield return $"inventario: in inglese il messaggio è «{screen.MessageLabel.Text}», atteso «Not suited to your class»";
        }

        Localization.SetLanguage("it", persist: false);
        Select(screen, carried, fitting);
        screen.EquipButton.EmitSignal(BaseButton.SignalName.Pressed);
        Select(screen, carried, armor);
        screen.EquipButton.EmitSignal(BaseButton.SignalName.Pressed);
        var name = TranslationServer.Translate(ContentTextKeys.NameKey(ContentTextKeys.ItemType, fitting.Id.Value)).ToString();
        if (carried.Equipment.Weapon?.ItemId != fitting.Id || carried.Equipment[armor.Slot!.Value]?.ItemId != armor.Id
            || !screen.Figure.WornText(EquipmentSlot.Weapon).Contains(name, StringComparison.Ordinal) || screen.WeaponButton.Icon != ItemIcon.Of(fitting.Id)
            || screen.Figure.SlotButton(armor.Slot!.Value).Icon != ItemIcon.Of(armor.Id)
            || screen.MessageLabel.Text.Length != 0)
        {
            yield return $"inventario: arma e armatura non si indossano o non si vedono: «{screen.Figure.WornText(EquipmentSlot.Weapon)}» · «{screen.Figure.WornText(armor.Slot!.Value)}» · «{screen.MessageLabel.Text}»";
        }
    }

    /// <summary>Arma e armatura indossate contano nelle statistiche del combattente (T-018), e la schermata mostra quelle.</summary>
    private static async Task<List<string>> WornItemsCountInTheStats(Node host, Main main, InventoryScreen screen, ItemDef weapon, ItemDef armor)
    {
        var failures = new List<string>();
        var stats = ((TestPlay)main.World.GetChild(0)).PlayerCombat.Combatant!.Stats;
        screen.Toggle();
        await InventoryScreenCheck.StatsSettle(host);
        var worn = stats.Modifiers.Where(modifier => modifier.Source == ModifierSources.Equipment).ToList();
        if (!worn.Any(modifier => modifier.Stat == StatId.Damage && modifier.Value == weapon.Damage)
            || !worn.Any(modifier => modifier.Stat == StatId.DamageReduction && modifier.Value == armor.DamageReduction))
        {
            failures.Add($"inventario: indossate {weapon.Id} e {armor.Id}, il combattente ha danno {stats.Rounded(StatId.Damage)} e riduzione {stats.Rounded(StatId.DamageReduction)}");
        }

        failures.AddRange(InventoryScreenCheck.ShownStatsAreTheCombatants(screen, stats, "con arma e armatura indossate"));
        screen.Toggle();
        return failures;
    }

    private static IEnumerable<string> DroppingAndPickingUpWhenFull(InventoryScreen screen, CarriedItems carried)
    {
        screen.SlotButtons[0].EmitSignal(BaseButton.SignalName.Pressed);
        screen.DropButton.EmitSignal(BaseButton.SignalName.Pressed);
        if (screen.GroundButtons.Count != 1 || carried.Inventory.Slots[0] is not null)
        {
            yield return $"inventario: «Lascia a terra» non porta la pila a terra ({screen.GroundButtons.Count} pile a terra)";
            yield break;
        }

        // Col controller: il focus su una pila a terra e Conferma (A). Refresh ricrea i pulsanti a terra, e
        // il focus deve restare su un controllo della schermata, se no col controller non si naviga più.
        if (!screen.Visible)
        {
            screen.Toggle();
        }

        screen.FillButton.EmitSignal(BaseButton.SignalName.Pressed);
        screen.GroundButtons[0].GrabFocus();
        Press(screen, "ui_accept");
        if (screen.MessageLabel.Text != "Lo zaino è pieno" || screen.GroundButtons.Count != 1)
        {
            yield return $"inventario: raccogliendo con l'inventario pieno il messaggio è «{screen.MessageLabel.Text}», atteso «Lo zaino è pieno», e l'oggetto resta a terra";
        }

        if (Focus(screen) != screen.GroundButtons.FirstOrDefault())
        {
            yield return $"inventario: dopo una raccolta rifiutata il focus è su «{Focus(screen)?.Name}», atteso il pulsante a terra";
        }

        Localization.SetLanguage("en", persist: false);
        if (screen.MessageLabel.Text != "Your backpack is full")
        {
            yield return $"inventario: in inglese il messaggio è «{screen.MessageLabel.Text}», atteso «Your backpack is full»";
        }

        Localization.SetLanguage("it", persist: false);

        // Un posto libero: la prima pila a terra entra tutta, il suo pulsante sparisce e il focus va sul seguente.
        screen.SlotButtons[0].EmitSignal(BaseButton.SignalName.Pressed);
        screen.DropButton.EmitSignal(BaseButton.SignalName.Pressed);
        screen.GroundButtons[0].GrabFocus();
        Press(screen, "ui_accept");
        if (screen.GroundButtons.Count != 1 || carried.Inventory.Slots[0] is null || screen.MessageLabel.Text.Length != 0)
        {
            yield return $"inventario: con un posto libero la pila a terra non entra ({screen.GroundButtons.Count} pile a terra, «{screen.MessageLabel.Text}»)";
        }

        if (Focus(screen) != screen.GroundButtons.FirstOrDefault())
        {
            yield return $"inventario: dopo una raccolta col controller il focus è su «{Focus(screen)?.Name}», atteso il pulsante a terra seguente";
        }

        Press(screen, "ui_down");
        if (Focus(screen) is null)
        {
            yield return "inventario: dopo una raccolta la schermata non si naviga più col controller";
        }
    }

    private static Control? Focus(Control screen) => screen.GetViewport().GuiGetFocusOwner();

    private static void Press(Control screen, string action)
    {
        var viewport = screen.GetViewport();
        viewport.PushInput(new InputEventAction { Action = action, Pressed = true });
        viewport.PushInput(new InputEventAction { Action = action, Pressed = false });
    }

    private static void Select(InventoryScreen screen, CarriedItems carried, ItemDef item)
    {
        var slot = carried.Inventory.Slots.ToList().FindIndex(pile => pile?.ItemId == item.Id);
        if (slot >= 0)
        {
            screen.SlotButtons[slot].EmitSignal(BaseButton.SignalName.Pressed);
        }
    }

    private static async Task<Main> Start(Node host, PackedScene mainScene)
    {
        var main = mainScene.Instantiate<Main>();
        host.AddChild(main);
        await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
        return main;
    }

    private static void Stop(Node host, Main main)
    {
        host.RemoveChild(main);
        main.Free();
    }
}
