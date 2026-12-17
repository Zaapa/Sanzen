using System.Collections.Generic;
using System.Globalization;
using Godot;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Localization;
using Sanzen.Core.Rules.Inventory;

namespace Sanzen.Gameplay;

/// <summary>Il testo di una pila nella lingua in uso, «Minerale ×5»: lo stesso nell'inventario e nel mondo.</summary>
public static class ItemText
{
    public static string Of(ItemPile pile) => TextTemplate.Fill(Translate("inventory.pile"), new Dictionary<string, string>
    {
        ["item"] = Translate(ContentTextKeys.NameKey(ContentTextKeys.ItemType, pile.ItemId.Value)),
        ["quantity"] = pile.Quantity.ToString(CultureInfo.InvariantCulture),
    });

    /// <summary>Il nome di un oggetto nella lingua in uso (SNZ-220: il posto del rombo).</summary>
    public static string Name(ItemId item) => Translate(ContentTextKeys.NameKey(ContentTextKeys.ItemType, item.Value));

    private static string Translate(string key) => TranslationServer.Translate(key).ToString();
}
