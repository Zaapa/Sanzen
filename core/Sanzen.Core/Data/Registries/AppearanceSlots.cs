using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Localization;

namespace Sanzen.Core.Data.Registries;

/// <summary>
/// L'aspetto una scelta alla volta, per la schermata (SNZ-121): che cosa si offre, che cosa è scelto e la voce dopo. Le voci
/// sono quelle dei registri, nell'ordine dei file: una riga in più in <c>vestiti.json</c> compare da sé.
/// </summary>
public static class AppearanceSlots
{
    /// <summary>Tutte le scelte, nell'ordine della schermata.</summary>
    public static IReadOnlyList<AppearanceSlot> All { get; } = Enum.GetValues<AppearanceSlot>();

    /// <summary>Se la scelta è una tinta, e non un vestito.</summary>
    public static bool IsDye(AppearanceSlot slot) => slot is AppearanceSlot.Skin or AppearanceSlot.HairDye or AppearanceSlot.EyesDye or AppearanceSlot.TopDye or AppearanceSlot.BottomDye or AppearanceSlot.ShoesDye;

    /// <summary>Gli ID fra cui si sceglie, nell'ordine del file.</summary>
    public static IReadOnlyList<string> Choices(ContentDb content, AppearanceSlot slot)
    {
        ArgumentNullException.ThrowIfNull(content);
        return slot switch
        {
            AppearanceSlot.Skin => Dyes(DyeUse.Skin),
            AppearanceSlot.Hair => Wearables(WearablePart.Hair),
            AppearanceSlot.HairDye => Dyes(DyeUse.Hair),
            AppearanceSlot.Beard => Wearables(WearablePart.Beard),
            AppearanceSlot.Eyes => [.. content.Eyes.All.Select(eyes => eyes.Id.Value)],
            AppearanceSlot.EyesDye => Dyes(DyeUse.Eyes),
            AppearanceSlot.Top => Wearables(WearablePart.Top),
            AppearanceSlot.Bottom => Wearables(WearablePart.Bottom),
            AppearanceSlot.Shoes => Wearables(WearablePart.Shoes),
            _ => Dyes(DyeUse.Cloth),
        };

        IReadOnlyList<string> Dyes(DyeUse use) => [.. Appearances.Of(content, use).Select(dye => dye.Id.Value)];

        IReadOnlyList<string> Wearables(WearablePart part) => [.. Appearances.Of(content, part).Select(wearable => wearable.Id.Value)];
    }

    /// <summary>L'ID scelto.</summary>
    public static string Chosen(CharacterAppearance look, AppearanceSlot slot)
    {
        ArgumentNullException.ThrowIfNull(look);
        return slot switch
        {
            AppearanceSlot.Skin => look.Skin.Value,
            AppearanceSlot.Hair => look.Hair.Value,
            AppearanceSlot.HairDye => look.HairDye.Value,
            AppearanceSlot.Beard => look.Beard.Value,
            AppearanceSlot.Eyes => look.Eyes.Value,
            AppearanceSlot.EyesDye => look.EyesDye.Value,
            AppearanceSlot.Top => look.Top.Value,
            AppearanceSlot.TopDye => look.TopDye.Value,
            AppearanceSlot.Bottom => look.Bottom.Value,
            AppearanceSlot.BottomDye => look.BottomDye.Value,
            AppearanceSlot.Shoes => look.Shoes.Value,
            _ => look.ShoesDye.Value,
        };
    }

    /// <summary>L'aspetto con un'altra voce al posto di quella scelta.</summary>
    public static CharacterAppearance With(CharacterAppearance look, AppearanceSlot slot, string id)
    {
        ArgumentNullException.ThrowIfNull(look);
        return slot switch
        {
            AppearanceSlot.Skin => look with { Skin = new(id) },
            AppearanceSlot.Hair => look with { Hair = new(id) },
            AppearanceSlot.HairDye => look with { HairDye = new(id) },
            AppearanceSlot.Beard => look with { Beard = new(id) },
            AppearanceSlot.Eyes => look with { Eyes = new(id) },
            AppearanceSlot.EyesDye => look with { EyesDye = new(id) },
            AppearanceSlot.Top => look with { Top = new(id) },
            AppearanceSlot.TopDye => look with { TopDye = new(id) },
            AppearanceSlot.Bottom => look with { Bottom = new(id) },
            AppearanceSlot.BottomDye => look with { BottomDye = new(id) },
            AppearanceSlot.Shoes => look with { Shoes = new(id) },
            _ => look with { ShoesDye = new(id) },
        };
    }

    /// <summary>
    /// L'aspetto con cui si mostra la voce <paramref name="id"/> di <paramref name="slot"/> in un'anteprima della schermata (SNZ-195):
    /// i pezzi di partenza, i colori di <paramref name="chosen"/> e la voce al suo posto. Cambia solo quando cambia un colore scelto.
    /// </summary>
    public static CharacterAppearance Preview(ContentDb content, CharacterAppearance chosen, AppearanceSlot slot, string id)
    {
        ArgumentNullException.ThrowIfNull(chosen);
        var colored = Appearances.Starting(content) with
        {
            Skin = chosen.Skin,
            HairDye = chosen.HairDye,
            EyesDye = chosen.EyesDye,
            TopDye = chosen.TopDye,
            BottomDye = chosen.BottomDye,
            ShoesDye = chosen.ShoesDye,
        };
        return With(colored, slot, id);
    }

    /// <summary>L'aspetto con la voce dopo (<paramref name="by"/> 1) o prima (−1): dopo l'ultima torna la prima.</summary>
    public static CharacterAppearance Step(ContentDb content, CharacterAppearance look, AppearanceSlot slot, int by)
    {
        var choices = Choices(content, slot);
        if (choices.Count == 0)
        {
            return look;
        }

        var at = Math.Max(0, choices.ToList().IndexOf(Chosen(look, slot)));
        return With(look, slot, choices[(((at + by) % choices.Count) + choices.Count) % choices.Count]);
    }

    /// <summary>La chiave del nome della voce <paramref name="id"/>.</summary>
    public static string NameKey(AppearanceSlot slot, string id) =>
        ContentTextKeys.NameKey(IsDye(slot) ? ContentTextKeys.DyeType : slot == AppearanceSlot.Eyes ? ContentTextKeys.EyesType : ContentTextKeys.WearableType, id);
}
