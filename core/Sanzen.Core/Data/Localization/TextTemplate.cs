using System.Text;

namespace Sanzen.Core.Data.Localization;

/// <summary>
/// I marcatori dei testi tradotti, <c>{nome}</c>: si riempiono in un solo passaggio sul testo della
/// traduzione, così un valore che contiene a sua volta un marcatore (il nome di una partita, il percorso
/// di un file) compare così com'è. Un marcatore senza valore e una graffa sola restano nel testo.
/// </summary>
public static class TextTemplate
{
    public static string Fill(string template, IReadOnlyDictionary<string, string> values)
    {
        ArgumentNullException.ThrowIfNull(template);
        ArgumentNullException.ThrowIfNull(values);
        var text = new StringBuilder(template.Length);
        var index = 0;
        while (index < template.Length)
        {
            var open = template.IndexOf('{', index);
            var close = open < 0 ? -1 : template.IndexOf('}', open + 1);
            if (close < 0)
            {
                text.Append(template, index, template.Length - index);
                break;
            }

            var nextOpen = template.IndexOf('{', open + 1, close - open - 1);
            if (nextOpen >= 0)
            {
                // «{ {name}»: la prima graffa è sola, il marcatore comincia dopo.
                text.Append(template, index, nextOpen - index);
                index = nextOpen;
                continue;
            }

            text.Append(template, index, open - index);
            var marker = template.Substring(open + 1, close - open - 1);
            text.Append(values.TryGetValue(marker, out var value) ? value : template.Substring(open, close - open + 1));
            index = close + 1;
        }

        return text.ToString();
    }
}
