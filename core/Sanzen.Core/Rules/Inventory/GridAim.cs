using System;

namespace Sanzen.Core.Rules.Inventory;

/// <summary>
/// Dove andrebbe una pila presa dalla griglia e portata col cursore (SNZ-81): la schermata la prende dal posto <c>held</c> tenendola
/// per una delle sue celle, e l'angolo in alto a sinistra segue il cursore alla stessa distanza; sopra una cella di una pila dello
/// stesso oggetto e dello stesso grado (SNZ-272), la mira è quella pila (per unirle). Se lì entra lo dice <see cref="Fits"/>, con <see cref="ItemRules.Arrange"/>
/// su una copia: la stessa regola con cui decide l'ospite, che resta l'unico a decidere davvero.
/// </summary>
/// <param name="X">La colonna dell'angolo in alto a sinistra; può stare fuori dalla griglia.</param>
/// <param name="Y">La riga dell'angolo in alto a sinistra; può stare fuori dalla griglia.</param>
/// <param name="To">Il posto di arrivo da chiedere (<see cref="ItemRules.Arrange"/>), o <c>null</c> se l'angolo è fuori dalla griglia.</param>
/// <param name="Joins">Vero se la mira è una pila dello stesso oggetto e dello stesso grado.</param>
/// <param name="Stays">Vero se la mira è il posto da cui la pila è stata presa: posarla lì non chiede niente.</param>
public readonly record struct GridAim(int X, int Y, int? To, bool Joins, bool Stays)
{
    /// <summary>
    /// La mira della pila del posto <paramref name="held"/>, presa per la cella <paramref name="grabbedCell"/>, col cursore sulla
    /// cella <paramref name="cursorCell"/>.
    /// </summary>
    public static GridAim Of(CharacterInventory inventory, int held, int grabbedCell, int cursorCell)
    {
        ArgumentNullException.ThrowIfNull(inventory);
        var pile = inventory.Slots[held] ?? throw new ArgumentException($"Il posto {held} è vuoto.", nameof(held));
        if (inventory.CoveredBy(cursorCell) is { } other && other != held && inventory.Slots[other] is { } there && there.Matches(pile.ItemId, pile.Grade))
        {
            var (otherX, otherY) = inventory.PositionOf(other);
            return new GridAim(otherX, otherY, other, Joins: true, Stays: false);
        }

        var (anchorX, anchorY) = inventory.PositionOf(held);
        var (grabX, grabY) = inventory.PositionOf(grabbedCell);
        var (cursorX, cursorY) = inventory.PositionOf(cursorCell);
        var (x, y) = (cursorX - (grabX - anchorX), cursorY - (grabY - anchorY));
        int? to = x >= 0 && y >= 0 && x < inventory.Width && y < inventory.Height ? inventory.SlotAt(x, y) : null;
        return new GridAim(x, y, to, Joins: false, Stays: to == held);
    }

    /// <summary>
    /// Vero se l'ospite sposterebbe lì la pila intera del posto <paramref name="held"/> (anche solo in parte, sopra una pila uguale
    /// che non ha posto per tutta), o se la mira è dove la pila era già. L'inventario non cambia.
    /// </summary>
    public static bool Fits(ItemRules rules, CharacterInventory inventory, int held, GridAim aim)
    {
        ArgumentNullException.ThrowIfNull(rules);
        ArgumentNullException.ThrowIfNull(inventory);
        if (aim.Stays)
        {
            return true;
        }

        return aim.To is { } to && inventory.Slots[held] is { } pile && rules.Arrange(inventory.Copy(), held, pile.Quantity, to).IsSuccess;
    }
}
