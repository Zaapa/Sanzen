using System.Globalization;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Validation;

namespace Sanzen.Core.Data.Definitions;

/// <summary>
/// Definizione di una tinta, da <c>gioco/dati/tinte.json</c> (SNZ-121): quattro toni, nell'ordine chiaro, principale, scuro,
/// più scuro, che prendono il posto dei quattro colori chiave delle texture (ARCHITETTURA §7.4).
/// </summary>
public sealed record DyeDef(DyeId Id, DyeUse Use, IReadOnlyList<string> Tones) : IContentDef<DyeId>
{
    /// <summary>I colori di <c>base.png</c>, nell'ordine dei toni: li cambia la tinta della pelle.</summary>
    public static IReadOnlyList<string> SkinKeys { get; } = ["#d29e8e", "#cb9989", "#bf9081", "#b98b7d"];

    /// <summary>I colori delle texture di vestiti e capelli che la tinta cambia, nell'ordine dei toni; gli altri restano.</summary>
    public static IReadOnlyList<string> ClothKeys { get; } = ["#e8e8ec", "#d2d2d8", "#babac2", "#a0a0aa"];

    /// <summary>Il tono principale, quello da mostrare come campione.</summary>
    public string MainTone => Tones[1];

    /// <summary>Il colore chiave e il tono che prende il suo posto, per <c>ModelTint</c>.</summary>
    public IEnumerable<KeyValuePair<string, string>> Colors => (Use == DyeUse.Skin ? SkinKeys : ClothKeys).Zip(Tones, KeyValuePair.Create);

    public void Validate(ValidationScope scope)
    {
        ArgumentNullException.ThrowIfNull(scope);
        if (Tones.Count != ClothKeys.Count || !Tones.All(IsColor))
        {
            scope.Report("tones", ContentErrorCodes.InvalidValue, $"{ClothKeys.Count} × #rrggbb");
        }
    }

    // In un elenco JSON può esserci un null, anche dove il tipo non lo prevede.
    private static bool IsColor(string? tone) =>
        tone is { Length: 7 } && tone[0] == '#' && tone == tone.ToLowerInvariant()
        && int.TryParse(tone.AsSpan(1), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out _);
}
