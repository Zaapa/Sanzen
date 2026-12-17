using System;
using System.Linq;
using Godot;
using Sanzen.Core.Rules.Combat;
using Sanzen.Core.Save;

namespace Sanzen.Boot;

/// <summary>
/// Il rombo delle scorciatoie sistemato da ogni personaggio, nelle impostazioni locali di questo PC (SNZ-220, <c>quickBars</c> di
/// <see cref="LocalSettings"/>): si legge entrando in partita e si scrive a ogni cambio. Un file delle impostazioni che non si
/// legge non si sovrascrive: allora il rombo vale fino all'uscita.
/// </summary>
public static class QuickBarSettings
{
    /// <summary>Il rombo di <paramref name="characterId"/>, o quello da sistemare.</summary>
    public static QuickBar Load(Guid characterId)
    {
        var settings = new SettingsStore(SaveLocation.OpenStorage()).LoadOrCreate(Guid.NewGuid);
        return settings.IsSuccess && settings.Value.QuickBars?.FirstOrDefault(bar => bar.CharacterId == characterId) is { Items.Count: QuickBar.Size } saved
            ? QuickBar.Of(saved.Items)
            : QuickBar.Unarranged;
    }

    /// <summary>Scrive il rombo di <paramref name="characterId"/>.</summary>
    public static void Save(Guid characterId, QuickBar bar)
    {
        ArgumentNullException.ThrowIfNull(bar);
        var store = new SettingsStore(SaveLocation.OpenStorage());
        var settings = store.LoadOrCreate(Guid.NewGuid);
        if (settings.IsSuccess)
        {
            var others = (settings.Value.QuickBars ?? []).Where(saved => saved.CharacterId != characterId);
            var bars = bar.Arranged ? others.Append(new SavedQuickBar(characterId, [.. bar.Items])) : others;
            settings = store.Save(settings.Value with { QuickBars = [.. bars] });
        }

        if (!settings.IsSuccess)
        {
            GD.PrintErr($"[Sanzen] rombo delle scorciatoie non salvato: {settings.Errors[0]}");
        }
    }
}
