using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;
using Godot;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Definitions.Effects;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Localization;
using Sanzen.Core.Data.Parameters;
using Sanzen.Core.Rules.Inventory;

namespace Sanzen.Gameplay;

/// <summary>
/// Il testo di una pila nella lingua in uso, «Minerale ×5»: lo stesso nell'inventario e nel mondo. Il nome dice il grado (SNZ-272) col testo
/// <c>inventory.grade.&lt;grado&gt;</c>, «Spada forgiata · Fine»; quello del Comune è il nome e basta. Gli effetti a tempo di una pozione si dicono col
/// testo <c>inventory.effect.&lt;statistica&gt;.&lt;add|multiply&gt;</c>, «Danno +5 per 75 s», coi numeri del grado (SNZ-282).
/// </summary>
public static class ItemText
{
    private const string GradeKeyPrefix = "inventory.grade.";
    private const string EffectKeyPrefix = "inventory.effect.";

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

    /// <summary>
    /// Le righe degli effetti a tempo (<c>modifier</c>) di <paramref name="item"/>, una per effetto: per una pozione di grado <paramref name="grade"/>
    /// coi numeri di <paramref name="grades"/> (SNZ-282), senza, quelli dei dati. Nessuna regola: i numeri li dà <see cref="ItemGradeParameters.PotionEffect"/>.
    /// </summary>
    public static IEnumerable<string> Effects(ItemDef item, ItemGrade grade = ItemGrade.Common, ItemGradeParameters? grades = null)
    {
        foreach (var effect in item.Effects)
        {
            var shown = grades is not null && item.Kind == ItemKind.Potion ? grades.PotionEffect(effect, grade) : effect;
            if (shown is ModifierEffectDef modifier)
            {
                var value = modifier.Kind == ModifierKind.Multiply ? modifier.Value * 100 : modifier.Value;
                yield return TextTemplate.Fill(
                    Translate($"{EffectKeyPrefix}{JsonNamingPolicy.SnakeCaseLower.ConvertName(modifier.Stat.ToString())}.{modifier.Kind.ToString().ToLowerInvariant()}"),
                    new Dictionary<string, string>
                    {
                        ["value"] = value.ToString("+0.##;-0.##;0", CultureInfo.InvariantCulture),
                        ["seconds"] = modifier.DurationSeconds.ToString("0.##", CultureInfo.InvariantCulture),
                    });
            }
        }
    }

    private static string Translate(string key) => TranslationServer.Translate(key).ToString();
}
