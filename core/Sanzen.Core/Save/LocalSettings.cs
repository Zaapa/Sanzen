namespace Sanzen.Core.Save;

/// <summary>
/// Le impostazioni locali di questo PC, <c>settings.json</c> (ARCHITETTURA §8.2, §6.5): il
/// <c>memberId</c> generato al primo avvio, il nome e la lingua scelti (<c>null</c> finché non si
/// scelgono). Hanno la loro <see cref="SettingsSchema.CurrentVersion"/>.
/// </summary>
public sealed record LocalSettings(int SchemaVersion, Guid MemberId, string? DisplayName, string? Language);
