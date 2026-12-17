using System.Text;

namespace Sanzen.Core.Save;

/// <summary>
/// Le impostazioni locali di questo PC, <c>settings.json</c> (ARCHITETTURA §8.2, §6.5, §6.2): il
/// <c>memberId</c> generato al primo avvio, il nome e la lingua scelti (<c>null</c> finché non si
/// scelgono) e, dalla versione 2 (R-3), la chiave del gruppo per aprire le partite sul relay (32 cifre
/// esadecimali minuscole, <see cref="Net.Relay.GroupKey"/>; <c>null</c> finché non si scrive nelle
/// Opzioni); dalla versione 3 (T-067), le scelte della camera; dalla versione 4 (SNZ-96), quelle di grafica; dalla versione 5 (SNZ-220), il rombo delle scorciatoie
/// sistemato da ogni personaggio (<c>null</c> se nessuno l'ha sistemato); dalla versione 6 (SNZ-225), se si vedono i numeri del danno. Hanno la loro <see cref="SettingsSchema.CurrentVersion"/>. La chiave non va mai in un log:
/// il testo del record (<see cref="ToString"/>) dice solo se c'è.
/// </summary>
public sealed record LocalSettings(int SchemaVersion, Guid MemberId, string? DisplayName, string? Language, string? GroupKey, CameraSettings Camera, GraphicsSettings Graphics,
    IReadOnlyList<SavedQuickBar>? QuickBars = null, bool DamageNumbers = true)
{
    private bool PrintMembers(StringBuilder builder)
    {
        builder.Append($"SchemaVersion = {SchemaVersion}, MemberId = {MemberId}, DisplayName = {DisplayName}, Language = {Language}, ");
        builder.Append(GroupKey is null ? "GroupKey = (nessuna)" : "GroupKey = (impostata)");
        builder.Append($", Camera = {Camera}, Graphics = {Graphics}, QuickBars = {QuickBars?.Count ?? 0}, DamageNumbers = {DamageNumbers}");
        return true;
    }
}
