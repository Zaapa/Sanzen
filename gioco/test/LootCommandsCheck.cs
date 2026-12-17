using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Rules.Inventory;
using Sanzen.Gameplay;
using Sanzen.UI;

namespace Sanzen.Tests;

/// <summary>
/// Livello 2 di SNZ-262, dentro la prova della schermata dell'inventario, con lo scambio e le casse finte (la prova risponde al posto
/// dell'ospite). Dal pannello di un corpo Maiusc + clic su una pila la chiede subito (senza prenderla in mano), e così Y col controller
/// sulla cella col focus; la risposta «non entra» si legge «Lo zaino è pieno». Dalla cassa aperta lo stesso, e lì Maiusc + clic (o Y) su una pila dello zaino la mette nella cassa
/// invece di indossarla.
/// </summary>
public static class LootCommandsCheck
{
    private const string ChestKey = "campo_campione/Breakable/19/1/19";

    public static async Task<List<string>> Run(Node host, InventoryScreen screen, CarriedItems carried, ItemDef potion, ItemDef weapon, ContentDb content)
    {
        var failures = new List<string>();
        failures.AddRange(await FromACorpse(host, screen, carried, potion, weapon));
        failures.AddRange(await FromAndIntoAChest(host, screen, carried, potion, weapon, content));
        return failures;
    }

    private static async Task<List<string>> FromACorpse(Node host, InventoryScreen screen, CarriedItems carried, ItemDef potion, ItemDef weapon)
    {
        var failures = new List<string>();
        var exchange = new FakeExchange();
        var realExchange = screen.Exchange;
        screen.Exchange = exchange;
        exchange.Corpses.Add(new CorpseInReach(51, "Ettore", [new ItemPile(Guid.NewGuid(), potion.Id, 2), new ItemPile(Guid.NewGuid(), weapon.Id, 1)], Key: Guid.NewGuid()));
        screen.OpenCorpse(51);
        await Frames(host, 2);
        var loot = screen.Loot;
        if (!loot.Visible || loot.Shown?.SlotOf(0) is not { } potionCell || loot.Shown.SlotOf(1) is not { } bladeCell)
        {
            screen.Exchange = realExchange;
            return [$"comandi del bottino: il corpo aperto non mostra le sue due pile ({loot.Visible})"];
        }

        // Maiusc + clic sull'arma del corpo: chiesta subito, e non presa in mano.
        await ShiftClick(host, loot.Grid, bladeCell);
        var heldAfterClick = loot.Grid.Held;
        loot.Grid.Cells[potionCell].GrabFocus();
        await Send(host, JoyButton.Y);
        if (!exchange.Taken.SequenceEqual([(51, (int?)1), (51, (int?)0)]) || heldAfterClick is not null)
        {
            failures.Add($"comandi del bottino: dal corpo Maiusc + clic o Y non chiedono la pila ({string.Join(", ", exchange.Taken)}, presa in mano {heldAfterClick})");
        }

        exchange.Answer(InventoryErrorCodes.InventoryFull);
        if (screen.MessageLabel.Text != "Lo zaino è pieno")
        {
            failures.Add($"comandi del bottino: se non entra si legge «{screen.MessageLabel.Text}», atteso «Lo zaino è pieno»");
        }

        exchange.Corpses.Clear();
        await Frames(host, 1);
        screen.Exchange = realExchange;
        return failures;
    }

    private static async Task<List<string>> FromAndIntoAChest(Node host, InventoryScreen screen, CarriedItems carried, ItemDef potion, ItemDef weapon, ContentDb content)
    {
        var failures = new List<string>();
        var chests = new FakeChests();
        var realChests = screen.ChestExchange;
        screen.ChestExchange = chests;
        chests.InReach.Add(ChestKey);
        screen.OpenChest(ChestKey);
        var items = new CharacterInventory(6, 4, id => content.Items.Get(id).Size);
        var bladeCell = items.SlotAt(3, 1);
        items.Set(bladeCell, new ItemPile(Guid.NewGuid(), weapon.Id, 1));
        items.Set(items.SlotAt(0, 0), new ItemPile(Guid.NewGuid(), potion.Id, 2));
        chests.Tell(ChestKey, items);
        await Frames(host, 2);
        var loot = screen.Loot;
        if (!loot.Visible || screen.OpenedChest != ChestKey)
        {
            screen.ChestExchange = realChests;
            return [$"comandi del bottino: la cassa aperta non si vede ({loot.Visible}, {screen.OpenedChest})"];
        }

        // Dalla cassa: Maiusc + clic sull'arma, poi Y sulla pozione.
        await ShiftClick(host, loot.Grid, bladeCell);
        loot.Grid.Cells[0].GrabFocus();
        await Send(host, JoyButton.Y);
        if (!chests.Taken.SequenceEqual([(ChestKey, (int?)bladeCell), (ChestKey, (int?)0)]) || loot.Grid.Held is not null)
        {
            failures.Add($"comandi del bottino: dalla cassa Maiusc + clic o Y non chiedono la pila del suo posto ({string.Join(", ", chests.Taken)})");
        }

        // Nella cassa: Maiusc + clic, poi Y, su una pila dello zaino la mettono dentro, e niente si indossa.
        var worn = carried.Equipment.Worn.ToList();
        var placed = carried.Inventory.Placed.First();
        var slot = carried.Inventory.SlotAt(placed.X, placed.Y);
        await ShiftClick(host, screen.Grid, slot);
        var heldAfterClick = screen.Grid.Held;
        screen.Grid.Cells[slot].GrabFocus();
        await Send(host, JoyButton.Y);
        if (!chests.Put.SequenceEqual([(ChestKey, slot), (ChestKey, slot)]) || heldAfterClick is not null || !carried.Equipment.Worn.SequenceEqual(worn))
        {
            failures.Add($"comandi del bottino: con la cassa aperta Maiusc + clic o Y su una pila dello zaino non la mettono nella cassa ({string.Join(", ", chests.Put)}, presa in mano {heldAfterClick}, «{screen.MessageLabel.Text}»)");
        }

        chests.InReach.Clear();
        await Frames(host, 1);
        screen.ChestExchange = realChests;
        return failures;
    }

    /// <summary>Maiusc + clic sinistro al centro della cella <paramref name="cell"/> di <paramref name="grid"/>, premuto e lasciato.</summary>
    private static async Task ShiftClick(Node host, InventoryGrid grid, int cell)
    {
        var at = grid.GetGlobalTransform().AffineInverse() * grid.Cells[cell].GetGlobalRect().GetCenter();
        grid._GuiInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = true, ShiftPressed = true, Position = at });
        grid._GuiInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = false, ShiftPressed = true, Position = at });
        await Frames(host, 1);
    }

    private static async Task Send(Node host, JoyButton button)
    {
        Input.ParseInputEvent(new InputEventJoypadButton { Device = 0, ButtonIndex = button, Pressed = true });
        await Frames(host, 1);
        Input.ParseInputEvent(new InputEventJoypadButton { Device = 0, ButtonIndex = button, Pressed = false });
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
