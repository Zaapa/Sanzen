using System.Collections.Generic;
using System.Globalization;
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
/// Livello 2 di SNZ-81, dentro la prova della schermata dell'inventario (stessa partita, da soli: decide questo PC con le regole
/// dell'ospite). Col controller, con eventi veri: A prende una pila, la croce sposta il cursore di cella in cella e il riquadro di dove
/// andrebbe segue, verde se entra; A sopra una pila uguale la unisce fino al massimo e il resto resta dov'era; un'armatura 2×2 contro
/// il bordo è rossa, A dice «Lì non entra» e la tiene; B la rimette giù senza chiudere. Col mouse: si preme sull'armatura, si trascina
/// e la si lascia su celle libere, e si sposta; lasciata sullo slot dell'arma torna dov'era, su quello del busto si indossa.
/// </summary>
public static class InventoryGridCheck
{
    public static async Task<List<string>> Run(Node host, InventoryScreen screen, CarriedItems carried, ContentDb content, ItemDef armor)
    {
        var failures = new List<string>();
        var stackable = content.Items.All.FirstOrDefault(item => item.MaxStack > 4 && item.Width == 1 && item.Height == 1);
        if (stackable is null || armor.Width != 2 || armor.Height != 2)
        {
            return ["griglia dell'inventario: i dati non hanno un oggetto 1×1 che si impila e un'armatura 2×2"];
        }

        // L'inventario della prova: 5 + (massimo − 2) dello stesso oggetto nella prima riga, l'armatura in (4, 0).
        var inventory = carried.Inventory;
        foreach (var placed in inventory.Placed.ToList())
        {
            inventory.Set(inventory.SlotAt(placed.X, placed.Y), null);
        }

        var max = stackable.MaxStack;
        inventory.Set(0, new ItemPile(System.Guid.NewGuid(), stackable.Id, 5));
        inventory.Set(2, new ItemPile(System.Guid.NewGuid(), stackable.Id, max - 2));
        inventory.Set(4, new ItemPile(System.Guid.NewGuid(), armor.Id, 1));
        screen.Toggle();
        screen.Toggle();
        await Frames(host, 1);
        var grid = screen.Grid;

        // Col controller: A prende, la croce sposta il riquadro, A sulla pila uguale la unisce fino al massimo.
        grid.Cells[0].GrabFocus();
        await Send(host, Button(JoyButton.A));
        if (grid.Held != 0 || !grid.Aim.Visible || grid.Aim.ThemeTypeVariation != "DropFits" || grid.Tiles[0].Frame.ThemeTypeVariation != "ItemTileHeld")
        {
            failures.Add($"griglia dell'inventario: A non prende la pila ({grid.Held}, riquadro {grid.Aim.Visible} {grid.Aim.ThemeTypeVariation})");
        }

        await Send(host, Button(JoyButton.DpadRight));
        var free = grid.Aim.Position;
        await Send(host, Button(JoyButton.DpadRight));
        if (screen.GetViewport().GuiGetFocusOwner() != grid.Cells[2] || grid.Aim.ThemeTypeVariation != "DropFits" || grid.Aim.Position == free)
        {
            failures.Add($"griglia dell'inventario: la croce non porta il cursore di cella in cella col riquadro verde ({screen.GetViewport().GuiGetFocusOwner()?.Name}, {grid.Aim.ThemeTypeVariation})");
        }

        await Send(host, Button(JoyButton.A));
        if (inventory.Slots[2]?.Quantity != max || inventory.Slots[0]?.Quantity != 3 || grid.Held is not null || grid.Tiles[2].Count.Text != Number(max) || grid.Tiles[0].Count.Text != Number(3))
        {
            failures.Add($"griglia dell'inventario: posata sulla pila uguale non si unisce fino a {max} ({inventory.Slots[0]?.Quantity} e {inventory.Slots[2]?.Quantity}, «{screen.MessageLabel.Text}»)");
        }

        // L'armatura contro il bordo: rosso, «Lì non entra», resta presa; B la rimette giù e la schermata resta aperta.
        grid.Cells[4].GrabFocus();
        await Frames(host, 1);
        var whole = new Vector2(2 * grid.Cells[0].Size.X, 2 * grid.Cells[0].Size.Y);
        failures.AddRange(OnlyWholeMarks(grid, whole, "il cursore sull'armatura", grid.CursorFrame));
        await Send(host, Button(JoyButton.A));
        failures.AddRange(OnlyWholeMarks(grid, whole, "presa l'armatura", grid.Aim));
        for (var i = 0; i < 3; i++)
        {
            await Send(host, Button(JoyButton.DpadRight));
        }

        var before = Layout(inventory);
        await Send(host, Button(JoyButton.A));
        if (grid.Aim.ThemeTypeVariation != "DropBlocked" || grid.Held != 4 || Layout(inventory) != before
            || screen.MessageLabel.Text != TranslationServer.Translate("error." + InventoryErrorCodes.DoesNotFit).ToString())
        {
            failures.Add($"griglia dell'inventario: l'armatura oltre il bordo non è rossa o si posa ({grid.Aim.ThemeTypeVariation}, «{screen.MessageLabel.Text}», {Layout(inventory)})");
        }

        await Send(host, Button(JoyButton.B));
        if (grid.Held is not null || grid.Aim.Visible || !screen.Visible || Layout(inventory) != before)
        {
            failures.Add("griglia dell'inventario: B non rimette giù l'armatura, o chiude la schermata");
        }

        // SNZ-218: un clic da solo sceglie e non prende; premuto e mosso la pila segue il cursore; lasciata sulla sua cella torna giù.
        var cell = grid.Cells[0].Size.X;
        var armorFrom = new Vector2(4.5f * cell, 0.5f * cell);
        var layoutBefore = Layout(inventory);
        grid._GuiInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = true, Position = armorFrom });
        grid._GuiInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = false, Position = armorFrom });
        if (grid.Held is not null || Layout(inventory) != layoutBefore)
        {
            failures.Add($"griglia dell'inventario: un clic da solo prende la pila ({grid.Held})");
        }

        grid._GuiInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = true, Position = armorFrom });
        if (grid.Held is not null)
        {
            failures.Add("griglia dell'inventario: premere senza muovere prende la pila");
        }

        grid._GuiInput(new InputEventMouseMotion { Position = new Vector2(4.5f * cell, 2.5f * cell) });
        if (grid.Held != 4 || grid.Aim.ThemeTypeVariation != "DropFits")
        {
            failures.Add($"griglia dell'inventario: premuta e mossa la pila non segue il cursore ({grid.Held}, {grid.Aim.ThemeTypeVariation})");
        }

        grid._GuiInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = false, Position = armorFrom });
        if (grid.Held is not null || Layout(inventory) != layoutBefore)
        {
            failures.Add($"griglia dell'inventario: lasciata sulla sua cella la pila non torna giù ({grid.Held}, {Layout(inventory)})");
        }

        // Col mouse: premi sull'armatura, trascina due righe più giù e lascia.
        var from = new Vector2(4.5f * cell, 0.5f * cell);
        var to = new Vector2(4.5f * cell, 2.5f * cell);
        grid._GuiInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = true, Position = from });
        grid._GuiInput(new InputEventMouseMotion { Position = to });
        var aimed = grid.Aim.ThemeTypeVariation;
        grid._GuiInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = false, Position = to });
        await Frames(host, 1);
        if (aimed != "DropFits" || inventory.Slots[inventory.SlotAt(4, 2)]?.ItemId != armor.Id || inventory.Slots[4] is not null || grid.Held is not null)
        {
            failures.Add($"griglia dell'inventario: trascinata col mouse l'armatura non va su celle libere ({aimed}, {Layout(inventory)}, «{screen.MessageLabel.Text}»)");
        }

        // Trascinata sullo slot del busto dell'avatar, l'armatura si indossa; sullo slot dell'arma no, e torna dov'era.
        var armorAt = inventory.SlotAt(4, 2);
        var start = new Vector2(4.5f * cell, 2.5f * cell);
        var toWeapon = grid.GetGlobalTransform().AffineInverse() * screen.WeaponButton.GetGlobalRect().GetCenter();
        grid._GuiInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = true, Position = start });
        grid._GuiInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = false, Position = toWeapon });
        await Frames(host, 1);
        var wrongSlot = TranslationServer.Translate("error.item_wrong_slot").ToString();
        if (inventory.Slots[armorAt]?.ItemId != armor.Id || carried.Equipment.Weapon?.ItemId == armor.Id || grid.Held is not null || screen.MessageLabel.Text != wrongSlot)
        {
            failures.Add($"griglia dell'inventario: l'armatura lasciata sullo slot dell'arma non torna dov'era, con «{wrongSlot}» ({Layout(inventory)}, «{screen.MessageLabel.Text}»)");
        }

        var wornBefore = carried.Equipment[EquipmentSlot.Chest];
        var toChest = grid.GetGlobalTransform().AffineInverse() * screen.ChestButton.GetGlobalRect().GetCenter();
        grid._GuiInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = true, Position = start });
        grid._GuiInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = false, Position = toChest });
        await Frames(host, 1);
        if (carried.Equipment[EquipmentSlot.Chest]?.ItemId != armor.Id || (wornBefore is null && inventory.Slots[armorAt] is not null) || screen.ChestButton.Icon is null)
        {
            failures.Add($"griglia dell'inventario: trascinata sullo slot del busto l'armatura non si indossa ({carried.Equipment[EquipmentSlot.Chest]?.ItemId.Value}, «{screen.MessageLabel.Text}»)");
        }

        // SNZ-209: tolta (premuto lo slot) torna nella griglia; trascinata sull'omino si indossa di nuovo, nel suo posto.
        screen.ChestButton.EmitSignal(BaseButton.SignalName.Pressed);
        await Frames(host, 1);
        if (inventory.Placed.FirstOrDefault(placed => placed.Pile.ItemId == armor.Id) is not { } off || carried.Equipment[EquipmentSlot.Chest] is not null)
        {
            failures.Add($"griglia dell'inventario: premuto lo slot del busto l'armatura non torna nella griglia ({Layout(inventory)})");
            return failures;
        }

        var back = new Vector2((off.X + 0.5f) * cell, (off.Y + 0.5f) * cell);
        var toAvatar = grid.GetGlobalTransform().AffineInverse() * screen.Figure.Avatar.GetGlobalRect().GetCenter();
        grid._GuiInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = true, Position = back });
        grid._GuiInput(new InputEventMouseMotion { Position = toAvatar });
        grid._GuiInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = false, Position = toAvatar });
        await Frames(host, 1);
        if (carried.Equipment[EquipmentSlot.Chest]?.ItemId != armor.Id || inventory.Placed.Any(placed => placed.Pile.ItemId == armor.Id) || grid.Held is not null)
        {
            failures.Add($"griglia dell'inventario: trascinata sull'omino l'armatura non si indossa nel busto ({carried.Equipment[EquipmentSlot.Chest]?.ItemId.Value}, «{screen.MessageLabel.Text}», {Layout(inventory)})");
        }

        return failures;
    }

    // SNZ-81: l'evidenza copre tutte le celle dell'oggetto (2 × 2 per l'armatura), e la cella col focus da sola non si accende: il suo
    // focus nel tema non disegna niente.
    private static List<string> OnlyWholeMarks(InventoryGrid grid, Vector2 whole, string when, Control mark)
    {
        var failures = new List<string>();
        var inset = grid.GetThemeConstant("tile_inset", "InventoryGrid");
        if (!mark.Visible || mark.Size.X < whole.X - (2 * inset) - 0.5f || mark.Size.Y < whole.Y - (2 * inset) - 0.5f
            || (mark == grid.Aim) == grid.CursorFrame.Visible)
        {
            failures.Add($"griglia dell'inventario: {when} l'evidenza non copre tutte le celle ({mark.Name} {mark.Visible} {mark.Size}, attese {whole}; cursore {grid.CursorFrame.Visible}, mira {grid.Aim.Visible})");
        }

        if (grid.Cells[0].GetThemeStylebox("focus") is StyleBoxFlat { } focus && (focus.BorderWidthTop > 0 || focus.DrawCenter))
        {
            failures.Add($"griglia dell'inventario: {when} la cella col focus si accende da sola");
        }

        return failures;
    }

    private static string Layout(CharacterInventory inventory) =>
        string.Join(",", inventory.Placed.Select(placed => $"{placed.X}/{placed.Y}:{placed.Pile.ItemId.Value}×{placed.Pile.Quantity}"));

    private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);

    private static InputEventJoypadButton Button(JoyButton button) => new() { Device = 0, ButtonIndex = button, Pressed = true };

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
