namespace Sanzen.Core.Common;

/// <summary>
/// Il formato degli ID dei contenuti, <c>^[a-z][a-z0-9_]{1,39}$</c> (ARCHITETTURA §11.2): da 2 a 40
/// caratteri, una lettera minuscola in testa, poi minuscole, cifre e trattini bassi.
/// </summary>
public static class ContentIdFormat
{
    public const string Pattern = "^[a-z][a-z0-9_]{1,39}$";

    public const int MaxLength = 40;

    public static bool IsValid(string? value)
    {
        if (value is null || value.Length < 2 || value.Length > MaxLength || value[0] is < 'a' or > 'z')
        {
            return false;
        }

        foreach (var character in value)
        {
            if (character is not ((>= 'a' and <= 'z') or (>= '0' and <= '9') or '_'))
            {
                return false;
            }
        }

        return true;
    }
}
