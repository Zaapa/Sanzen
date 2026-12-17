using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Rules.Inventory;
using Sanzen.Gameplay;
using Sanzen.UI;

namespace Sanzen.Tests;

/// <summary>
/// Livello 2 di SNZ-251, dentro la prova della schermata dell'inventario (stessa partita, da soli: decide questo PC con le regole
/// dell'ospite), coi comandi comodi. Il suggerimento: col mouse fermo su una pila i dettagli compaiono dopo il tempo del tema
/// (<c>InventoryGrid/tip_delay_ms</c>), non prima, e muovendosi spariscono. Maiusc + clic sull'armatura nella griglia la indossa nel
/// busto; un clic da solo sullo slot del busto non la toglie, Maiusc + clic sì. Col controller, Y sulla pila la indossa e Y sullo slot
/// la toglie. Trascinata fuori dal pannello, la pila segue il cursore (la sua icona sta sotto il puntatore) e lasciata lì va a terra.
/// Dalla SNZ-262, col controller Y sulla pila a terra la riporta nello zaino.
/// </summary>
public static class InventoryCommandsCheck
{
    public static async Task<List<string>> Run(Node host, InventoryScreen screen, CarriedItems carried, IItemExchange exchange, ItemDef armor)
    {
        var failures = new List<string>();
        var inventory = carried.Inventory;
        var grid = screen.Grid;
        grid.Release();
        if (carried.Equipment[EquipmentSlot.Chest] is not null)
        {
            screen.ChestButton.EmitSignal(BaseButton.SignalName.Pressed);
            await Frames(host, 1);
        }

        if (inventory.Placed.FirstOrDefault(placed => placed.Pile.ItemId == armor.Id) is not { } start || inventory.Placed.FirstOrDefault(placed => placed.Pile.ItemId != armor.Id) is not { } other)
        {
            return [$"comandi dell'inventario: manca l'armatura nella griglia, o un'altra pila ({Layout(inventory)})"];
        }

        var cell = grid.Cells[0].Size.X;
        var armorAt = new Vector2((start.X + 0.5f) * cell, (start.Y + 0.5f) * cell);

        // Il suggerimento: fermo sull'altra pila, compare dopo il tempo del tema; muovendosi sparisce, e fermo torna.
        var otherCenter = grid.GetGlobalTransform() * new Vector2((other.X + 0.5f) * cell, (other.Y + 0.5f) * cell);
        var delay = grid.GetThemeConstant("tip_delay_ms", "InventoryGrid") / 1000.0;
        if (delay is < 0.2 or > 1.0)
        {
            failures.Add($"comandi dell'inventario: il tempo del suggerimento nel tema è {delay} s, atteso circa 0,4 s");
        }

        Move(host, otherCenter);
        await Frames(host, 2);
        var early = screen.Tip.Visible;
        await Wait(host, delay * 1.5);
        var rested = screen.Tip.Visible && screen.Details.Item?.Id == other.Pile.ItemId;
        Move(host, otherCenter + new Vector2(3f, 2f));
        await Frames(host, 2);
        var moved = screen.Tip.Visible;
        await Wait(host, delay * 1.5);
        if (early || !rested || moved || !screen.Tip.Visible)
        {
            failures.Add($"comandi dell'inventario: il suggerimento non aspetta il mouse fermo o non sparisce muovendosi (subito {early}, fermo {rested}, mosso {moved}, di nuovo fermo {screen.Tip.Visible}; «{screen.Details.Item?.Id.Value}»)");
        }

        // Maiusc + clic sull'armatura nella griglia: la indossa nel busto.
        grid._GuiInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = true, ShiftPressed = true, Position = armorAt });
        grid._GuiInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = false, ShiftPressed = true, Position = armorAt });
        await Frames(host, 1);
        if (carried.Equipment[EquipmentSlot.Chest]?.ItemId != armor.Id || inventory.Placed.Any(placed => placed.Pile.ItemId == armor.Id) || grid.Held is not null)
        {
            failures.Add($"comandi dell'inventario: Maiusc + clic non indossa l'armatura ({carried.Equipment[EquipmentSlot.Chest]?.ItemId.Value}, «{screen.MessageLabel.Text}», {Layout(inventory)})");
        }

        // Sullo slot del busto: un clic da solo non la toglie, Maiusc + clic sì.
        var chest = screen.ChestButton.GetGlobalRect().GetCenter();
        await Click(host, chest, shift: false);
        var stillWorn = carried.Equipment[EquipmentSlot.Chest]?.ItemId == armor.Id;
        await Click(host, chest, shift: true);
        if (!stillWorn || carried.Equipment[EquipmentSlot.Chest] is not null || !inventory.Placed.Any(placed => placed.Pile.ItemId == armor.Id))
        {
            failures.Add($"comandi dell'inventario: sullo slot del busto un clic da solo la toglie ({!stillWorn}) o Maiusc + clic non la toglie ({carried.Equipment[EquipmentSlot.Chest]?.ItemId.Value}, «{screen.MessageLabel.Text}»)");
        }

        // Col controller: Y sulla pila la indossa, Y sullo slot la toglie.
        if (inventory.Placed.FirstOrDefault(placed => placed.Pile.ItemId == armor.Id) is { } back)
        {
            grid.Cells[inventory.SlotAt(back.X, back.Y)].GrabFocus();
            await Send(host, JoyButton.Y);
            var wornByY = carried.Equipment[EquipmentSlot.Chest]?.ItemId == armor.Id;
            screen.ChestButton.GrabFocus();
            await Send(host, JoyButton.Y);
            if (!wornByY || carried.Equipment[EquipmentSlot.Chest] is not null || !inventory.Placed.Any(placed => placed.Pile.ItemId == armor.Id))
            {
                failures.Add($"comandi dell'inventario: col controller Y non indossa ({wornByY}) o non toglie l'armatura ({carried.Equipment[EquipmentSlot.Chest]?.ItemId.Value}, «{screen.MessageLabel.Text}»)");
            }
        }

        // Trascinata fuori dal pannello: l'icona segue il cursore, e lasciata lì la pila va a terra.
        if (inventory.Placed.FirstOrDefault(placed => placed.Pile.ItemId == armor.Id) is not { } dragged)
        {
            failures.Add($"comandi dell'inventario: l'armatura non è nella griglia per trascinarla fuori ({Layout(inventory)})");
            return failures;
        }

        var from = new Vector2((dragged.X + 0.5f) * cell, (dragged.Y + 0.5f) * cell);
        var screenSize = screen.GetViewportRect().Size;
        var outside = new Vector2(screen.Panel.GetGlobalRect().Position.X / 2f, screenSize.Y - 24f);
        var outsideLocal = grid.GetGlobalTransform().AffineInverse() * outside;
        grid._GuiInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = true, Position = from });
        grid._GuiInput(new InputEventMouseMotion { Position = outsideLocal });
        var follows = grid.DragIcon.Visible && grid.DragIcon.GetGlobalRect().HasPoint(outside);
        var tipWhileDragging = screen.Tip.Visible;
        grid._GuiInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = false, Position = outsideLocal });
        await Frames(host, 2);
        var onGround = exchange.GroundInReach().Any(ground => ground.Pile.ItemId == armor.Id);
        if (!follows || tipWhileDragging || grid.DragIcon.Visible)
        {
            failures.Add($"comandi dell'inventario: trascinata fuori l'icona non segue il cursore o il suggerimento resta (segue {follows}, icona {grid.DragIcon.Visible} {grid.DragIcon.GetGlobalRect()}, cursore {outside}, suggerimento {tipWhileDragging})");
        }

        if (inventory.Placed.Any(placed => placed.Pile.ItemId == armor.Id) || !onGround)
        {
            failures.Add($"comandi dell'inventario: lasciata fuori dal pannello l'armatura non va a terra ({Layout(inventory)}, a terra {onGround}, «{screen.MessageLabel.Text}»)");
        }

        // SNZ-262: col controller Y sulla pila a terra la porta subito nello zaino, come Maiusc + clic (o un clic) col mouse.
        var armorOnGround = exchange.GroundInReach().ToList().FindIndex(ground => ground.Pile.ItemId == armor.Id);
        if (armorOnGround >= 0 && armorOnGround < screen.GroundButtons.Count)
        {
            var groundButton = screen.GroundButtons[armorOnGround];
            groundButton.GrabFocus();
            await Send(host, JoyButton.Y);
            await Frames(host, 1);
            if (!inventory.Placed.Any(placed => placed.Pile.ItemId == armor.Id) || exchange.GroundInReach().Any(ground => ground.Pile.ItemId == armor.Id))
            {
                failures.Add($"comandi dell'inventario: col controller Y sulla pila a terra non la porta nello zaino ({Layout(inventory)}, «{screen.MessageLabel.Text}»)");
            }
        }

        return failures;
    }

    // Nelle coordinate della vista, come le usano i controlli: senza finestra il motore non sa dov'è il puntatore sullo schermo.
    private static void Move(Node host, Vector2 global) =>
        host.GetViewport().PushInput(new InputEventMouseMotion { Position = global, GlobalPosition = global }, true);

    /// <summary>Un clic vero del mouse nel punto <paramref name="global"/>, premuto e lasciato, con o senza Maiusc.</summary>
    private static async Task Click(Node host, Vector2 global, bool shift)
    {
        Move(host, global);
        await Frames(host, 1);
        foreach (var pressed in new[] { true, false })
        {
            host.GetViewport().PushInput(new InputEventMouseButton
            {
                ButtonIndex = MouseButton.Left,
                Pressed = pressed,
                ShiftPressed = shift,
                Position = global,
                GlobalPosition = global,
                ButtonMask = pressed ? MouseButtonMask.Left : 0,
            }, true);
            await Frames(host, 1);
        }
    }

    private static async Task Send(Node host, JoyButton button)
    {
        Input.ParseInputEvent(new InputEventJoypadButton { Device = 0, ButtonIndex = button, Pressed = true });
        await Frames(host, 1);
        Input.ParseInputEvent(new InputEventJoypadButton { Device = 0, ButtonIndex = button, Pressed = false });
        await Frames(host, 1);
    }

    private static async Task Wait(Node host, double seconds) =>
        await host.ToSignal(host.GetTree().CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);

    private static string Layout(CharacterInventory inventory) =>
        string.Join(",", inventory.Placed.Select(placed => $"{placed.X}/{placed.Y}:{placed.Pile.ItemId.Value}×{placed.Pile.Quantity}"));

    private static async Task Frames(Node host, int count)
    {
        for (var i = 0; i < count; i++)
        {
            await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
        }
    }
}
