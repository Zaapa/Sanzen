namespace Sanzen.Core.Data.Registries;

/// <summary>
/// Le schede della schermata del personaggio (SNZ-195): quali scelte dell'aspetto stanno in ognuna e quale viene prima o dopo.
/// Ogni scelta di <see cref="AppearanceSlots.All"/> sta in una scheda sola, e una tinta sta con ciò che tinge.
/// </summary>
public static class CreationTabs
{
    /// <summary>Le schede, nell'ordine dello schermo.</summary>
    public static IReadOnlyList<CreationTab> All { get; } = Enum.GetValues<CreationTab>();

    /// <summary>Le scelte dell'aspetto della scheda, nell'ordine dello schermo; nessuna nella scheda di razza e classe.</summary>
    public static IReadOnlyList<AppearanceSlot> SlotsOf(CreationTab tab) => tab switch
    {
        CreationTab.BodyAndFace => [AppearanceSlot.Skin, AppearanceSlot.Eyes, AppearanceSlot.EyesDye],
        CreationTab.Hair => [AppearanceSlot.Hair, AppearanceSlot.Beard, AppearanceSlot.HairDye],
        CreationTab.Clothes =>
        [
            AppearanceSlot.Top, AppearanceSlot.TopDye, AppearanceSlot.Bottom, AppearanceSlot.BottomDye, AppearanceSlot.Shoes, AppearanceSlot.ShoesDye,
        ],
        _ => [],
    };

    /// <summary>La scheda dopo (<paramref name="by"/> 1) o prima (−1): dopo l'ultima torna la prima.</summary>
    public static CreationTab Step(CreationTab tab, int by)
    {
        var count = All.Count;
        return All[((((int)tab + by) % count) + count) % count];
    }
}
