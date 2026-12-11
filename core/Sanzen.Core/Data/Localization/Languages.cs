namespace Sanzen.Core.Data.Localization;

/// <summary>
/// Le lingue del gioco (RNF-01): italiano e inglese. Al primo avvio vale la lingua del sistema se è
/// una delle due, altrimenti l'inglese; la scelta salvata ha la precedenza.
/// </summary>
public static class Languages
{
    public const string Italian = "it";

    public const string English = "en";

    public static IReadOnlyList<string> Supported { get; } = [Italian, English];

    public static bool IsSupported(string? code) => code is Italian or English;

    /// <summary>La lingua da usare: quella salvata se valida, poi quella del sistema (<c>it_IT</c>, <c>en-US</c>…), poi l'inglese.</summary>
    public static string Resolve(string? saved, string? systemLocale)
    {
        if (IsSupported(saved))
        {
            return saved!;
        }

        var system = (systemLocale ?? string.Empty).Trim();
        var separator = system.IndexOfAny(['_', '-']);
        var language = (separator < 0 ? system : system[..separator]).ToLowerInvariant();
        return language == Italian ? Italian : English;
    }
}
