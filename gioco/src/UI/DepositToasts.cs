using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Localization;
using Sanzen.Core.Net.Protocol;

namespace Sanzen.UI;

/// <summary>
/// Gli avvisi del deposito nella grande cassa (SNZ-254, SNZ-269): una riga per oggetto, «Minerale di ferro ×12 → grande cassa», e per ciò che
/// non è entrato «Minerale di ferro ×3: non entra, resta nello zaino». Solo presentazione: che cosa è andato lo decide chi decide.
/// </summary>
public static class DepositToasts
{
    public const string DepositedKey = "toast.deposited";
    public const string LeftKey = "toast.deposit_left";

    /// <summary>Le righe del deposito: prima ciò che è entrato, poi ciò che è rimasto nello zaino.</summary>
    public static IReadOnlyList<ToastLine> Of(DepositNotice notice)
    {
        System.ArgumentNullException.ThrowIfNull(notice);
        return [.. notice.Deposited.Select(count => Line(DepositedKey, count)), .. notice.Left.Select(count => Line(LeftKey, count))];
    }

    private static ToastLine Line(string key, NetItemCount count)
    {
        var text = TextTemplate.Fill(Tr(key), new Dictionary<string, string>
        {
            ["item"] = Tr(ContentTextKeys.NameKey(ContentTextKeys.ItemType, count.ItemId)),
            ["quantity"] = count.Quantity.ToString(CultureInfo.InvariantCulture),
        });
        return new ToastLine(ItemIcon.Of(new ItemId(count.ItemId)), text);
    }

    private static string Tr(string key) => TranslationServer.Translate(key).ToString();
}
