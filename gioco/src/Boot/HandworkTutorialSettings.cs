using System;
using Godot;
using Sanzen.Core.Save;

namespace Sanzen.Boot;

/// <summary>
/// I minigiochi del lavoro a mano di cui non si mostra più la spiegazione (SNZ-377), nelle impostazioni locali di questo PC
/// (<c>hiddenTutorials</c> di <see cref="LocalSettings"/>, versione 7): si leggono a ogni inizio di lavoro e si scrivono quando si spunta
/// «Non mostrare più». Un file delle impostazioni che non si legge non si sovrascrive: allora la spiegazione si vede ancora.
/// </summary>
public static class HandworkTutorialSettings
{
    /// <summary>Vero se la spiegazione della struttura <paramref name="structure"/> non si mostra più.</summary>
    public static bool Hides(string structure)
    {
        var settings = new SettingsStore(SaveLocation.OpenStorage()).LoadOrCreate(Guid.NewGuid);
        return settings.IsSuccess && settings.Value.HidesTutorial(structure);
    }

    /// <summary>Non mostra più la spiegazione della struttura <paramref name="structure"/>.</summary>
    public static void Hide(string structure)
    {
        var store = new SettingsStore(SaveLocation.OpenStorage());
        var settings = store.LoadOrCreate(Guid.NewGuid);
        var saved = settings.IsSuccess ? store.Save(settings.Value.WithTutorialHidden(structure, true)) : settings;
        if (!saved.IsSuccess)
        {
            GD.PrintErr($"[Sanzen] spiegazione del lavoro a mano non nascosta: {saved.Errors[0]}");
        }
    }
}
