using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;

namespace Sanzen.Core.Data.Registries;

/// <summary>
/// I colori del modulo della faccia (SNZ-147, ARCHITETTURA §7.4): la pelle (il naso), l'iride, le sopracciglia dai capelli e la
/// bocca dalla pelle. Vanno applicati tutti insieme, perché un colore d'arrivo può essere anche un colore chiave.
/// </summary>
public static class FaceTints
{
    /// <summary>Il colore del modulo e quello che prende il suo posto; ciò che i dati non dicono resta com'è.</summary>
    public static IReadOnlyDictionary<string, string> Of(ContentDb content, CharacterAppearance look)
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(look);
        var colors = new Dictionary<string, string>(StringComparer.Ordinal);
        if (content.Contains(look.Skin))
        {
            var skin = content.Dyes.Get(look.Skin);
            Add(DyeDef.SkinKeys, skin.Tones);
            Add(DyeDef.MouthKeys, skin.Mouth);
        }

        if (content.Contains(look.HairDye) && content.Dyes.Get(look.HairDye).Brows is { } brows)
        {
            Add(DyeDef.BrowKeys, (brows.FirstOrDefault(brow => brow.Skin == look.Skin) ?? brows.FirstOrDefault(brow => brow.Skin is null))?.Tones);
        }

        if (content.Contains(look.EyesDye))
        {
            Add(DyeDef.EyeKeys, content.Dyes.Get(look.EyesDye).Tones);
        }

        return colors;

        void Add(IReadOnlyList<string> keys, IReadOnlyList<string>? tones)
        {
            foreach (var (key, tone) in keys.Zip(tones ?? []))
            {
                colors[key] = tone;
            }
        }
    }
}
