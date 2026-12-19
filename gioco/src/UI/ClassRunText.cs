using System.Collections.Generic;
using System.Globalization;
using Godot;
using Sanzen.Core.Data.Localization;
using Sanzen.Core.Net.Protocol;

namespace Sanzen.UI;

/// <summary>
/// L'avviso dei punti di classe a fine run (SNZ-347, ND-04): «‹Classe›: +N punti», nel banner in alto (<see cref="LevelNotice"/>), lo stesso che
/// userà «Sottoclasse sbloccata» (NUOVA_DIREZIONE, ND-07). Una run che non ha dato punti non dice niente. Solo presentazione.
/// </summary>
public static class ClassRunText
{
    /// <summary>Il testo dell'avviso, con <c>{class}</c> e <c>{points}</c>.</summary>
    public const string PointsKey = "dungeon.run.class_points";

    /// <summary>Il testo dell'avviso nella lingua di questo PC; <c>null</c> se la run non ha dato punti.</summary>
    public static string? Of(ClassRunNotice notice)
    {
        System.ArgumentNullException.ThrowIfNull(notice);
        if (notice.Points <= 0)
        {
            return null;
        }

        return TextTemplate.Fill(TranslationServer.Translate(PointsKey).ToString(), new Dictionary<string, string>
        {
            ["class"] = TranslationServer.Translate(ContentTextKeys.NameKey(ContentTextKeys.ClassType, notice.Class)).ToString(),
            ["points"] = notice.Points.ToString(CultureInfo.InvariantCulture),
        });
    }

    /// <summary>Mostra l'avviso nel banner, se la run ha dato punti.</summary>
    public static void Show(LevelNotice banner, ClassRunNotice notice)
    {
        System.ArgumentNullException.ThrowIfNull(banner);
        if (GodotObject.IsInstanceValid(banner) && Of(notice) is { } text)
        {
            banner.ShowText(text);
        }
    }
}
