using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using Sanzen.Core.Data.Localization;
using Sanzen.Core.Net.Protocol;

namespace Sanzen.UI;

/// <summary>
/// Il testo dell'avviso della grande cassa (SNZ-254): «Depositati: 12 Minerale di ferro, 3 Erba curativa», e se qualcosa non è entrato
/// anche quello; se non è entrato niente, che la cassa è piena. Solo presentazione: che cosa è andato lo decide chi decide.
/// </summary>
public static class DepositNoticeText
{
    public const string DepositedKey = "group_chest.deposited";
    public const string DepositedLeftKey = "group_chest.deposited_left";
    public const string FullKey = "group_chest.full";
    public const string ItemKey = "group_chest.item";

    /// <summary>L'avviso tradotto nella lingua del gioco.</summary>
    public static string Of(DepositNotice notice)
    {
        System.ArgumentNullException.ThrowIfNull(notice);
        var items = List(notice.Deposited);
        var left = List(notice.Left);
        var key = notice.Deposited.Count == 0 ? FullKey : notice.Left.Count == 0 ? DepositedKey : DepositedLeftKey;
        return TextTemplate.Fill(Tr(key), new Dictionary<string, string> { ["items"] = items, ["left"] = left });
    }

    private static string List(IEnumerable<NetItemCount> counts) => string.Join(", ", counts.Select(count => TextTemplate.Fill(Tr(ItemKey), new Dictionary<string, string>
    {
        ["quantity"] = count.Quantity.ToString(CultureInfo.InvariantCulture),
        ["item"] = Tr(ContentTextKeys.NameKey(ContentTextKeys.ItemType, count.ItemId)),
    })));

    private static string Tr(string key) => TranslationServer.Translate(key).ToString();
}
