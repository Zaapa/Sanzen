using System.Text;

namespace Sanzen.Core.Save;

/// <summary>
/// Le impostazioni locali di questo PC, <c>settings.json</c> (ARCHITETTURA §8.2, §6.5, §6.2): il
/// <c>memberId</c> generato al primo avvio, il nome e la lingua scelti (<c>null</c> finché non si
/// scelgono) e, dalla versione 2 (R-3), la chiave del gruppo per aprire le partite sul relay (32 cifre
/// esadecimali minuscole, <see cref="Net.Relay.GroupKey"/>; <c>null</c> finché non si scrive nelle
/// Opzioni); dalla versione 3 (T-067), le scelte della camera; dalla versione 4 (SNZ-96), quelle di grafica; dalla versione 5 (SNZ-220), il rombo delle scorciatoie
/// sistemato da ogni personaggio (<c>null</c> se nessuno l'ha sistemato); dalla versione 6 (SNZ-225), se si vedono i numeri del danno; dalla versione 7 (SNZ-377), i minigiochi del lavoro a mano di cui non si
/// mostra più la spiegazione (<c>hiddenTutorials</c>: gli identificatori delle strutture, <c>null</c> se nessuno). Hanno la loro <see cref="SettingsSchema.CurrentVersion"/>. La chiave non va mai in un log:
/// il testo del record (<see cref="ToString"/>) dice solo se c'è.
/// </summary>
public sealed record LocalSettings(int SchemaVersion, Guid MemberId, string? DisplayName, string? Language, string? GroupKey, CameraSettings Camera, GraphicsSettings Graphics,
    IReadOnlyList<SavedQuickBar>? QuickBars = null, bool DamageNumbers = true, IReadOnlyList<string>? HiddenTutorials = null)
{
    /// <summary>Vero se la spiegazione del lavoro a mano della struttura <paramref name="structure"/> non si mostra più (SNZ-377).</summary>
    public bool HidesTutorial(string structure) => HiddenTutorials?.Contains(structure, StringComparer.Ordinal) == true;

    /// <summary>Le stesse impostazioni con la spiegazione della struttura <paramref name="structure"/> nascosta o di nuovo mostrata.</summary>
    public LocalSettings WithTutorialHidden(string structure, bool hidden)
    {
        ArgumentException.ThrowIfNullOrEmpty(structure);
        var others = (HiddenTutorials ?? []).Where(one => !string.Equals(one, structure, StringComparison.Ordinal));
        var all = (hidden ? others.Append(structure) : others).Order(StringComparer.Ordinal).ToArray();
        return this with { HiddenTutorials = all.Length > 0 ? all : null };
    }

    private bool PrintMembers(StringBuilder builder)
    {
        builder.Append($"SchemaVersion = {SchemaVersion}, MemberId = {MemberId}, DisplayName = {DisplayName}, Language = {Language}, ");
        builder.Append(GroupKey is null ? "GroupKey = (nessuna)" : "GroupKey = (impostata)");
        builder.Append($", Camera = {Camera}, Graphics = {Graphics}, QuickBars = {QuickBars?.Count ?? 0}, DamageNumbers = {DamageNumbers}, HiddenTutorials = {HiddenTutorials?.Count ?? 0}");
        return true;
    }
}
