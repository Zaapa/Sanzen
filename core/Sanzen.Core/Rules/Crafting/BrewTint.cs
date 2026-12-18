using System.Globalization;
using Sanzen.Core.Data.Definitions;

namespace Sanzen.Core.Rules.Crafting;

/// <summary>
/// I toni del liquido del Laboratorio (SNZ-284): il liquido del calderone, le bolle, le gocce limpide e quello della boccetta sono dipinti coi
/// quattro toni «tinta» dei vestiti (<see cref="DyeDef.ClothKeys"/>, ELENCO SNZ-285), e si cambiano col colore dello stadio
/// (<see cref="HandworkRules.BrewColorOf"/>) come una tinta: il tono più chiaro diventa il colore, gli altri lo scuriscono quanto sono più
/// scuri del più chiaro.
/// </summary>
public static class BrewTint
{
    /// <summary>Il colore chiave della texture e il tono che prende il suo posto, per <c>ModelTint</c>; <paramref name="color"/> è <c>#rrggbb</c>.</summary>
    public static IEnumerable<KeyValuePair<string, string>> Of(string color)
    {
        ArgumentNullException.ThrowIfNull(color);
        var value = int.Parse(color.AsSpan(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        var lightest = Grey(DyeDef.ClothKeys[0]);
        foreach (var key in DyeDef.ClothKeys)
        {
            var share = Grey(key) / lightest;
            yield return KeyValuePair.Create(key, $"#{Scaled(value >> 16, share):x2}{Scaled(value >> 8, share):x2}{Scaled(value, share):x2}");
        }
    }

    // Il rosso del tono chiave: i quattro sono grigi, e il rosso dice quanto sono chiari.
    private static double Grey(string key) => int.Parse(key.AsSpan(1, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);

    private static int Scaled(int channel, double share) => (int)Math.Round((channel & 0xff) * share, MidpointRounding.AwayFromZero);
}
