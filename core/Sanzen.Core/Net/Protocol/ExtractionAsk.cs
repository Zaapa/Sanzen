namespace Sanzen.Core.Net.Protocol;

/// <summary>
/// Il piano da cui un client chiede all'ospite di estrarsi (SNZ-404, <c>protocolVersion</c> 50): viaggia nella RPC <c>AskExtraction</c> come il
/// nome del luogo del piano (<c>&lt;bioma&gt;/piano_&lt;n&gt;</c>). L'ospite lo legge con <see cref="Read"/> e poi guarda che sia il piano aperto, e che
/// chi chiede sia vivo, non KO, a portata del punto <c>estrazione</c> e nella stanza di riposo.
/// </summary>
public static class ExtractionAsk
{
    /// <summary>Quanti caratteri ha al più il nome del piano che viaggia.</summary>
    public const int MostLength = 128;

    /// <summary>
    /// Il nome del piano come è arrivato, o <c>null</c> se non è un nome: vuoto, più lungo di <see cref="MostLength"/>, con spazi ai bordi o con
    /// caratteri di controllo.
    /// </summary>
    public static string? Read(string? place)
    {
        if (place is not { Length: > 0 and <= MostLength } || place.Trim().Length != place.Length)
        {
            return null;
        }

        foreach (var character in place)
        {
            if (char.IsControl(character) || char.IsSurrogate(character))
            {
                return null;
            }
        }

        return place;
    }
}
