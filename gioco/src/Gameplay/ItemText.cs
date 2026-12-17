using System.Collections.Generic;
using System.Globalization;
using Godot;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Localization;
using Sanzen.Core.Rules.Inventory;

namespace Sanzen.Gameplay;

/// <summary>
/// Il testo di una pila nella lingua in uso, «Minerale ×5»: lo stesso nell'inventario e nel mondo. Il nome dice il grado (SNZ-272) col testo
/// <c>inventory.grade.&lt;grado&gt;</c>, «Spada forgiata · Fine»; quello del Comune è il nome e basta.
/// </summary>
public static class ItemText
{
    private const string GradeKeyPrefix = "inventory.grade.";

    public static string Of(ItemPile pile) => TextTemplate.Fill(Translate("inventory.pile"), new Dictionary<string, string>
    {
        ["item"] = Name(pile.ItemId, pile.Grade),
        ["quantity"] = pile.Quantity.ToString(CultureInfo.InvariantCulture),
    });

    /// <summary>Il nome di un oggetto nella lingua in uso (SNZ-220: il posto del rombo), col suo grado (SNZ-272).</summary>
    public static string Name(ItemId item, ItemGrade grade = ItemGrade.Common) => TextTemplate.Fill(Translate(GradeKeyPrefix + ItemGrades.Name(grade)), new Dictionary<string, string>
    {
        ["item"] = Translate(ContentTextKeys.NameKey(ContentTextKeys.ItemType, item.Value)),
    });

    private static string Translate(string key) => TranslationServer.Translate(key).ToString();
}
