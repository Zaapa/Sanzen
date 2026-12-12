namespace Sanzen.Core.Net.Relay;

/// <summary>
/// La chiave del gruppo come la scrive la persona nelle Opzioni (ARCHITETTURA §6.2, RELAY.md §5.1): 128
/// bit in 32 cifre esadecimali, come nel file del relay; spazi e trattini in mezzo (chi la copia a
/// gruppi) e maiuscole ammessi. Nelle impostazioni locali si salva nella forma normale, 32 cifre
/// minuscole. Nessun metodo la scrive in un messaggio d'errore.
/// </summary>
public static class GroupKey
{
    public const int HexLength = RelayOpenRequest.GroupKeyLength * 2;

    /// <summary>La forma normale (32 cifre minuscole), o <c>null</c> se il testo non è una chiave.</summary>
    public static string? Normalize(string? text)
    {
        if (text is null)
        {
            return null;
        }

        var digits = new string([.. text.Where(c => !char.IsWhiteSpace(c) && c != '-')]);
        return digits.Length == HexLength && digits.All(char.IsAsciiHexDigit) ? digits.ToLowerInvariant() : null;
    }

    /// <summary>I 16 byte della chiave, o <c>false</c> se il testo non è una chiave.</summary>
    public static bool TryParse(string? text, out byte[]? key)
    {
        var normal = Normalize(text);
        key = normal is null ? null : Convert.FromHexString(normal);
        return key is not null;
    }
}
