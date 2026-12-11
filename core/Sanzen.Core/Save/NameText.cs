using System.Globalization;
using System.Text;

namespace Sanzen.Core.Save;

/// <summary>
/// La pulizia dei nomi scelti dalla persona (della partita e del personaggio, T-008 e T-013): via i
/// caratteri di controllo e di formato (categorie Unicode Cc e Cf: a capo, tabulazioni, caratteri a
/// larghezza zero, cambi di direzione del testo), che un incolla o il cursore potrebbero lasciare nel
/// nome salvato, e via gli spazi in testa e in coda.
/// </summary>
public static class NameText
{
    /// <summary>Il testo senza caratteri di controllo e di formato, spazi compresi.</summary>
    public static string RemoveInvisible(string? text)
    {
        var cleaned = new StringBuilder();
        foreach (var rune in (text ?? string.Empty).EnumerateRunes())
        {
            var category = Rune.GetUnicodeCategory(rune);
            if (category is not UnicodeCategory.Control and not UnicodeCategory.Format)
            {
                cleaned.Append(rune.ToString());
            }
        }

        return cleaned.ToString();
    }

    /// <summary>Il nome come si salva: senza caratteri di controllo e di formato e senza spazi ai bordi.</summary>
    public static string Clean(string? text) => RemoveInvisible(text).Trim();
}
