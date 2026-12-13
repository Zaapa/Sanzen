using System.Globalization;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Validation;

namespace Sanzen.Core.Data.Definitions;

/// <summary>
/// Definizione di una tinta, da <c>gioco/dati/tinte.json</c> (SNZ-121): quattro toni, nell'ordine chiaro, principale, scuro,
/// più scuro, che prendono il posto dei quattro colori chiave delle texture (ARCHITETTURA §7.4). Gli occhi ne hanno due. Pelli e
/// capelli dicono anche i colori della faccia che vengono da loro e non si scelgono (SNZ-147, <c>FaceTints</c>).
/// </summary>
/// <param name="Id">L'ID; il nome a schermo è <c>dye.&lt;id&gt;.name</c>.</param>
/// <param name="Use">Che cosa tinge.</param>
/// <param name="Tones">I toni, <c>#rrggbb</c>.</param>
/// <param name="Mouth">Solo per la pelle: linea della bocca, labbro e guancia; senza, restano quelli del modello.</param>
/// <param name="Brows">Solo per i capelli: le sopracciglia; senza, restano quelle del modello.</param>
public sealed record DyeDef(DyeId Id, DyeUse Use, IReadOnlyList<string> Tones, IReadOnlyList<string>? Mouth = null, IReadOnlyList<BrowTones>? Brows = null) : IContentDef<DyeId>
{
    /// <summary>I colori di <c>base.png</c>, nell'ordine dei toni: li cambia la tinta della pelle.</summary>
    public static IReadOnlyList<string> SkinKeys { get; } = ["#d29e8e", "#cb9989", "#bf9081", "#b98b7d"];

    /// <summary>I colori delle texture di vestiti e capelli che la tinta cambia, nell'ordine dei toni; gli altri restano.</summary>
    public static IReadOnlyList<string> ClothKeys { get; } = ["#e8e8ec", "#d2d2d8", "#babac2", "#a0a0aa"];

    /// <summary>I colori dell'iride nei moduli della faccia.</summary>
    public static IReadOnlyList<string> EyeKeys { get; } = ["#4a9bd0", "#2f6fa8"];

    /// <summary>I colori di linea della bocca, labbro e guancia nei moduli della faccia.</summary>
    public static IReadOnlyList<string> MouthKeys { get; } = ["#7c4a35", "#ad6c4b", "#c27a48"];

    /// <summary>I colori delle sopracciglia nei moduli della faccia.</summary>
    public static IReadOnlyList<string> BrowKeys { get; } = ["#babac2", "#a0a0aa"];

    /// <summary>Il tono principale, quello da mostrare come campione.</summary>
    public string MainTone => Tones[1];

    /// <summary>Il colore chiave e il tono che prende il suo posto, per <c>ModelTint</c>.</summary>
    public IEnumerable<KeyValuePair<string, string>> Colors => Keys.Zip(Tones, KeyValuePair.Create);

    private IReadOnlyList<string> Keys => Use switch
    {
        DyeUse.Skin => SkinKeys,
        DyeUse.Eyes => EyeKeys,
        _ => ClothKeys,
    };

    public void Validate(ValidationScope scope)
    {
        ArgumentNullException.ThrowIfNull(scope);
        Require(Tones, Keys.Count, "tones");
        if (Mouth is not null)
        {
            RequireUse(DyeUse.Skin, "mouth");
            Require(Mouth, MouthKeys.Count, "mouth");
        }

        if (Brows is null)
        {
            return;
        }

        RequireUse(DyeUse.Hair, "brows");
        for (var index = 0; index < Brows.Count; index++)
        {
            Require(Brows[index]?.Tones, BrowKeys.Count, $"brows[{index}].tones");
            if (Brows[index]?.Skin is { } skin)
            {
                scope.RequireDye(skin, DyeUse.Skin, $"brows[{index}].skin");
            }
        }

        void Require(IReadOnlyList<string>? tones, int count, string field)
        {
            if (tones is null || tones.Count != count || !tones.All(IsColor))
            {
                scope.Report(field, ContentErrorCodes.InvalidValue, $"{count} × #rrggbb");
            }
        }

        void RequireUse(DyeUse use, string field)
        {
            if (Use != use)
            {
                scope.Report(field, ContentErrorCodes.InvalidValue, $"use ≠ {use}");
            }
        }
    }

    // In un elenco JSON può esserci un null, anche dove il tipo non lo prevede.
    private static bool IsColor(string? tone) =>
        tone is { Length: 7 } && tone[0] == '#' && tone == tone.ToLowerInvariant()
        && int.TryParse(tone.AsSpan(1), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out _);
}
