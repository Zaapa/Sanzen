using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;

namespace Sanzen.Core.Data.Registries;

/// <summary>
/// Le regole dell'aspetto di un personaggio (SNZ-121), sui registri di vestiti e tinte: quale è quello di partenza, quale si
/// può portare, e uno a caso.
/// </summary>
public static class Appearances
{
    /// <summary>I vestiti di una parte, nell'ordine del file.</summary>
    public static IReadOnlyList<WearableDef> Of(ContentDb content, WearablePart part)
    {
        ArgumentNullException.ThrowIfNull(content);
        return [.. content.Wearables.All.Where(wearable => wearable.Part == part)];
    }

    /// <summary>Le tinte di un uso, nell'ordine del file.</summary>
    public static IReadOnlyList<DyeDef> Of(ContentDb content, DyeUse use)
    {
        ArgumentNullException.ThrowIfNull(content);
        return [.. content.Dyes.All.Where(dye => dye.Use == use)];
    }

    /// <summary>L'aspetto di partenza: la prima pelle, i primi occhi col primo colore e, per ogni parte, il primo vestito con la sua tinta.</summary>
    public static CharacterAppearance Starting(ContentDb content)
    {
        var hair = First(WearablePart.Hair);
        var top = First(WearablePart.Top);
        var bottom = First(WearablePart.Bottom);
        var shoes = First(WearablePart.Shoes);
        return new CharacterAppearance(
            Of(content, DyeUse.Skin).FirstOrDefault()?.Id ?? default,
            hair.Wearable,
            hair.Dye,
            top.Wearable,
            top.Dye,
            bottom.Wearable,
            bottom.Dye,
            shoes.Wearable,
            shoes.Dye,
            content.Eyes.All.FirstOrDefault()?.Id ?? default,
            Of(content, DyeUse.Eyes).FirstOrDefault()?.Id ?? default,
            First(WearablePart.Beard).Wearable);

        (WearableId Wearable, DyeId Dye) First(WearablePart part) =>
            Of(content, part).FirstOrDefault() is { } wearable ? (wearable.Id, wearable.Dye) : default;
    }

    /// <summary>Se ogni voce c'è nei registri ed è della sua parte.</summary>
    public static bool IsValid(ContentDb content, CharacterAppearance? appearance)
    {
        ArgumentNullException.ThrowIfNull(content);
        return appearance is not null && HasValidClothes(content, appearance) && HasValidEyes(content, appearance) && HasValidBeard(content, appearance);
    }

    private static bool HasValidEyes(ContentDb content, CharacterAppearance appearance) =>
        content.Contains(appearance.Eyes) && content.Contains(appearance.EyesDye) && content.Dyes.Get(appearance.EyesDye).Use == DyeUse.Eyes;

    private static bool HasValidBeard(ContentDb content, CharacterAppearance appearance) =>
        content.Contains(appearance.Beard) && content.Wearables.Get(appearance.Beard).Part == WearablePart.Beard;

    private static bool HasValidClothes(ContentDb content, CharacterAppearance appearance)
    {
        return IsDye(appearance.Skin, DyeUse.Skin)
            && Wears(appearance.Hair, WearablePart.Hair, appearance.HairDye)
            && Wears(appearance.Top, WearablePart.Top, appearance.TopDye)
            && Wears(appearance.Bottom, WearablePart.Bottom, appearance.BottomDye)
            && Wears(appearance.Shoes, WearablePart.Shoes, appearance.ShoesDye);

        bool Wears(WearableId id, WearablePart part, DyeId dye) =>
            content.Contains(id) && content.Wearables.Get(id).Part == part && IsDye(dye, WearableDef.UseOf(part));

        bool IsDye(DyeId id, DyeUse use) => content.Contains(id) && content.Dyes.Get(id).Use == use;
    }

    /// <summary>
    /// L'aspetto com'è se si può portare; se no, o se non c'è, tutto quello di partenza. Gli occhi e la barba da soli non tolgono
    /// il resto: un personaggio di prima di SNZ-147 tiene pelle e vestiti, e prende gli occhi di partenza; uno con una barba che non c'è, o di
    /// prima di SNZ-151, è senza barba.
    /// </summary>
    public static CharacterAppearance OrStarting(ContentDb content, CharacterAppearance? appearance)
    {
        ArgumentNullException.ThrowIfNull(content);
        if (appearance is null || !HasValidClothes(content, appearance))
        {
            return Starting(content);
        }

        if (!HasValidEyes(content, appearance))
        {
            var starting = Starting(content);
            appearance = appearance with { Eyes = starting.Eyes, EyesDye = starting.EyesDye };
        }

        return HasValidBeard(content, appearance) ? appearance : appearance with { Beard = Starting(content).Beard };
    }

    /// <summary>Un aspetto a caso («A caso» nella creazione del personaggio).</summary>
    /// <param name="content">I registri.</param>
    /// <param name="pick">Dà un numero da 0 a quello ricevuto, escluso.</param>
    public static CharacterAppearance Random(ContentDb content, Func<int, int> pick)
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(pick);
        return new CharacterAppearance(
            Dye(DyeUse.Skin),
            Wearable(WearablePart.Hair),
            Dye(DyeUse.Hair),
            Wearable(WearablePart.Top),
            Dye(DyeUse.Cloth),
            Wearable(WearablePart.Bottom),
            Dye(DyeUse.Cloth),
            Wearable(WearablePart.Shoes),
            Dye(DyeUse.Cloth),
            content.Eyes.All is { Count: > 0 } eyes ? eyes[pick(eyes.Count)].Id : default,
            Dye(DyeUse.Eyes),
            Wearable(WearablePart.Beard));

        DyeId Dye(DyeUse use) => Of(content, use) is { Count: > 0 } dyes ? dyes[pick(dyes.Count)].Id : default;

        WearableId Wearable(WearablePart part) => Of(content, part) is { Count: > 0 } wearables ? wearables[pick(wearables.Count)].Id : default;
    }
}
